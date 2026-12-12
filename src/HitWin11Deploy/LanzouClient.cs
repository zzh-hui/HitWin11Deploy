using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HitWin11Deploy
{
    // 蓝奏云取链客户端：模拟浏览器完成"过反爬 -> 填提取码 -> 拿直链"的纯 HTTP 流程。
    // 全程不打开网页。取链成功后交给调用方用流式下载器下载。
    //
    // 流程（均已用真实页面验证）：
    //  1) GET 分享页 -> 若返回 acw_sc__v2 反爬页，提取 arg1 并算出 cookie，带 cookie 重取
    //  2) 真实页面里明文写着 var isngis='sign值' -> 正则提取
    //  3) POST ajaxfile.php: action=downprocess&sign=<isngis>&kd=1&p=<提取码> -> JSON{zt,dom,url,inf}
    //  4) 直链 = dom + "/file/" + url；文件名 = inf
    public class LanzouClient
    {
        private const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

        // acw_sc__v2 固定异或表（已与浏览器算出的 cookie 逐位比对一致）
        private static readonly int[] POS = {
            15,35,29,24,33,16,1,38,10,9,19,31,40,27,22,23,25,13,6,11,39,
            18,20,8,14,21,32,26,2,30,7,4,17,5,3,28,34,37,12,36
        };
        private const string MASK = "3000176000856006061501533003690027800375";

        private CookieContainer cookies;

        public class Result
        {
            public string DirectUrl;
            public string FileName;
        }

        // 取直链（带重试：反爬/网络偶发失败时自动重试）
        public Result GetDirect(string shareUrl, string code)
        {
            Exception last = null;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try { return GetDirectOnce(shareUrl, code); }
                catch (Exception ex)
                {
                    last = ex;
                    if (attempt < 3)
                    {
                        System.Threading.Thread.Sleep(800 * attempt);
                        cookies = new CookieContainer();
                    }
                }
            }
            throw last;
        }

        // 单次取直链。shareUrl 为蓝奏云分享短链，code 为提取码。
        private Result GetDirectOnce(string shareUrl, string code)
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)768; }
            catch { }
            cookies = new CookieContainer();

            // 第 1 步：拿分享页 HTML（内部处理反爬）
            string html = GetWithAntiBot(shareUrl, shareUrl);

            // 第 2 步：提取 sign（页面明文 var isngis = '...'）
            string sign = null;
            Match m = Regex.Match(html, @"var\s+isngis\s*=\s*['""]([^'""]+)['""]");
            if (m.Success) sign = m.Groups[1].Value;
            if (string.IsNullOrEmpty(sign))
            {
                // 兼容旧版：action=downprocess&sign=xxx&p=
                m = Regex.Match(html, @"downprocess&sign=([A-Za-z0-9_-]+)&p=");
                if (m.Success) sign = m.Groups[1].Value;
            }
            if (string.IsNullOrEmpty(sign))
                throw new Exception("蓝奏云页面未找到取链签名（页面结构可能已变）");

            // 第 3 步：找 ajax 接口地址（新版 apifile2.woozooo.com，旧版 ajaxm.php）
            string api = "https://apifile2.woozooo.com/ajaxfile.php";
            m = Regex.Match(html, @"https?://[a-z0-9.]*woozooo\.com/ajaxfile\.php\?file=\d+");
            if (m.Success) api = m.Value;
            else
            {
                m = Regex.Match(html, @"(?:https?:)?//[^'""]*ajaxm\.php");
                if (m.Success)
                {
                    string p = m.Value;
                    if (p.StartsWith("//")) p = "https:" + p;
                    api = p;
                }
            }

            // 第 4 步：POST 取链
            string postData = "action=downprocess&sign=" + Uri.EscapeDataString(sign) +
                              "&kd=1&p=" + Uri.EscapeDataString(code) + "&ves=1";
            string json = Post(api, postData, shareUrl);

            // 解析 JSON: {"zt":1,"dom":"https://...","url":"?xxx","inf":"文件名"}
            string dom = JsonStr(json, "dom");
            string urlPart = JsonStr(json, "url");
            string inf = JsonStr(json, "inf");
            if (string.IsNullOrEmpty(dom) || string.IsNullOrEmpty(urlPart))
                throw new Exception("蓝奏云取链失败：" + Trim(json, 120));

            dom = dom.Replace("\\/", "/");
            return new Result
            {
                DirectUrl = dom + "/file/" + urlPart,
                FileName = inf
            };
        }

        // 带 acw_sc__v2 反爬处理的 GET
        private string GetWithAntiBot(string url, string referer)
        {
            string html = Get(url, referer);
            // acw_sc__v2 反爬可能连续多轮：arg1 每次都变，需用当前 arg1 算 cookie 再取，
            // 直到页面里出现真实内容(isngis) 或到达上限。cookie 用主域 lanzn.com。
            for (int i = 0; i < 4 && Regex.IsMatch(html, @"arg1='"); i++)
            {
                Match m = Regex.Match(html, @"arg1='([^']+)'");
                if (!m.Success) break;
                string acw = CalcAcw(m.Groups[1].Value);
                SetCookie("acw_sc__v2", acw, "lanzn.com");
                html = Get(url, referer);
            }
            return html;
        }

        private string Get(string url, string referer)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UA;
            req.Referer = referer;
            req.CookieContainer = cookies;
            req.AllowAutoRedirect = true;
            // 蓝奏云返回 gzip 压缩页面，必须自动解压，否则拿到的是乱码、匹配不到 arg1/isngis
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.KeepAlive = false;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private string Post(string url, string data, string referer)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.UserAgent = UA;
            req.Referer = referer;
            req.CookieContainer = cookies;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.ContentType = "application/x-www-form-urlencoded";
            req.Headers["X-Requested-With"] = "XMLHttpRequest";
            req.KeepAlive = false;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;
            byte[] body = Encoding.UTF8.GetBytes(data);
            req.ContentLength = body.Length;
            using (var rs = req.GetRequestStream())
                rs.Write(body, 0, body.Length);
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private void SetCookie(string name, string value, string domain)
        {
            try { cookies.Add(new Cookie(name, value, "/", domain.TrimStart('.'))); }
            catch { }
        }

        // acw_sc__v2 = arg1 按 POS 重排后，与 MASK 逐字节异或
        private static string CalcAcw(string arg1)
        {
            char[] u = new char[40];
            for (int i = 0; i < arg1.Length && i < 40; i++)
            {
                for (int z = 0; z < POS.Length; z++)
                    if (POS[z] == i + 1) u[z] = arg1[i];
            }
            StringBuilder sb = new StringBuilder();
            string us = new string(u);
            for (int i = 0; i + 1 < 40 && i + 1 < us.Length; i += 2)
            {
                try
                {
                    int a = Convert.ToInt32(us.Substring(i, 2), 16);
                    int b = Convert.ToInt32(MASK.Substring(i, 2), 16);
                    sb.Append((a ^ b).ToString("x2"));
                }
                catch { break; }
            }
            return sb.ToString();
        }

        private static string JsonStr(string json, string key)
        {
            Match m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            if (!m.Success) return null;
            string v = m.Groups[1].Value.Replace("\\/", "/").Replace("\\\"", "\"");
            // 解码 JSON 的 \uXXXX（文件名里的中文）
            v = Regex.Replace(v, @"\\u([0-9a-fA-F]{4})", mm =>
            {
                try { return ((char)Convert.ToInt32(mm.Groups[1].Value, 16)).ToString(); }
                catch { return mm.Value; }
            });
            return v;
        }

        private static string Trim(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= n ? s : s.Substring(0, n) + "...";
        }
    }
}
