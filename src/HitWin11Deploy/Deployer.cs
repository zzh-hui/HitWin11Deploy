using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HitWin11Deploy
{
    // 执行部署动作，通过事件把进度回报给界面（界面只需订阅，不碰后台逻辑）
    public class Deployer
    {
        public event Action<string> Log;
        public event Action<int, int> Progress;   // 已完成数, 总数（项目级）
        public event Action<int> OverallPercent;  // 整体进度 0-100；-1 表示总大小未知（跑马灯）
        public event Action<bool, string> Finished;

        private string outputDir;
        private volatile bool cancel;
        private Process downloadProcess;
        private HttpWebRequest activeRequest;

        // 多线程下载：登记所有在飞请求，取消时一次性 Abort
        private readonly object reqLock = new object();
        private readonly List<HttpWebRequest> allRequests = new List<HttpWebRequest>();

        // 用于把"单个文件的百分比"换算成"整体百分比"
        private int currentDone;
        private int runTotal;

        public Deployer(string outputDir)
        {
            this.outputDir = outputDir;
        }

        public void Cancel()
        {
            cancel = true;
            // Abort 能让阻塞中的 Read/GetResponse 立刻抛异常，取消不用再等十几分钟
            HttpWebRequest req = activeRequest;
            if (req != null) { try { req.Abort(); } catch { } }
            lock (reqLock)
            {
                foreach (HttpWebRequest r in allRequests) { try { r.Abort(); } catch { } }
            }
            // 备用 curl 进程也立即中断
            Process p = downloadProcess;
            if (p != null)
            {
                try { if (!p.HasExited) p.Kill(); }
                catch { }
            }
        }

        private void Say(string s)
        {
            if (Log != null) Log(s);
        }

        private void ReportPercent(int p)
        {
            if (p != -1 && p < 0) p = 0;
            if (p > 100) p = 100;
            if (OverallPercent != null) OverallPercent(p);
        }

        public void Run(List<AppItem> items)
        {
            cancel = false;
            int total = items.Count;
            runTotal = total;
            currentDone = 0;
            int done = 0;
            bool allOk = true;
            var errors = new StringBuilder();

            Directory.CreateDirectory(outputDir);

            foreach (var it in items)
            {
                if (cancel) { Say("已取消。"); break; }
                Say("▶ [" + (done + 1) + "/" + total + "] " + it.Name);
                ReportPercent(done * 100 / Math.Max(1, total));

                try
                {
                    switch (it.Kind)
                    {
                        case AppKind.Download:
                            DoDownload(it);
                            break;
                        case AppKind.OpenPage:
                            DoOpenPage(it);
                            break;
                        case AppKind.RegIcon:
                            DoRegIcon(it);
                            break;
                        case AppKind.GenBat:
                            DoGenBat(it);
                            break;
                        case AppKind.Shortcut:
                            DoShortcut(it);
                            break;
                        case AppKind.FetchScript:
                            DoFetchScript(it);
                            break;
                        case AppKind.Driver:
                            DoDriver(it);
                            break;
                        case AppKind.ToggleUpdate:
                            DoToggleUpdate(it);
                            break;
                    }
                    Say("   ✓ " + it.Name + " 完成");
                }
                catch (Exception ex)
                {
                    allOk = false;
                    errors.AppendLine(it.Name + "：" + ex.Message);
                    Say("   ✗ " + it.Name + " 失败：" + ex.Message);
                }

                done++;
                currentDone = done;
                if (Progress != null) Progress(done, total);
                ReportPercent(done * 100 / Math.Max(1, total));
            }

            // 刷新桌面图标（某些精简系统可能缺少该 API，失败不影响部署结果）
            try { NativeMethods.RefreshDesktop(); }
            catch { }

            bool ok = allOk && !cancel;
            string msg = ok ? "全部完成。" : (cancel ? "已取消，部分未完成。" : "部分项目失败：\n" + errors.ToString());
            if (Finished != null) Finished(ok, msg);
        }

        private void DoDownload(AppItem it)
        {
            string target = Path.Combine(outputDir, it.FileName);
            Say("   下载到：" + target);

            // 把单文件 0-100 的百分比，折算进整体进度
            Action<int> onPercent = pct =>
            {
                if (pct < 0) { ReportPercent(-1); return; }   // 分块传输：总大小未知
                ReportPercent((currentDone * 100 + pct) / Math.Max(1, runTotal));
            };

            bool ok = false;
            string lastError = "";

            // 主力：自带流式下载器。读满 Content-Length 就关流，文件句柄立即释放，
            // 不会因为服务器 keep-alive 不断开而卡在"99%"十几分钟。
            try { ok = DownloadWithHttp(it.Url, target, onPercent, out lastError); }
            catch (Exception ex) { lastError = ex.Message; }

            // 回退 1：系统自带 curl（加了硬超时和低速超时，不会无限挂起）
            if (!ok && !cancel)
            {
                Say("   内置下载失败（" + lastError + "），尝试系统 curl");
                try { ok = DownloadWithCurl(it.Url, target, out lastError); }
                catch (Exception ex) { lastError = ex.Message; }
            }

            // 回退 2：BITS 后台智能传输
            if (!ok && !cancel)
            {
                Say("   curl 失败，尝试系统 BITS 下载");
                try { ok = DownloadWithBits(it.Url, target, out lastError); }
                catch (Exception ex) { lastError = ex.Message; }
            }

            // 回退 3：WebClient（强制 TLS1.2）
            if (!ok && !cancel)
            {
                Say("   BITS 也不可用，回退内置 WebClient");
                try { DownloadWithWebClient(it.Url, target); ok = true; }
                catch (Exception ex) { lastError = ex.Message; }
            }

            activeRequest = null;
            if (cancel) throw new Exception("用户已取消下载");
            if (!ok || !File.Exists(target) || new FileInfo(target).Length == 0)
                throw new Exception("下载失败：" + lastError);

            long kb = new FileInfo(target).Length / 1024;
            Say("   已下载：" + it.FileName + "（" + kb + " KB，未自动安装，请手动运行）");
        }

        // 主力下载器：探测 Content-Range，支持则多线程分片下载到 .part 临时文件，
        // 校验总大小无误后一次性 Move 到目标文件名。好处：
        //  1) 进度按"实际收到的字节"算，不信不可靠的 Content-Length，不会再秒到 100%；
        //  2) 全程写 .part，目标文件不存在时不会被占用，也不会边下边变大；
        //  3) 多线程分片，慢速单连接时明显提速。
        private bool DownloadWithHttp(string url, string target, Action<int> onPercent, out string error)
        {
            error = "";
            const int ChunkSize = 1 << 20;      // 每片 1MB
            const int MaxThreads = 8;
            const int BufSize = 81920;
            const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) HitWin11Deploy";
            long doneBytes = 0;                 // 已下载字节（多线程累加）
            int lastPct = -1;
            object pctLock = new object();
            string tmp = target + ".part";

            try
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)768; }
                catch { }
                ServicePointManager.DefaultConnectionLimit = 32;

                TryDelete(target);
                TryDelete(tmp);

                var probe = (HttpWebRequest)WebRequest.Create(url);
                probe.UserAgent = UA;
                probe.Timeout = 20000;
                probe.ReadWriteTimeout = 30000;
                probe.KeepAlive = false;
                probe.AddRange(0, 0);            // 只取第 1 字节，探测是否支持 Range 与总大小
                activeRequest = probe;
                lock (reqLock) { allRequests.Add(probe); }

                long total = -1;
                bool rangeOK = false;
                using (var resp = (HttpWebResponse)probe.GetResponse())
                {
                    if (resp.StatusCode == HttpStatusCode.PartialContent)
                    {
                        rangeOK = true;
                        string cr = resp.Headers[HttpResponseHeader.ContentRange];
                        // 形如 "bytes 0-0/283125176"，取最后一个 / 后的总长
                        if (!string.IsNullOrEmpty(cr))
                        {
                            int slash = cr.LastIndexOf('/');
                            if (slash >= 0)
                            {
                                long t;
                                if (long.TryParse(cr.Substring(slash + 1), out t) && t > 0) total = t;
                            }
                        }
                    }
                    else
                    {
                        long cl = resp.ContentLength;
                        if (cl > 0) total = cl;   // 不支持 Range 时也可作参考，但不用于分片
                    }
                }
                lock (reqLock) { allRequests.Remove(probe); }
                activeRequest = null;

                if (cancel) throw new OperationCanceledException();

                Action<long> add = delta =>
                {
                    long now = Interlocked.Add(ref doneBytes, delta);
                    if (onPercent == null || total <= 0) return;
                    int pct = (int)(now * 100 / total);
                    if (pct > 99) pct = 99;      // 校验前绝不显示 100%
                    lock (pctLock)
                    {
                        if (pct == lastPct) return;
                        lastPct = pct;
                    }
                    onPercent(pct);
                };

                int threads = 1;
                if (rangeOK && total > 0)
                    threads = (int)Math.Min(MaxThreads, Math.Max(1, (total + ChunkSize - 1) / ChunkSize));
                Say("   分片下载：" + threads + " 线程" + (total > 0 ? (" / 共 " + (total / 1024) + " KB") : " / 大小未知"));

                if (threads > 1)
                {
                    // 多线程：每线程写自己的 .part.i，避免共写一个文件的锁竞争
                    Thread[] ts = new Thread[threads];
                    string[] errs = new string[threads];
                    for (int i = 0; i < threads; i++)
                    {
                        int idx = i;
                        long start = (long)idx * ChunkSize;
                        long end = Math.Min(total - 1, start + ChunkSize - 1);
                        ts[idx] = new Thread(() =>
                        {
                            string part = tmp + "." + idx;
                            HttpWebRequest req = null;
                            try
                            {
                                req = (HttpWebRequest)WebRequest.Create(url);
                                req.UserAgent = UA;
                                req.Timeout = 30000;
                                req.ReadWriteTimeout = 60000;
                                req.KeepAlive = false;
                                req.AddRange(start, end);
                                activeRequest = req;
                                lock (reqLock) { allRequests.Add(req); }
                                using (var resp = (HttpWebResponse)req.GetResponse())
                                using (Stream rs = resp.GetResponseStream())
                                using (var fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.Read,
                                                               BufSize, FileOptions.SequentialScan))
                                {
                                    byte[] buf = new byte[BufSize];
                                    int n;
                                    while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                                    {
                                        if (cancel) throw new OperationCanceledException();
                                        fs.Write(buf, 0, n);
                                        add(n);
                                    }
                                    fs.Flush();
                                }
                                lock (reqLock) { allRequests.Remove(req); }
                            }
                            catch (Exception ex)
                            {
                                errs[idx] = ex.Message;
                                TryDelete(part);
                                lock (reqLock) { if (req != null) allRequests.Remove(req); }
                            }
                        });
                        ts[idx].IsBackground = true;
                        ts[idx].Start();
                    }
                    foreach (Thread t in ts) t.Join();

                    bool bad = false;
                    foreach (string e in errs)
                        if (!string.IsNullOrEmpty(e)) { error = e; bad = true; break; }
                    if (bad) throw new Exception("分片失败：" + error);

                    // 顺序拼接各片到 .part，并逐片核对长度
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.Read,
                                                   BufSize, FileOptions.SequentialScan))
                    {
                        byte[] buf = new byte[BufSize];
                        for (int i = 0; i < threads; i++)
                        {
                            string part = tmp + "." + i;
                            long start = (long)i * ChunkSize;
                            long end = Math.Min(total - 1, start + ChunkSize - 1);
                            long want = end - start + 1;
                            if (!File.Exists(part) || new FileInfo(part).Length != want)
                                throw new Exception("第 " + (i + 1) + " 片不完整");
                            using (var ps = new FileStream(part, FileMode.Open, FileAccess.Read, FileShare.Read, BufSize))
                            {
                                int n;
                                while ((n = ps.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                            }
                            TryDelete(part);
                        }
                        fs.Flush();
                    }
                }
                else
                {
                    // 单线程：不支持 Range，流式写 .part，靠实际字节算进度
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = UA;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 60000;
                    req.KeepAlive = false;
                    activeRequest = req;
                    lock (reqLock) { allRequests.Add(req); }
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.Read,
                                                   BufSize, FileOptions.SequentialScan))
                    {
                        byte[] buf = new byte[BufSize];
                        int n;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                        {
                            if (cancel) throw new OperationCanceledException();
                            fs.Write(buf, 0, n);
                            add(n);
                            if (total <= 0 && onPercent != null) onPercent(-1); // 真·未知大小 → 跑马灯
                        }
                        fs.Flush();
                    }
                    lock (reqLock) { allRequests.Remove(req); }
                }

                activeRequest = null;
                if (cancel) throw new OperationCanceledException();

                // 校验：拿到 Total 时，实际字节必须等于 Total 才算成功
                long actual = File.Exists(tmp) ? new FileInfo(tmp).Length : 0;
                if (actual == 0) throw new Exception("下载后文件为空");
                if (total > 0 && actual != total)
                    throw new Exception("文件大小不符：应为 " + total + "，实际 " + actual);

                // 校验通过才原子改名：目标文件此刻才出现，且已是完整文件，不会被占用
                TryDelete(target);
                File.Move(tmp, target);
                if (onPercent != null) onPercent(100);
                return true;
            }
            catch (Exception ex)
            {
                activeRequest = null;
                lock (reqLock) { allRequests.Clear(); }
                TryDelete(tmp);
                TryDelete(target);
                for (int i = 0; i < MaxThreads; i++) TryDelete(tmp + "." + i);
                error = ex.Message;
                if (cancel) throw;
                return false;
            }
        }

        // 备用：系统自带 curl.exe。加 --max-time 与低速超时，避免"传完不断开"卡死。
        private bool DownloadWithCurl(string url, string target, out string error)
        {
            error = "";
            string curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
            if (!File.Exists(curl))
                curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "curl.exe");
            if (!File.Exists(curl)) { error = "系统未找到 curl.exe"; return false; }

            TryDelete(target);
            // -L 跟随跳转；-f HTTP 出错即失败；-sS 静默进度只留错误；
            // --max-time 硬上限；--speed-time/--speed-limit 低速超时防挂起
            string args = string.Format("-L -f -sS --connect-timeout 20 --max-time 1800 " +
                "--speed-time 30 --speed-limit 1024 " +
                "-A \"Mozilla/5.0 (Windows NT 10.0; Win64; x64)\" -o \"{0}\" \"{1}\"", target, url);
            var psi = new ProcessStartInfo(curl, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.RedirectStandardError = true;
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                downloadProcess = p;
                if (!p.Start()) { error = "无法启动 curl"; downloadProcess = null; return false; }
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                downloadProcess = null;
                if (cancel) return false;
                if (p.ExitCode != 0)
                {
                    error = string.IsNullOrEmpty(err) ? ("curl 退出码 " + p.ExitCode) : err.Trim();
                    TryDelete(target);
                    return false;
                }
            }
            return File.Exists(target) && new FileInfo(target).Length > 0;
        }

        // BITS 后台智能传输，老系统（无 curl）兜底
        private bool DownloadWithBits(string url, string target, out string error)
        {
            error = "";
            TryDelete(target);
            string job = "HitWin11Deploy_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            int code = RunProcess("bitsadmin.exe",
                string.Format("/transfer {0} /download /priority normal \"{1}\" \"{2}\"", job, url, target), out error);
            return code == 0 && File.Exists(target) && new FileInfo(target).Length > 0;
        }

        // 最后兜底：内置下载器。强制 TLS 1.2
        private void DownloadWithWebClient(string url, string target)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)768;
            }
            catch { }
            TryDelete(target);
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) HitWin11Deploy");
                wc.DownloadFile(url, target);
            }
        }

        private static int RunProcess(string exe, string args, out string error)
        {
            error = "";
            var psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden; psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }

        private void DoOpenPage(AppItem it)
        {
            Say("   无稳定直链，正在打开官网：" + it.Url);
            Process.Start(new ProcessStartInfo(it.Url) { UseShellExecute = true });
        }

        private void DoRegIcon(AppItem it)
        {
            string[] paths = new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel",
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\ClassicStartMenu"
            };
            foreach (var p in paths)
            {
                using (var k = Registry.CurrentUser.CreateSubKey(p))
                {
                    if (k != null) k.SetValue(it.RegClsid, 0, RegistryValueKind.DWord);
                }
            }
            Say("   已开启桌面系统图标：" + it.Name);
        }

        private void DoGenBat(AppItem it)
        {
            string dir = it.BatToDesktop
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : outputDir;
            string target = Path.Combine(dir, it.BatName);
            // 用 UTF-8 带 BOM 保存，避免 bat 里中文乱码
            File.WriteAllText(target, it.BatContent, new UTF8Encoding(true));
            Say("   已生成：" + target);
        }

        // 创建 .lnk 快捷方式。用 WScript.Shell 的后期绑定，避免引用 COM 互操作程序集
        private void DoShortcut(AppItem it)
        {
            string dir = it.BatToDesktop
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : outputDir;
            string lnk = Path.Combine(dir, it.BatName);
            string target = Environment.ExpandEnvironmentVariables(it.TargetPath);

            if (!File.Exists(target))
                throw new Exception("系统里找不到 " + target + "（可能是精简版系统删掉了该组件）");

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                throw new Exception("系统未提供 WScript.Shell，无法创建快捷方式");

            object shell = Activator.CreateInstance(shellType);
            object sc = shellType.InvokeMember("CreateShortcut",
                BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            Type scType = sc.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
            // 图标用程序自带的：目标文件,0
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "向下滑动关机" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);

            Say("   已创建快捷方式：" + lnk + " → " + target);
        }

        private void DoFetchScript(AppItem it)
        {
            string dir = it.BatToDesktop
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : outputDir;
            string target = Path.Combine(dir, it.BatName);

            // 官方脚本作为嵌入资源编译进 exe，离线释放，完全不依赖网络下载
            byte[] data = ReadEmbeddedScript();
            File.WriteAllBytes(target, data);
            Say("   已释放官方 MAS_AIO.cmd 到：" + target + "（双击运行，自行选择激活方式）");
        }

        private static byte[] ReadEmbeddedScript()
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            // 资源名通常为 <RootNamespace>.assets.MAS_AIO.cmd；做模糊匹配更稳
            string name = null;
            foreach (var n in asm.GetManifestResourceNames())
            {
                if (n.EndsWith("MAS_AIO.cmd", StringComparison.OrdinalIgnoreCase))
                {
                    name = n; break;
                }
            }
            if (name == null)
                throw new Exception("exe 内未找到嵌入的 MAS_AIO.cmd 资源（请检查编译时是否加了 /resource）");
            using (var s = asm.GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("无法读取嵌入资源：" + name);
                var ms = new System.IO.MemoryStream();
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        private void DoDriver(AppItem it)
        {
            Say("   驱动总裁：吾爱破解 2.18.0.10 免扫码绿色版");
            Say("   正在从蓝奏云自动取直链（不打开网页）...");

            string target = Path.Combine(outputDir, "驱动总裁_2.18.0.10.exe");
            bool ok = false;
            string err = "";

            try
            {
                var lz = new LanzouClient();
                var r = lz.GetDirect(it.Url, Catalog.DRIVER_CODE);
                Say("   已取到直链，文件名：" + (string.IsNullOrEmpty(r.FileName) ? "驱动总裁.exe" : r.FileName));

                Action<int> onPercent = pct =>
                {
                    if (pct < 0) { ReportPercent(-1); return; }
                    ReportPercent((currentDone * 100 + pct) / Math.Max(1, runTotal));
                };
                ok = DownloadWithHttp(r.DirectUrl, target, onPercent, out err);

                // 内置下载失败时，用同一会话思路的 curl 兜底（带浏览器 UA/Referer）
                if (!ok && !cancel)
                {
                    Say("   内置下载失败（" + TrimLog(err) + "），尝试 curl 带浏览器头部重试");
                    try { ok = DownloadWithCurlReferer(r.DirectUrl, target, r.FileName); err = ""; }
                    catch (Exception ex) { err = ex.Message; }
                }
            }
            catch (Exception ex)
            {
                err = ex.Message;
            }

            if (ok && File.Exists(target) && new FileInfo(target).Length > 0)
            {
                long kb = new FileInfo(target).Length / 1024;
                Say("   已下载驱动总裁：" + Path.GetFileName(target) + "（" + kb + " KB，未运行，请手动双击）");
                Say("   提示：绿色单文件版直接双击运行，不要解压。");
                Say("   安装完成页若有 biubiu 加速器 / 软件魔盒勾选，请取消。");
                return;
            }

            // 自动取链/下载失败（如蓝奏云临时改版或 IP 风控）-> 回退到打开网页，保证用户仍能拿到
            Say("   自动下载未成功（" + TrimLog(err) + "），改为打开网页下载");
            Say("   原帖：" + Catalog.DRIVER_POST);
            Process.Start(new ProcessStartInfo(it.Url) { UseShellExecute = true });
            TryClipboard(Catalog.DRIVER_CODE);
            Say("   已打开蓝奏云页并复制提取码 " + Catalog.DRIVER_CODE + "，请手动下载后双击运行，不要解压。");
        }

        private static string TrimLog(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= 100 ? s : s.Substring(0, 100) + "...";
        }

        // curl 兜底：带浏览器 UA/Referer 下载蓝奏云直链
        private bool DownloadWithCurlReferer(string url, string target, string fileName)
        {
            string curl = "curl.exe";
            string arg = "-L -A \"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0 Safari/537.36\" " +
                         "-e \"https://cgpz.lanzn.com/\" --max-time 300 --max-filesize 200000000 " +
                         "-o \"" + target + "\" \"" + url + "\"";
            var psi = new ProcessStartInfo(curl, arg)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using (Process p = Process.Start(psi))
            {
                downloadProcess = p;
                p.StandardError.ReadToEnd();
                p.WaitForExit();
                downloadProcess = null;
                return p.ExitCode == 0 && File.Exists(target) && new FileInfo(target).Length > 0;
            }
        }

        private void DoToggleUpdate(AppItem it)
        {
            // 生成两个中文命名脚本，用户可自行选择，不在这里强制改动系统
            string off = Path.Combine(outputDir, "关闭自动更新.bat");
            string on = Path.Combine(outputDir, "打开自动更新.bat");
            File.WriteAllText(off, BatTexts.DisableUpdate, new UTF8Encoding(true));
            File.WriteAllText(on, BatTexts.EnableUpdate, new UTF8Encoding(true));
            Say("   已生成「关闭自动更新.bat」和「打开自动更新.bat」两个脚本（未自动执行）。");
            Say("   如需立即关闭，请右键以管理员身份运行「关闭自动更新.bat」。");
        }

        private void TryClipboard(string text)
        {
            Thread t = new Thread(() =>
            {
                try { System.Windows.Forms.Clipboard.SetText(text); }
                catch { /* 非 STA 线程可能失败，忽略 */ }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }
    }
}
