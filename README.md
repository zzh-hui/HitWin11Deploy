# HitWin11Deploy

给使用鸿合系统、自行重装官方 Win11 后缺少常用应用与驱动的用户准备的部署工具。

> 老版本是一打开就后台闷头下载、并强制关闭自动更新。新版（v2）已彻底改掉这个行为：**所有项目默认都不勾选，绝不自动下载；只下载你勾选项，且只下载、不自动安装。**

---

## 它做什么 / 不做什么

**做：**
- 把桌面截图里那些图标，按类别整理成一个清单，让你**自己勾选**要部署哪些。
- 勾选后点「开始部署」，逐项执行并实时显示进度与日志。
- 绝大多数项目已换成**官方直链**：微信、VLC 64 位、火绒、火绒应用商店、Office 365、鸿合系列、希沃白板 5 都是自动下载；只有确实没有公开直链的（鸿合三点伴、滑动关机、希沃侧边栏）才打开官网。
- 系统图标用**注册表开关**的方式开启，等价于「设置 → 个性化 → 主题 → 桌面图标设置」，**不是往桌面扔快捷方式**。
- 驱动总裁单独放在「驱动」分类，使用**吾爱破解免扫码绿色版**（蓝奏云），不用官网版。
- 「关闭 Windows 自动更新」变成**可选项**，而且只生成脚本、不自动执行。

**不做：**
- 打开时不下载任何东西。
- 不自动安装任何软件（下载完由你手动运行）。
- 不改系统核心设置、不注入 Explorer、不改分辨率。
- 驱动总裁**绝不使用官网版**（官网版会静默安装 biubiu 加速器、软件魔盒、QQ 游戏等第三方程序）。

---

## 桌面图标对应关系

截图里的图标已按下面方式归类；其中 **Edge** 属于 Win11 系统自带、**班歌/校歌**文件夹按你的要求已省略，均不在清单里。

| 截图里的图标 | 在工具里的处理 |
|---|---|
| 此电脑 | 系统图标分类 · 注册表开启 |
| 回收站 | 系统图标分类 · 注册表开启 |
| 网络 | 系统图标分类 · 注册表开启 |
| 控制面板 | 系统图标分类 · 注册表开启 |
| 微信 | 常用软件 · 官方直链下载 |
| VLC media player（64 位） | 常用软件 · 自动下载官方 64 位安装包（3.0.24；Win11 无 32 位系统） |
| PPT | **Microsoft 365 ProPlus（Office 365）** · 常用软件 · MAS 站给的微软官方 Click-to-Run 直链自动下载安装引导程序 |
| 火绒安全软件 / 火绒应用商店 | 常用软件 · 官方直链下载（x64） |
| 鸿合三点伴 | 教学软件 · 课后服务平台，无公开客户端，打开官方站点 |
| 鸿合多屏互动 | 教学软件 · 官方直链下载「鸿合投屏接收端」（现行版本） |
| 鸿合驱动程序 | 教学软件 · 官方直链下载「鸿合服务程序」（白板/触摸联动） |
| 鸿合视频展台 / 应用中心 / 媒体中心 / 录课助手 | 教学软件 · 官方下载站直链下载 |
| 希沃白板 5 | 教学软件 · 希沃官方直链，自动取最新版 |
| 屏幕截图 | **希沃侧边栏的附加程序**，随「希沃管家（大板端）」安装 · 打开希沃下载中心 |
| 滑动关机 | 实用工具 · 无官方固定直链，打开吾爱破解等你自行获取 |
| 关闭引导界面.bat | 实用工具 · 由工具生成该脚本 |
| 引导时间恢复默认值.bat | 实用工具 · 由工具生成该脚本 |
| MAS 激活 Win and office | 实用工具 · 从 exe 内嵌资源**离线释放到桌面**的 `MAS 激活 Win and office.cmd`（即 MAS 官方 MAS_AIO.cmd 原样），双击后自行选择激活方式 |
| Microsoft Edge | 系统自带，已省略 |
| 班歌，校歌（文件夹） | 按你的要求已省略 |

---

## 下载源一览（全部为官方链接）

除标注「打开官网」的以外，勾选后都会自动下载。鸿合系列的直链来自鸿合官方软件下载站 <https://pie.hitecloud.cn/pie>（鸿合官网「软件下载」入口指向的就是这里）。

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
| 教学软件 | 希沃管家（含侧边栏/截图） | 1.6.9.4019 / 127 MB | `https://e.seewo.com/download/file?code=SeewoServiceSetup` | 直链下载（自动取最新） |
| 教学软件 | 鸿合三点伴 | 课后服务平台，无 PC 客户端 | <https://www.hhsdb.com/> | 打开官网 |
| 教学软件 | 屏幕截图（希沃侧边栏） | 随希沃管家安装 | <https://seewo.com/support/customer/download> | 打开官网 |
| 驱动 | 驱动总裁（吾爱免扫码版） | 2.18.0.10 | <https://cgpz.lanzn.com/isgd52fb2wqj>（提取码 `da7e`） | 打开蓝奏云 |
| 实用工具 | MAS 激活 Win and office | MAS_AIO.cmd v3.14 | 内嵌 exe 资源，离线释放到桌面 | 无需下载 |
| 实用工具 | 滑动关机 | 第三方小工具 | <https://www.52pojie.com/> | 自行获取 |

> 鸿合下载站的产品页是动态加载的，直接给「下载按钮」的 final URL（即 `appmarket.hitecloud.cn` 上的安装包地址），版本固定，链接长期有效；想自己挑版本就去 <https://pie.hitecloud.cn/pie>。
> 希沃、火绒用的是官方「取最新版」接口，版本升级后不用改代码。

---

## 驱动总裁（重要）

你 U 盘里的源文件没了，md 里写的是「吾爱破解中删掉自动安装第三方软件的修改版」。已找到对应版本并内置到工具里：

- **版本**：v2.18.0.10 免扫码登录绿色单文件版（作者 CGPZ，吾爱破解）
- **特点**：去除主程序更新提示、去除工具箱/电脑诊所/官方商城按钮、去除二维码推广、禁止系统部署时劫持浏览器主页、**禁止一键安装后静默下载安装 QQ 游戏等第三方程序**、免扫码登录。
- **蓝奏云**：<https://cgpz.lanzn.com/isgd52fb2wqj>　提取码：`da7e`
- **吾爱原帖**：<https://www.52pojie.cn/thread-1982699-1-1.html>

> 按你的要求，链接指向**蓝奏云**（其他网盘限速严重）。点「开始部署」里的驱动项会打开蓝奏云页面，并自动把提取码 `da7e` 复制到剪贴板。
>
> 原帖特别提示：单文件用 easy7z 打包，**请直接双击运行，不要先解压到压缩包**，否则需要扫码；驱动安装涉及系统底层敏感操作，杀软拦截时请放行。

启动菜单等待时间、关闭引导界面等脚本都可由工具生成，抹掉后也能恢复。

---

## 使用

1. 下载 `bin/Release/HitWin11Deploy.exe` 到 Windows 电脑（建议右键**以管理员身份运行**，系统图标/自动更新相关操作需要权限）。
2. 在左侧切换分类，右侧勾选你要的项目。**默认一个都不勾选。**
3. 点「开始部署」，确认清单后开始。只有「官方直链下载」会自动下载到你桌面的 `HitWin11Deploy_下载` 文件夹，其余是打开网页或生成脚本。
4. 下载完的安装包请**手动运行**安装。

生成/下载的脚本里，`关闭自动更新.bat` 与 `打开自动更新.bat` 成对出现，随时可恢复。还有一对引导界面脚本，都是管理员运行：

- `关闭引导界面.bat`：把开机引导选择界面的**倒计时设为 0 秒**（`bcdedit /set {bootmgr} timeout 0`），开机不再停留——这就是你原来那个 cmd 的做法。
- `引导时间恢复默认值.bat`：把等待时间**恢复为默认 5 秒**（`bcdedit /set {bootmgr} timeout 5`）。如果系统只有一个 Windows 11 引导，这个值实际看不出差别，但保留以防多系统。

---

## Office 365 与 MAS 激活脚本

- **PPT / Office**：你原本用的是 MAS 站给的微软官方 Click-to-Run 部署直链，工具已把它作为「Microsoft 365 ProPlus（PPT/Office）」放进常用软件，自动下载安装引导程序：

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
├─ src/HitWin11Deploy/
│  ├─ Program.cs         程序入口
│  ├─ Catalog.cs         应用清单（图标映射、下载源、脚本内容）
│  ├─ NativeMethods.cs   Win32 接口（桌面刷新、管理员检测）
│  ├─ Deployer.cs        部署执行器（下载/注册表/脚本/打开网页）
│  └─ MainForm.cs        主界面（分组导航 + 勾选清单 + 日志）
└─ bin/Release/HitWin11Deploy.exe
```

改应用清单、下载源或脚本内容，编辑 `Catalog.cs` 后重新编译即可。

---

## 说明

- 本工具仅做「列清单 + 按需下载 + 生成脚本」，不捆绑、不静默安装任何第三方程序。
- 鸿合、希沃的安装包全部取自官方渠道：鸿合来自官网「软件下载」入口（`pie.hitecloud.cn`），希沃来自 `e.seewo.com` 官方下载接口，不经过第三方下载站。
- 驱动总裁修改版版权归原作者与原软件厂商所有，仅供参考与交流，请于下载后 24 小时内删除；如需商用请购买正版。
