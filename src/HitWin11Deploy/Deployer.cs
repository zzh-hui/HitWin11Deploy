using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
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
        public event Action<int, int> Progress;   // 当前序号, 总数
        public event Action<bool, string> Finished;

        private string outputDir;
        private volatile bool cancel;
        private Process downloadProcess;

        public Deployer(string outputDir)
        {
            this.outputDir = outputDir;
        }

        public void Cancel()
        {
            cancel = true;
            // 立即中断正在进行的下载进程，不必等它跑完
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

        public void Run(List<AppItem> items)
        {
            cancel = false;
            int total = items.Count;
            int done = 0;
            bool allOk = true;
            var errors = new StringBuilder();

            Directory.CreateDirectory(outputDir);

            foreach (var it in items)
            {
                if (cancel) { Say("已取消。"); break; }
                if (Progress != null) Progress(done + 1, total);
                Say("▶ " + it.Name);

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
                if (Progress != null) Progress(done, total);
            }

            // 刷新桌面图标（某些精简系统可能缺少该 API，失败不影响部署结果）
            try { NativeMethods.RefreshDesktop(); }
            catch { }

            bool ok = allOk && !cancel;
            string msg = ok ? "全部完成。" : (cancel ? "已取消，部分项目未完成。" : "部分项目失败：\n" + errors.ToString());
            if (Finished != null) Finished(ok, msg);
        }

        private void DoDownload(AppItem it)
        {
            string target = Path.Combine(outputDir, it.FileName);
            Say("   下载到：" + target);

            // 主用系统自带 curl（Win10 1803+ 内置），支持断点续传和重定向，最稳；
            // 老系统没有 curl 就退回 BITS（支持断点续传）；再不行才用内置的 WebClient。
            bool ok = false;
            string lastError = "";
            try
            {
                ok = DownloadWithCurl(it.Url, target, out lastError);
            }
            catch (Exception ex) { lastError = ex.Message; }

            if (!ok && !cancel)
            {
                Say("   curl 不可用或失败（" + lastError + "），尝试系统 BITS 下载");
                try { ok = DownloadWithBits(it.Url, target, out lastError); }
                catch (Exception ex) { lastError = ex.Message; }
            }

            if (!ok && !cancel)
            {
                Say("   BITS 也不可用，回退内置下载器");
                DownloadWithWebClient(it.Url, target);
                ok = true;
            }

            if (cancel) throw new Exception("用户已取消下载");
            if (!ok || !File.Exists(target) || new FileInfo(target).Length == 0)
                throw new Exception("下载失败：" + lastError);

            Say("   已下载：" + it.FileName + "（" + new FileInfo(target).Length / 1024 + " KB，未自动安装，请手动运行）");
        }

        // 用 Windows 10/11 自带的 curl.exe，断点续传 + 自动跟随跳转，最稳定
        private bool DownloadWithCurl(string url, string target, out string error)
        {
            error = "";
            string curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "curl.exe");
            if (!File.Exists(curl))
                curl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "curl.exe");
            if (!File.Exists(curl)) { error = "系统未找到 curl.exe"; return false; }

            // -L 跟随跳转；-C - 断点续传；--retry 失败重试；-f 隐藏进度只留错误
            string args = string.Format("-L -C - --retry 3 --retry-delay 2 --connect-timeout 20 " +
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
                if (!p.Start()) { error = "无法启动 curl"; return false; }
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                downloadProcess = null;
                if (cancel) return false;
                if (p.ExitCode != 0)
                {
                    // HTTP 416（Range 不满足，通常是已下完）或 33（不支持续传）时重试一次全量下载
                    if (File.Exists(target) && new FileInfo(target).Length > 0)
                    {
                        Say("   已存在部分文件，改为整文件重新下载");
                        TryDelete(target);
                        return DownloadWithCurlNoResume(curl, url, target, out error);
                    }
                    error = string.IsNullOrEmpty(err) ? ("curl 退出码 " + p.ExitCode) : err.Trim();
                    return false;
                }
            }
            return File.Exists(target) && new FileInfo(target).Length > 0;
        }

        // curl 不带断点续传的全量下载（重试一次）
        private bool DownloadWithCurlNoResume(string curl, string url, string target, out string error)
        {
            error = "";
            string args = string.Format("-L --retry 3 --retry-delay 2 --connect-timeout 20 " +
                "-A \"Mozilla/5.0 (Windows NT 10.0; Win64; x64)\" -o \"{0}\" \"{1}\"", target, url);
            var psi = new ProcessStartInfo(curl, args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden; psi.RedirectStandardError = true;
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                downloadProcess = p;
                if (!p.Start()) { error = "无法启动 curl"; return false; }
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                downloadProcess = null;
                if (cancel) return false;
                if (p.ExitCode != 0) { error = string.IsNullOrEmpty(err) ? ("curl 退出码 " + p.ExitCode) : err.Trim(); return false; }
            }
            return File.Exists(target) && new FileInfo(target).Length > 0;
        }

        // BITS 后台智能传输，同样支持断点续传；老系统（无 curl）兜底
        private bool DownloadWithBits(string url, string target, out string error)
        {
            error = "";
            string job = "HitWin11Deploy_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            int code = RunProcess("bitsadmin.exe",
                string.Format("/transfer {0} /download /priority normal \"{1}\" \"{2}\"", job, url, target), out error);
            return code == 0 && File.Exists(target) && new FileInfo(target).Length > 0;
        }

        // 最后兜底：内置下载器。强制 TLS 1.2（.NET 4.0 默认 TLS 1.0 已被大量站点禁用）
        private void DownloadWithWebClient(string url, string target)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)768; // TLS1.2 / TLS1.1
            }
            catch { }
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
            Say("   驱动总裁：吾爱破解 v2.18.0.10 免扫码绿色版");
            Say("   蓝奏云：" + it.Url + "  提取码：" + Catalog.DRIVER_CODE);
            Say("   原帖：" + Catalog.DRIVER_POST);
            Process.Start(new ProcessStartInfo(it.Url) { UseShellExecute = true });
            TryClipboard(Catalog.DRIVER_CODE);
            Say("   提取码 " + Catalog.DRIVER_CODE + " 已尝试复制到剪贴板；下载后请按原帖说明直接双击运行，不要解压。");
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
