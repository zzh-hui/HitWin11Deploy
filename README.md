# HitWin11Deploy

面向自行重装官方 Win11 后缺少常用软件和驱动的鸿合一体机用户。

> 老版本是一打开就后台闷头下载、并强制关闭自动更新。新版（v2）已彻底改掉这个行为：**所有项目默认都不勾选，绝不自动下载；只下载你勾选项，且只下载、不自动安装。**

---

## 它做什么 / 不做什么

**做：**
- 把重装系统后要补的软件和桌面系统图标，按类别整理成清单，让你**自己勾选**要部署哪些。
- 勾选后点「开始部署」，逐项执行并实时显示进度与日志。
- 绝大多数项目已换成**官方直链**：微信、VLC 64 位、火绒、火绒应用商店、Office 365、鸿合系列、希沃白板 5 都是自动下载；鸿合三点伴没有网页直链，改成装好「鸿合应用中心」后在应用中心里下载。
- 系统图标用**注册表开关**的方式开启，等价于「设置 → 个性化 → 主题 → 桌面图标设置」，**不是往桌面扔快捷方式**。
- 驱动总裁单独放在「驱动」分类，使用**吾爱破解免扫码绿色版**（蓝奏云），不用官网版。
- 「关闭 Windows 自动更新」变成**可选项**，而且只生成脚本、不自动执行。

**不做：**
- 打开时不下载任何东西。
- 不自动安装任何软件（下载完由你手动运行）。
- 不替换系统文件、不注入进程、不装驱动级组件；只动「桌面图标开关」和「引导等待时间」，都能在系统设置里改回去。
- 驱动总裁**绝不使用官网版**（官网版会静默安装 biubiu 加速器、软件魔盒、QQ 游戏等第三方程序）。

---

## 桌面对象与清单的对应

桌面上常见的系统图标和常用软件，按下面这张表处理。**Edge** 是 Win11 自带浏览器，不在部署范围内。

| 桌面上的对象 | 在工具里的处理 |
|---|---|
| 此电脑 | 系统图标分类 · 注册表开启 |
| 回收站 | 系统图标分类 · 注册表开启 |
| 网络 | 系统图标分类 · 注册表开启 |
| 控制面板 | 系统图标分类 · 注册表开启 |
| 微信 | 常用软件 · 官方直链下载 |
| VLC media player（64 位） | 常用软件 · 自动下载官方 64 位安装包（3.0.24；Win11 无 32 位系统） |
| PPT | **Microsoft 365 ProPlus（Office 365）** · 常用软件 · 微软官方 Click-to-Run 直链，自动下载安装引导程序 |
| 火绒安全软件 / 火绒应用商店 | 常用软件 · 官方直链下载（x64） |
| 鸿合三点伴 | 教学软件 · 没有网页直链，装好「鸿合应用中心」后在应用中心里下载 |
| 鸿合多屏互动 | 教学软件 · 官方直链下载「鸿合投屏接收端」（现行版本） |
| 鸿合驱动程序 | 教学软件 · 官方直链下载「鸿合服务程序」（白板/触摸联动） |
| 鸿合视频展台 / 应用中心 / 媒体中心 / 录课助手 | 教学软件 · 官方下载站直链下载 |
| 希沃白板 5 | 教学软件 · 希沃官方直链，自动取最新版 |
| 滑动关机 | 实用工具 · 在桌面创建快捷方式，指向系统自带的 `SlideToShutDown.exe` |
| 关闭引导界面.bat | 实用工具 · 由工具生成该脚本 |
| 引导时间恢复默认值.bat | 实用工具 · 由工具生成该脚本 |
| MAS 激活 Win and office | 实用工具 · 从 exe 内嵌资源**离线释放到桌面**的 `MAS 激活 Win and office.cmd`（即 MAS 官方 MAS_AIO.cmd 原样），双击后自行选择激活方式 |
| Microsoft Edge | 系统自带，已省略 |

---

## 下载源一览（全部为官方链接）

除驱动总裁要打开蓝奏云页面外，勾选后都会自动下载。鸿合系列的直链来自鸿合官方软件下载站 <https://pie.hitecloud.cn/pie>（鸿合官网「软件下载」入口指向的就是这里）。

| 分类 | 软件 | 版本 / 大小 | 下载地址 | 方式 |
|---|---|---|---|---|
| 常用软件 | 微信 | 官方最新 | `https://dldir1.qq.com/weixin/Windows/WeChatSetup.exe` | 直链下载 |
| 常用软件 | VLC media player | 3.0.24 / 43 MB（64 位） | `https://free.nchc.org.tw/vlc/vlc/3.0.24/win64/vlc-3.0.24-win64.exe` | 直链下载 |
| 常用软件 | 火绒安全软件 | 6.0.13.4 / 72 MB（x64） | `https://www.huorong.cn/product/downloadHr60.php?pro=hr60&plat=x64UrlAll` | 直链下载（自动取最新） |
| 常用软件 | 火绒应用商店 | 2.0.0.4 / 97 MB | `https://www.huorong.cn/product/download.php?pro=appstore2` | 直链下载 |
| 常用软件 | Microsoft 365 ProPlus | O16GA / x64 / 简体中文 | [微软 Click-to-Run 直链](https://c2rsetup.officeapps.live.com/c2r/download.aspx?ProductreleaseID=O365ProPlusRetail&platform=x64&language=zh-cn&version=O16GA) | 直链下载 |
| 教学软件 | 鸿合投屏（多屏互动） | 3.1.6 / 209 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2026-10-30/9b5f874d82f04323ac5e6121ad151e44/%E9%B8%BF%E5%90%88%E6%8A%95%E5%B1%8F_%E6%8E%A5%E6%94%B6%E7%AB%AF_windows_3.1.6.exe) | 直链下载 |
| 教学软件 | 鸿合服务程序（驱动） | 8.3.3 / 51 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2022-04-22/970704f33b4240c9a3ad43c095b01bf7/%E9%B8%BF%E5%90%88%E6%9C%8D%E5%8A%A1%E7%A8%8B%E5%BA%8F.exe) | 直链下载 |
| 教学软件 | 鸿合视频展台 | 9.0.1.20260106 / 234 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2026-10-28/2f776be76d27435f94f76760099c0509/%E9%B8%BF%E5%90%88%E8%A7%86%E9%A2%91%E5%B1%95%E5%8F%B0_Windows_V9.0.1.20260106.exe) | 直链下载 |
| 教学软件 | 鸿合应用中心 | 1.0.1.20231101 / 81 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2024-01-24/e6b34e97230d406fb9eeee14d9bffda0/%E9%B8%BF%E5%90%88%E5%BA%94%E7%94%A8%E4%B8%AD%E5%BF%83.exe) | 直链下载 |
| 教学软件 | 鸿合媒体中心 | 1.0.1.20230901 / 62 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2023-12-20/22de2caa731245ac9fa81bb4b21604b7/HitemcPresenterPro.exe) | 直链下载 |
| 教学软件 | 鸿合录课助手 | 4.0.1.20240806 / 94 MB | [鸿合官方下载站](https://appmarket.hitecloud.cn/appMarket/package/2025-04-18/ad8ecfcf018c473abe6a9003ffe64697/%E9%B8%BF%E5%90%88%E5%BD%95%E8%AF%BE%E5%8A%A9%E6%89%8B.exe) | 直链下载 |
| 教学软件 | 希沃白板 5 | 5.2.4.12240 / 238 MB | `https://e.seewo.com/download/file?code=EasiNote5` | 直链下载（自动取最新） |
| 驱动 | 驱动总裁（吾爱免扫码版） | 2.18.0.10 | <https://cgpz.lanzn.com/isgd52fb2wqj>（提取码 `da7e`） | 打开蓝奏云 |
| 实用工具 | MAS 激活 Win and office | MAS_AIO.cmd v3.14 | 内嵌 exe 资源，离线释放到桌面 | 无需下载 |
| 实用工具 | 滑动关机 | Win10/11 内置 | 系统自带，无需下载 | 创建桌面快捷方式 |

> 鸿合三点伴没有网页直链，只能装好「鸿合应用中心」后在应用中心里下载，所以不单列下载地址。
> 鸿合下载站的产品页是动态加载的，直接给「下载按钮」的 final URL（即 `appmarket.hitecloud.cn` 上的安装包地址），版本固定，链接长期有效；想自己挑版本就去 <https://pie.hitecloud.cn/pie>。
> 希沃、火绒用的是官方「取最新版」接口，版本升级后不用改代码。

---

## 驱动总裁（重要）

驱动总裁不用官网版——官网安装包会静默装 biubiu 加速器、软件魔盒、QQ 游戏这些东西。这里选的是吾爱破解上那个删掉自动安装行为的修改版：

- **版本**：v2.18.0.10 免扫码登录绿色单文件版（作者 CGPZ，吾爱破解）
- **特点**：去除主程序更新提示、去除工具箱/电脑诊所/官方商城按钮、去除二维码推广、禁止系统部署时劫持浏览器主页、**禁止一键安装后静默下载安装 QQ 游戏等第三方程序**、免扫码登录。
- **蓝奏云**：<https://cgpz.lanzn.com/isgd52fb2wqj>　提取码：`da7e`
- **吾爱原帖**：<https://www.52pojie.cn/thread-1982699-1-1.html>

> 下载走**蓝奏云**，其他网盘限速太狠。点「开始部署」里的驱动项会打开蓝奏云页面，并自动把提取码 `da7e` 复制到剪贴板。
>
> 原帖特别提示：单文件用 easy7z 打包，**请直接双击运行，不要先解压到压缩包**，否则需要扫码；驱动安装涉及系统底层敏感操作，杀软拦截时请放行。

启动菜单等待时间、关闭引导界面等脚本都可由工具生成，抹掉后也能恢复。

---

## 使用

到 [Releases](https://github.com/zzh-hui/HitWin11Deploy/releases/latest) 下载两个文件，**一起放在桌面**：

- `HitWin11Deploy.exe`：程序本体，绿色版，双击运行。
- `Uninstall-HitWin11Deploy.bat`：卸载脚本，和 exe 放在同一目录（下载后可以自己改名，不影响使用）。

1. 直接双击桌面上的 `HitWin11Deploy.exe`。系统图标和自动更新相关操作需要权限，建议右键**以管理员身份运行**。它要往桌面生成脚本和快捷方式，所以别放进 `C:\Program Files`，放桌面或别的可写目录最省事。
2. 在左侧切换分类，右侧勾选你要的项目。**默认一个都不勾选。** 勾选状态会跨分类保留：在不同页选的项目会一起记着，切来切去不会丢。
3. 点「开始部署」，确认清单后开始。只有「官方直链下载」会自动下载到你桌面的 `HitWin11Deploy_下载` 文件夹，其余是打开网页或生成脚本。下载优先用系统自带的 curl 断点续传，老系统退回 BITS，都没有再用内置下载器；中断后重跑会从断点继续，点「取消」能立刻停下。
4. 下载完的安装包请**手动运行**安装。

用完了想清掉，双击 `Uninstall-HitWin11Deploy.bat`：它会结束正在运行的程序、删掉 exe，再问你要不要一并删除 `HitWin11Deploy_下载` 里的安装包，最后把卸载脚本自己也删掉。

生成/下载的脚本里，`关闭自动更新.bat` 与 `打开自动更新.bat` 成对出现，随时可恢复。还有一对引导界面脚本，都是管理员运行：

- `关闭引导界面.bat`：把开机引导选择界面的**倒计时设为 0 秒**（`bcdedit /set {bootmgr} timeout 0`），开机直接进系统不停留。
- `引导时间恢复默认值.bat`：把等待时间**恢复为默认 5 秒**（`bcdedit /set {bootmgr} timeout 5`）。如果系统只有一个 Windows 11 引导，这个值实际看不出差别，但保留以防多系统。

---

## Office 365 与 MAS 激活脚本

- **PPT / Office**：Office 用 MAS 站提供的微软官方 Click-to-Run 部署直链，工具把它作为「Microsoft 365 ProPlus（PPT/Office）」放进常用软件，自动下载安装引导程序：

  ```
  https://c2rsetup.officeapps.live.com/c2r/download.aspx?ProductreleaseID=O365ProPlusRetail&platform=x64&language=zh-cn&version=O16GA
  ```

  装的是 Office 365 专业增强版零售版、x64、简体中文、O16GA 通道。下载后运行引导程序即可在线安装。

- **MAS 激活脚本**：用的就是 **MAS 官方仓库里的 `MAS_AIO.cmd`（v3.14，原样不改）**，没有自己造轮子。官方脚本已**作为嵌入资源打包进 exe**，勾选该项后直接从 exe 里释放到**桌面**并重命名为 `MAS 激活 Win and office.cmd`——**释放过程完全离线，不依赖任何下载源**（避免 GitHub API 匿名限流、raw 被墙、CDN 拒绝 .cmd 等问题）。双击后由你自己在菜单里选激活方式，激活本身需要联网，杀软可能报毒，按需放行。

  > 官方脚本源码见仓库 `assets/MAS_AIO.cmd`（与 exe 内嵌内容逐字节一致）。激活脚本仅用于你自有/授权设备的部署场景，请遵守软件许可协议。

---

## 从源码编译

需要 .NET Framework 4.0 或更高（Win7 起系统自带 4.0）：

```
build.bat
```

编译产物在 `bin/Release/HitWin11Deploy.exe`。程序用 C# WinForms 编写，兼容 Win7 / 8 / 10 / 11。

---

## 目录结构

```
HitWin11Deploy/
├─ README.md
├─ build.bat
├─ assets/MAS_AIO.cmd     MAS 官方脚本（构建时作为嵌入资源打进 exe）
├─ uninstall/
│  └─ Uninstall-HitWin11Deploy.bat   绿色版的卸载脚本，随 Release 一起发布
├─ src/HitWin11Deploy/
│  ├─ Program.cs         程序入口
│  ├─ Catalog.cs         应用清单（对象映射、下载源、脚本内容）
│  ├─ NativeMethods.cs   Win32 接口（桌面刷新、管理员检测）
│  ├─ Deployer.cs        部署执行器（下载/注册表/脚本/打开网页）
│  └─ MainForm.cs        主界面（分组导航 + 勾选清单 + 日志）
└─ bin/Release/HitWin11Deploy.exe
```

改应用清单、下载源或脚本内容，编辑 `Catalog.cs` 后重新编译即可。

---

## 说明

- 本工具仅做「列清单 + 按需下载 + 开关桌面图标 + 生成脚本」，不捆绑、不静默安装任何第三方程序。
- 鸿合、希沃的安装包全部取自官方渠道：鸿合来自官网「软件下载」入口（`pie.hitecloud.cn`），希沃来自 `e.seewo.com` 官方下载接口，不经过第三方下载站。
- 驱动总裁修改版版权归原作者与原软件厂商所有，仅供参考与交流，请于下载后 24 小时内删除；如需商用请购买正版。
