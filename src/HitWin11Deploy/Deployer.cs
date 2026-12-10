using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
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

        public Deployer(string outputDir)
        {
            this.outputDir = outputDir;
        }

        public void Cancel() { cancel = true; }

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

            NativeMethods.RefreshDesktop();

            bool ok = allOk && !cancel;
            string msg = ok ? "全部完成。" : (cancel ? "已取消，部分项目未完成。" : "部分项目失败：\n" + errors.ToString());
            if (Finished != null) Finished(ok, msg);
        }

        private void DoDownload(AppItem it)
        {
            string target = Path.Combine(outputDir, it.FileName);
            Say("   下载到：" + target);
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 HitWin11Deploy");
                wc.DownloadProgressChanged += (s, e) =>
                {
                    // 只在大跨度时打印，避免刷屏
                    if (e.ProgressPercentage % 25 == 0)
                        Say("   已下载 " + e.ProgressPercentage + "%");
                };
                wc.DownloadFile(it.Url, target);
            }
            Say("   已下载：" + it.FileName + "（未自动安装，请手动运行）");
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

        private void DoFetchScript(AppItem it)
        {
            string dir = it.BatToDesktop
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : outputDir;
            string target = Path.Combine(dir, it.BatName);

            // 首选 jsDelivr CDN；失败再退回 GitHub API contents（base64 解码）
            bool ok = false;
            try
            {
                Say("   从 CDN 下载官方脚本：" + it.Url);
                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "Mozilla/5.0 HitWin11Deploy");
                    wc.DownloadFile(it.Url, target);
                }
                ok = true;
            }
            catch (Exception ex1)
            {
                Say("   CDN 失败：" + ex1.Message + "，改用 GitHub API...");
                try
                {
                    DownloadViaApi(it, target);
                    ok = true;
                }
                catch (Exception ex2)
                {
                    throw new Exception("CDN 与 API 均下载失败：" + ex1.Message + " / " + ex2.Message);
                }
            }

            if (ok)
                Say("   已保存官方脚本到：" + target + "（双击运行，自行选择激活方式）");
        }

        private void DownloadViaApi(AppItem it, string target)
        {
            string api = "https://api.github.com/repos/zzh-hui/HitWin11Deploy/contents/assets/MAS_AIO.cmd?ref=main";
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 HitWin11Deploy");
                wc.Headers.Add("Accept", "application/vnd.github+json");
                string json = wc.DownloadString(api);
                string b64 = ExtractJsonField(json, "content");
                // 去掉 base64 里所有空白（\n 转义已被 ExtractJsonField 转成真实字符）
                var clean = new StringBuilder();
                foreach (char ch in b64)
                    if (!char.IsWhiteSpace(ch)) clean.Append(ch);
                byte[] data = Convert.FromBase64String(clean.ToString());
                File.WriteAllBytes(target, data);
            }
        }

        // 极简 JSON 字段提取（避免引入 JSON 库）
        private static string ExtractJsonField(string json, string field)
        {
            string key = "\"" + field + "\"";
            int i = json.IndexOf(key);
            if (i < 0) throw new Exception("API 返回中未找到字段 " + field);
            int colon = json.IndexOf(':', i + key.Length);
            int q1 = json.IndexOf('"', colon + 1);
            var sb = new StringBuilder();
            for (int p = q1 + 1; p < json.Length; p++)
            {
                char ch = json[p];
                if (ch == '\\')
                {
                    char nx = json[p + 1];
                    switch (nx)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        default: sb.Append(nx); break;
                    }
                    p++;
                    continue;
                }
                if (ch == '"') break;
                sb.Append(ch);
            }
            return sb.ToString();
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
