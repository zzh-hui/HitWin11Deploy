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
        Shortcut,      // 由程序创建桌面快捷方式（指向系统自带程序）
        FetchScript,   // 从仓库下载官方脚本（MAS_AIO.cmd）到桌面并改名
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
        public string TargetPath;  // 快捷方式指向的目标（可用 %windir% 等环境变量）
        public bool BatToDesktop;  // 生成到桌面（默认生成到下载目录）
        public bool Critical;      // 危险/需二次确认

        public AppItem(string id, string name, string group, AppKind kind)
        {
            Id = id; Name = name; Group = group; Kind = kind;
            Desc = ""; Url = ""; FileName = ""; RegClsid = "";
            BatName = ""; BatContent = ""; TargetPath = "";
            BatToDesktop = false; Critical = false;
        }
    }

    // 应用清单：覆盖重装系统后常用的软件与桌面系统图标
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
            Add(list, new AppItem("qq", "QQ（64 位）", "常用软件", AppKind.Download)
            {
                Desc = "QQ NT 版 9.9.38 x64（2026-12 官方最新版）· 腾讯官网 Windows 版下载按钮的官方直链，无捆绑。新版发布后直链可能失效，届时到 im.qq.com/pcqq 手动下载即可",
                Url = "https://qqdl.gtimg.cn/qqfile/QQNTV2/9.9.38/release/35c0ae46/QQ_9.9.38_261207_x64_01.exe",
                FileName = "QQ_9.9.38_x64.exe"
            });
            Add(list, new AppItem("vlc", "VLC media player（64 位）", "常用软件", AppKind.Download)
            {
                Desc = "开源播放器 · 官方 64 位安装包 3.0.24（Win11 只有 64 位，ARM64 机型请到官网选 ARM64 版）",
                Url = "https://free.nchc.org.tw/vlc/vlc/3.0.24/win64/vlc-3.0.24-win64.exe",
                FileName = "vlc-3.0.24-win64.exe"
            });
            Add(list, new AppItem("huorong", "火绒安全软件（64 位）", "常用软件", AppKind.Download)
            {
                Desc = "轻量杀毒 · 官方直链（自动取最新 x64 版，无捆绑）",
                Url = "https://www.huorong.cn/product/downloadHr60.php?pro=hr60&plat=x64UrlAll",
                FileName = "HRSword-x64.exe"
            });
            Add(list, new AppItem("hrstore", "火绒应用商店", "常用软件", AppKind.Download)
            {
                Desc = "火绒应用商店 2.0 · 官方直链",
                Url = "https://www.huorong.cn/product/download.php?pro=appstore2",
                FileName = "HrAppStore2.exe"
            });
            Add(list, new AppItem("office365", "Microsoft 365 ProPlus（PPT/Office）", "常用软件", AppKind.Download)
            {
                Desc = "Office 365 专业增强版 x64 简体中文 · MAS 站给的微软官方 Click-to-Run 部署直链，自动下载安装引导程序（O16GA 零售版）",
                Url = "https://c2rsetup.officeapps.live.com/c2r/download.aspx?ProductreleaseID=O365ProPlusRetail&platform=x64&language=zh-cn&version=O16GA",
                FileName = "Office365_ProPlus_x64_zh-cn.exe"
            });

            // ---------- 三、教学软件（鸿合 / 希沃，走官方直链）----------
            Add(list, new AppItem("hhdshd", "鸿合多屏互动（鸿合投屏）", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 鸿合投屏接收端 3.1.6（多屏互动的现行版本，手机投屏/反控）",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2026-10-30/9b5f874d82f04323ac5e6121ad151e44/%E9%B8%BF%E5%90%88%E6%8A%95%E5%B1%8F_%E6%8E%A5%E6%94%B6%E7%AB%AF_windows_3.1.6.exe",
                FileName = "HiteShare_Receiver_3.1.6.exe"
            });
            Add(list, new AppItem("hhdriver", "鸿合驱动程序（服务程序）", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 服务程序 8.3.3（白板软件与硬件联动，重装系统后修复触摸/白板驱动）",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2022-04-22/970704f33b4240c9a3ad43c095b01bf7/%E9%B8%BF%E5%90%88%E6%9C%8D%E5%8A%A1%E7%A8%8B%E5%BA%8F.exe",
                FileName = "HiteService_8.3.3.exe"
            });
            Add(list, new AppItem("hhspzt", "鸿合视频展台", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 视频展台 9.0.1.20260106",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2026-10-28/2f776be76d27435f94f76760099c0509/%E9%B8%BF%E5%90%88%E8%A7%86%E9%A2%91%E5%B1%95%E5%8F%B0_Windows_V9.0.1.20260106.exe",
                FileName = "HiteVisualizer_9.0.1.exe"
            });
            Add(list, new AppItem("hhapp", "鸿合应用中心", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 应用中心 1.0.1。鸿合三点伴等教学应用没有网页直链，装好应用中心后在应用中心里下载",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2024-01-24/e6b34e97230d406fb9eeee14d9bffda0/%E9%B8%BF%E5%90%88%E5%BA%94%E7%94%A8%E4%B8%AD%E5%BF%83.exe",
                FileName = "HiteAppCenter_1.0.1.exe"
            });
            Add(list, new AppItem("hhmedia", "鸿合媒体中心", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 媒体中心 1.0.1",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2023-12-20/22de2caa731245ac9fa81bb4b21604b7/HitemcPresenterPro.exe",
                FileName = "HiteMediaCenter_1.0.1.exe"
            });
            Add(list, new AppItem("hhlk", "鸿合录课助手", "教学软件", AppKind.Download)
            {
                Desc = "鸿合官方下载站 · 录课助手 4.0.1",
                Url = "https://appmarket.hitecloud.cn/appMarket/package/2025-04-18/ad8ecfcf018c473abe6a9003ffe64697/%E9%B8%BF%E5%90%88%E5%BD%95%E8%AF%BE%E5%8A%A9%E6%89%8B.exe",
                FileName = "HiteRecord_4.0.1.exe"
            });
            Add(list, new AppItem("seewo5", "希沃白板 5", "教学软件", AppKind.Download)
            {
                Desc = "希沃官方直链 · 白板 5 Windows 版（自动取最新版）",
                Url = "https://e.seewo.com/download/file?code=EasiNote5",
                FileName = "EasiNote5_Setup.exe"
            });
            // ---------- 四、实用脚本 / 小工具 ----------
            Add(list, new AppItem("slide_off", "滑动关机", "实用工具", AppKind.Shortcut)
            {
                Desc = "在桌面创建快捷方式，指向系统自带的 SlideToShutDown.exe（Win10/11 内置，图标用该程序自带的，不下载任何东西）",
                TargetPath = @"%windir%\System32\SlideToShutDown.exe",
                BatName = "滑动关机.lnk",
                BatToDesktop = true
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
            Add(list, new AppItem("mas_activate", "MAS 激活 Win and office", "实用工具", AppKind.FetchScript)
            {
                Desc = "从程序内嵌资源离线释放 MAS 官方脚本（MAS_AIO.cmd v3.14，原样不改）到桌面，重命名为「MAS 激活 Win and office.cmd」，双击后由你自己在菜单里选择激活方式",
                BatName = "MAS 激活 Win and office.cmd",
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
                Desc = "2.18.0.10 免扫码绿色单文件版 · 安装完成页若有 biubiu / 软件魔盒勾选，请取消\n勾选后自动填提取码、自动取直链并下载，不打开网页（失败时回退到浏览器手动下载）",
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
    }
}
