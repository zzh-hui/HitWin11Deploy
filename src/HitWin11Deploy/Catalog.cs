using System;
using System.Collections.Generic;

namespace HitWin11Deploy
{
    // 一条部署项的动作类型
    public enum AppKind
    {
        Download,      // 从官方直链下载安装包
        OpenPage,      // 没有稳定直链，打开官网让用户手动下载
        RegIcon,       // 通过注册表开启"桌面系统图标"
        GenBat,        // 由程序生成一个 .bat 到桌面/输出目录
        Driver,        // 驱动总裁：吾爱破解免扫码版（蓝奏云）
        ToggleUpdate   // 关闭 / 开启 Windows 自动更新
    }

    public class AppItem
    {
        public string Id;
        public string Name;
        public string Desc;
        public string Group;
        public AppKind Kind;
        public string Url;         // 下载直链或官网地址
        public string FileName;    // 下载保存文件名
        public string RegClsid;    // 系统图标 CLSID
        public string BatName;     // 生成的 bat 文件名
        public string BatContent;  // 生成的 bat 内容
        public bool BatToDesktop;  // 生成到桌面（默认生成到下载目录）
        public bool Critical;      // 危险/需二次确认

        public AppItem(string id, string name, string group, AppKind kind)
        {
            Id = id; Name = name; Group = group; Kind = kind;
            Desc = ""; Url = ""; FileName = ""; RegClsid = "";
            BatName = ""; BatContent = ""; BatToDesktop = false; Critical = false;
        }
    }

    // 应用清单：覆盖截图里的全部图标（除用户要求省略的 Edge、班歌/校歌文件夹）
    public static class Catalog
    {
        public const string DRIVER_LANZOU = "https://cgpz.lanzn.com/isgd52fb2wqj";
        public const string DRIVER_CODE = "da7e";
        public const string DRIVER_POST = "https://www.52pojie.cn/thread-1982699-1-1.html";

        public static List<AppItem> Build()
        {
            var list = new List<AppItem>();

            // ---------- 一、系统图标（注册表方式，非快捷方式）----------
            Add(list, new AppItem("ic_pc", "此电脑", "系统图标", AppKind.RegIcon)
            {
                Desc = "在桌面显示「此电脑」系统图标（等同 设置→个性化→主题→桌面图标设置）",
                RegClsid = "{20D04FE0-3AEA-1069-A2D8-08002B30309D}"
            });
            Add(list, new AppItem("ic_bin", "回收站", "系统图标", AppKind.RegIcon)
            {
                Desc = "在桌面显示「回收站」系统图标",
                RegClsid = "{645FF040-5081-101B-9F08-00AA002F954E}"
            });
            Add(list, new AppItem("ic_net", "网络", "系统图标", AppKind.RegIcon)
            {
                Desc = "在桌面显示「网络」系统图标",
                RegClsid = "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}"
            });
            Add(list, new AppItem("ic_cpl", "控制面板", "系统图标", AppKind.RegIcon)
            {
                Desc = "在桌面显示「控制面板」系统图标",
                RegClsid = "{26EE0668-A00A-44D7-9371-BEB064C98683}"
            });

            // ---------- 二、常用软件（官方渠道）----------
            Add(list, new AppItem("wechat", "微信", "常用软件", AppKind.Download)
            {
                Desc = "微信 Windows 版 · 官方直链",
                Url = "https://dldir1.qq.com/weixin/Windows/WeChatSetup.exe",
                FileName = "WeChatSetup.exe"
            });
            Add(list, new AppItem("vlc", "VLC media player", "常用软件", AppKind.OpenPage)
            {
                Desc = "开源播放器 · 打开官网下载（版本更新频繁，不写死直链）",
                Url = "https://www.videolan.org/vlc/download-windows.html"
            });
            Add(list, new AppItem("huorong", "火绒安全软件", "常用软件", AppKind.OpenPage)
            {
                Desc = "轻量杀毒 · 打开官网下载个人版（无捆绑）",
                Url = "https://www.huorong.cn/"
            });
            Add(list, new AppItem("hrstore", "火绒应用商店", "常用软件", AppKind.OpenPage)
            {
                Desc = "火绒应用商店 2.0 · 打开官网下载",
                Url = "https://www.huorong.cn/"
            });
            Add(list, new AppItem("office365", "Microsoft 365 ProPlus（PPT/Office）", "常用软件", AppKind.Download)
            {
                Desc = "Office 365 专业增强版 x64 简体中文 · MAS 站给的微软官方 Click-to-Run 部署直链，自动下载安装引导程序（O16GA 零售版）",
                Url = "https://c2rsetup.officeapps.live.com/c2r/download.aspx?ProductreleaseID=O365ProPlusRetail&platform=x64&language=zh-cn&version=O16GA",
                FileName = "Office365_ProPlus_x64_zh-cn.exe"
            });

            // ---------- 三、教学软件（鸿合 / 希沃，无公开直链，开官网手动下）----------
            Add(list, new AppItem("hh3db", "鸿合三点伴", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合教学软件 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhdshd", "鸿合多屏互动", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合多屏互动 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhdriver", "鸿合驱动程序", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合硬件驱动（非通用驱动）· 随设备型号不同，打开鸿合官网按型号获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhspzt", "鸿合视频展台", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合视频展台 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhapp", "鸿合应用中心", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合应用中心 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhmedia", "鸿合媒体中心", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合媒体中心 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("hhlk", "鸿合录课助手", "教学软件", AppKind.OpenPage)
            {
                Desc = "鸿合录课助手 · 打开鸿合官网获取",
                Url = "https://www.hitevision.com/"
            });
            Add(list, new AppItem("seewo5", "希沃白板 5", "教学软件", AppKind.OpenPage)
            {
                Desc = "希沃白板 5 教学软件 · 打开希沃官网获取",
                Url = "https://www.seewo.com/"
            });
            Add(list, new AppItem("seewo_sidebar", "屏幕截图（希沃侧边栏）", "教学软件", AppKind.OpenPage)
            {
                Desc = "截图里「屏幕截图」其实是希沃侧边栏的附加程序 · 打开希沃官网获取",
                Url = "https://www.seewo.com/"
            });

            // ---------- 四、实用脚本 / 小工具 ----------
            Add(list, new AppItem("slide_off", "滑动关机", "实用工具", AppKind.OpenPage)
            {
                Desc = "第三方小工具，无官方固定直链 · 请从原 U 盘或可信来源获取",
                Url = "https://www.52pojie.com/"
            });
            Add(list, new AppItem("bat_boot", "关闭引导界面.bat", "实用工具", AppKind.GenBat)
            {
                Desc = "生成批处理：把开机引导选择界面的倒计时设为 0 秒，开机不再停留（需管理员运行；想恢复就跑「引导时间恢复默认值.bat」）",
                BatName = "关闭引导界面.bat",
                BatContent = BatTexts.CloseBootGuide
            });
            Add(list, new AppItem("bat_timeout", "引导时间恢复默认值.bat", "实用工具", AppKind.GenBat)
            {
                Desc = "生成批处理：把开机引导选择界面的等待时间恢复为默认 5 秒（需管理员运行）",
                BatName = "引导时间恢复默认值.bat",
                BatContent = BatTexts.RestoreBootTimeout
            });
            Add(list, new AppItem("mas_activate", "MAS 激活 Win and office", "实用工具", AppKind.GenBat)
            {
                Desc = "在桌面生成「MAS 激活 Win and office.cmd」，双击后打开 MAS 官方菜单，由你自己选择激活方式（脚本不自动激活）",
                BatName = "MAS 激活 Win and office.cmd",
                BatContent = BatTexts.MasActivate,
                BatToDesktop = true
            });

            // ---------- 五、系统设置（可选，不再强制）----------
            Add(list, new AppItem("no_update", "关闭 Windows 自动更新", "系统设置", AppKind.ToggleUpdate)
            {
                Desc = "可选：禁用自动更新以避免鸿合老硬件不兼容。会同时生成「打开/关闭自动更新」两个中文命名脚本，可随时恢复。",
                Critical = true
            });

            // ---------- 六、驱动（独立区，吾爱破解免扫码版）----------
            Add(list, new AppItem("drvceo", "驱动总裁（吾爱免扫码版）", "驱动", AppKind.Driver)
            {
                Desc = "v2.18.0.10 免扫码绿色单文件版 · 已去除 QQ 游戏/软件魔盒/biubiu 等捆绑 · 蓝奏云直链（不用官网版，官网版会装第三方程序）",
                Url = DRIVER_LANZOU
            });

            return list;
        }

        private static void Add(List<AppItem> list, AppItem item)
        {
            list.Add(item);
        }
    }

    public static class BatTexts
    {
        public const string CloseBootGuide =
            "@echo off\n" +
            "chcp 65001 >nul\n" +
            "title 关闭引导界面\n" +
            "echo 正在关闭开机引导选择界面（把倒计时设为 0 秒）...\n" +
            "bcdedit /set {bootmgr} timeout 0 >nul 2>&1\n" +
            "echo 完成（引导选择等待时间 = 0 秒，开机不再停留）。\n" +
            "echo 需要恢复时请运行「引导时间恢复默认值.bat」（默认 5 秒）。\n" +
            "echo 注意：本脚本需要以管理员身份运行。\n" +
            "pause\n";

        public const string RestoreBootTimeout =
            "@echo off\n" +
            "chcp 65001 >nul\n" +
            "title 引导时间恢复默认值\n" +
            "echo 正在把开机引导选择界面的等待时间设为默认 5 秒...\n" +
            "bcdedit /set {bootmgr} timeout 5 >nul 2>&1\n" +
            "echo 完成（等待时间 = 5 秒）。\n" +
            "echo 提示：若系统只有一个 Windows 11 引导，这个值实际看不出差别，但保留以防多系统。\n" +
            "echo 注意：本脚本需要以管理员身份运行。\n" +
            "pause\n";

        public const string DisableUpdate =
            "@echo off\n" +
            "chcp 65001 >nul\n" +
            "title 关闭自动更新\n" +
            "echo 正在关闭 Windows 自动更新...\n" +
            "reg add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\" /v NoAutoUpdate /t REG_DWORD /d 1 /f >nul 2>&1\n" +
            "net stop wuauserv >nul 2>&1\n" +
            "echo 完成。需要恢复时请运行「打开自动更新」。\n" +
            "pause\n";

        public const string EnableUpdate =
            "@echo off\n" +
            "chcp 65001 >nul\n" +
            "title 打开自动更新\n" +
            "echo 正在恢复 Windows 自动更新...\n" +
            "reg delete \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\" /v NoAutoUpdate /f >nul 2>&1\n" +
            "net start wuauserv >nul 2>&1\n" +
            "echo 完成。自动更新已恢复。\n" +
            "pause\n";

        public const string MasActivate =
            "@echo off\n" +
            "chcp 65001 >nul\n" +
            "title MAS 激活 Win and office\n" +
            "echo ============================================\n" +
            "echo   MAS (Microsoft Activation Scripts)\n" +
            "echo   官网：https://massgrave.dev\n" +
            "echo ============================================\n" +
            "echo.\n" +
            "echo 正在打开 MAS 菜单，请在菜单里自行选择绿色选项。\n" +
            "echo （本脚本只负责打开菜单，不自动执行任何激活。）\n" +
            "echo.\n" +
            "powershell -NoProfile -ExecutionPolicy Bypass -Command \"irm https://get.activated.win | iex\"\n" +
            "echo.\n" +
            "pause\n";
    }
}
