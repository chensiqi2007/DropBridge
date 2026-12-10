<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/dropbridge-white.png">
  <img src="assets/dropbridge.png" alt="DropBridge 图标" width="128" height="128">
</picture>

# DropBridge

**在 Windows 上与 iPhone / iPad / Mac 双向隔空投送（AirDrop）文件**

iPhone 不用装 App · 100% 本地无线直连 · 零云端中转 · 不影响电脑原有 Wi-Fi · 现代苹果风界面

[![平台](https://img.shields.io/badge/平台-Windows%2010%20%2F%2011%20x64-0078D4)](#安装与运行)
[![网卡](https://img.shields.io/badge/网卡-RTL8821CU%20%2F%208811CU-555)](#需要什么)
[![状态](https://img.shields.io/badge/状态-已支持双向收发-green)](#状态与实测)
[![商店](https://img.shields.io/badge/Store-URLTime.DropBridge-blue)](https://apps.microsoft.com/detail/9P70X6FFXFFV)
[![许可证](https://img.shields.io/badge/许可证-MIT-green)](LICENSE)

[核心特性](#核心特性) · [界面展示](#界面展示) · [需要什么](#需要什么) · [安装与运行](#安装与运行) · [工作原理](#工作原理) · [状态与实测](#状态与实测) · [常见问题](#常见问题)

</div>

---

<p align="center">
  <img src="assets/screenshots/overview.png" alt="DropBridge 概览与核心特性" width="95%">
</p>

## 核心特性

- 📱 **原生双向隔空投送**：
  - **手机 ➔ 电脑**：iPhone 分享面板原生识别「DropBridge」，直接点击投送；
  - **电脑 ➔ 手机**：主窗口支持拖拽投送、右键托盘投送，以及系统级「发送到」右键菜单集成；自动嗅探附近 Apple 设备并快速建立连接。
- 🔒 **100% 本地无线直连**：
  - 基于 AWDL（Apple Wireless Direct Link）协议与低功耗蓝牙（BLE），两端直接建立链路本地 IPv6 连接；
  - **完全不经过云端服务器**，不消耗外网宽带，从物理链路上杜绝隐私泄露（见 [隐私权原则](docs/PRIVACY.md)）。
- 📷 **实况照片与一键图片复制**：
  - 完整接收 iPhone 实况照片（Live Photos），可自动生成高质量静态副本（`-still.jpg`）；
  - 收到图片后中央无边框卡片实时缩略图预览，支持 **一键复制图片到剪贴板**，粘贴即用。
- ⚙️ **照片与文件独立自动处理**：
  - 照片与普通文件独立分开配置：可单独设置「投送后自动打开」、「自动打开所在文件夹」；
  - 强制安全防护：自动识别并拦截 `.exe/.bat/.cmd/.ps1/.lnk` 等高危可执行文件，防止误打开。
- 🎨 **现代苹果风设计与高分屏优化**：
  - 现代化 6 页签原生主界面（Rust eframe）与任务栏托盘快捷小窗，自动跟随系统浅色/深色主题；
  - 启用 Per-Monitor V2 DPI Awareness，在 100%–200% 系统缩放下文字与图标均 1:1 锐利清晰；
  - 单击托盘弹出状态卡片，提供快捷开关、历史记录与一键 BLE 脉冲唤醒。
- 📦 **多样化发行形态**：
  - 微软应用商店版（MSIX / `.msixupload`）、现代桌面安装向导（`DropBridge-Setup.exe`）、单文件便携版（`DropBridge.exe`）及绿色解压即用版。

---

## 界面展示

<div align="center">

| 极速双向隔空投送 · 100% 本地无线直连 | 电脑 ➔ 手机反向投送 · 拖拽即投 |
| :---: | :---: |
| <img src="assets/screenshots/overview.png" alt="概览页面" width="460"> | <img src="assets/screenshots/send-files.png" alt="发送文件页面" width="460"> |
| **智能接收管理 · 照片与文件独立设置** | **现代苹果风设计 · 托盘小窗与深浅自适应** |
| <img src="assets/screenshots/receive-settings.png" alt="接收设置" width="460"> | <img src="assets/screenshots/tray-flyout.png" alt="托盘快捷小窗" width="460"> |

</div>

---

## 需要什么

| 项目 | 要求与说明 |
| :--- | :--- |
| **操作系统** | Windows 10 / 11 x64（系统自带 .NET Framework 4.8 即可） |
| **专用网卡** | **RTL8821CU**（`0bda:c820`）或 **RTL8811CU**（`0bda:c811`，单接口无蓝牙）；均已真机双向验证。建议直插电脑 USB 口，不经非供电 Hub |
| **原有网络** | 电脑原有的内置 Wi-Fi、以太网完全不受影响，正常上网冲浪 |
| **驱动权限** | 首次绑定专用网卡需要一次 UAC 管理员权限，内置一键安装与原厂驱动一键还原 |
| **蓝牙** | 建议主机具备蓝牙（内置或外接均可）。用于发射低功耗广播唤醒附近 iPhone；若无蓝牙也能接收，但手机搜索耗时稍长 |

---

## 安装与运行

### 方式 A：桌面安装向导（推荐）
1. 运行 `dist\DropBridge-Setup.exe`，启动现代苹果风安装向导。
2. 支持自定义安装路径、创建桌面/开始菜单快捷方式及开机自启。
3. 随时可在 Windows「设置 ➔ 应用 ➔ 已安装的应用」或控制面板中干净卸载。

### 方式 B：微软商店 MSIX 安装包
1. 双击 `dist\DropBridge.msix`，通过 Windows 官方应用包安装程序一键部署。
2. 或由开发者提交 `dist\DropBridge.msixupload` 至微软商店 Partner Center（产品标识：`URLTime.DropBridge`）。

### 方式 C：绿色解压即用 / 单文件版
1. 解压 `DropBridge-portable.zip` 到任意可写目录，或直接运行单文件版 `DropBridge.exe`。
2. 数据与配置默认保存在程序目录下的 `data\` 文件夹中（绿色免安装）。

---

### 首次配置与使用步骤

1. **插入专用 USB 网卡**，打开 DropBridge 主界面。
2. 前往 **「安装与驱动」** 页签：程序会自动检测专用网卡型号与当前网络状态（若存在误选唯一联网网卡会呈现高危红色警示）。
3. 勾选注意事项后点击 **「确认安装 WinUSB 驱动」**，授权一次 UAC 即可自动完成驱动配置。
4. 等待 30–60 秒网卡初始化完成，主界面状态显示 **「就绪」**。
5. **开始投送**：
   - **手机 ➔ 电脑**：iPhone 点开任意照片/文件 ➔ 点击「分享」➔「隔空投送」➔ 选择 **DropBridge**。
   - **电脑 ➔ 手机**：iPhone 开启「所有人（10 分钟）」；在电脑主界面将文件拖入发送区，或右键托盘点击「发送文件到 iPhone…」，选中目标手机即可秒速送达。

> [!TIP]
> 如需将专用网卡恢复为普通 Wi-Fi 上网网卡，可随时在主界面「安装与驱动」或托盘菜单中点击 **「恢复原厂 Wi-Fi 驱动」**，系统将自动卸载 WinUSB 并无损恢复官方驱动。

---

## 工作原理

```text
iPhone ──AWDL 5GHz──▶ RTL8821CU（MI_02=WinUSB）/ RTL8811CU（WinUSB）
  └▶ airbridge_radio.exe    用户态驱动（基于 devourer / libusb），TCP 47900
  └▶ radio_pipe_bridge.exe  命名管道 ↔ TCP 转换桥
  └▶ awdld.exe              AWDL 协议控制面（打补丁支持 IPC 管道与固定 MAC）
  └▶ awdl_netd.exe          lwIP 用户态网络栈、mDNS 组播代理与出站 TCP 8772 代理
  └▶ receiver.py / sender   AirDrop TLS / HTTP / DVZip 极速接收与发送引擎
```

- **架构解耦**：`DropBridge.exe` 担任后台监管进程，负责按序调度各独立子进程、看门狗探针、托盘与桌面交互，进程间通过本地回环与管道隔离，严格遵循 GPL 隔离约束。
- **频段与时隙**：固定 149 信道（5GHz）、Windows 担任同步主控（Sync Master）、`social` 社交信道序列跟随，最大化利用无线传输窗口。
- **发送优化**：64 KB DVZip 块、预压缩媒体（JPG/HEIC/MP4/MOV）跳过 zlib 压缩、128 KB 出站 TCP 发送缓冲、自动 BLE 唤醒边沿。

---

## 仓库结构

```text
src/
├─ supervisor/       托盘监管、中央弹窗、托盘小窗、驱动安装与设置 (C#)
├─ ui_rust/          苹果风原生主界面，6 页签导航 (Rust eframe)
├─ installer/        现代桌面向导式安装程序与卸载器 (C#)
├─ radio_usb/        用户态无线网卡驱动与数据流处理 (C++)
├─ awdl_netd/        基于 lwIP 的用户态 TCP/IP 栈与代理 (C++)
└─ beacon/           低功耗蓝牙广播与唤醒脉冲脚本 (PowerShell)
patches/             对 devourer、WinAWDL、OWL 的补丁
tools/               构建、打包、诊断脚本与自动化工具
packaging/
├─ msix/             MSIX 清单（AppxManifest.xml）与商店配置
├─ store_assets/     商店官方规格图标、海报、超級主圖與宣傳截圖
└─ setup/            WinUSB 驅動包與原廠 Wi-Fi 一鍵還原腳本
assets/              應用圖示與 README 截圖素材
docs/                工作佇列 (WORK_QUEUE.md)、開發紀錄、排障與隱私原則
```

> [!NOTE]
> **安装前须知**：专用 USB 网卡绑定 WinUSB 后将由 DropBridge 独占（不再用于普通 Wi-Fi 上网，电脑原有内置 Wi-Fi 与有线网不受影响）；若 RTL8821CU 自带蓝牙挤掉电脑内置蓝牙（导致 AirPods/蓝牙鼠标断开），可在设备管理器 → 蓝牙中右键禁用 **Realtek Bluetooth Adapter**。如需恢复普通 Wi-Fi，可随时在界面或托盘点击「恢复原厂 Wi-Fi 驱动」，或管理员运行 `pnputil /delete-driver <oemNN.inf> /uninstall /force` 后执行 `pnputil /scan-devices`。

---

## 从源码构建

编译需要 Windows 10/11 x64、Visual Studio 2022（MSVC + CMake）、PowerShell 5.1+、Rust 工具链。

```powershell
# 1. 还原并应用上游补丁
.\tools\Apply-AwdlPatches.ps1

# 2. 编译核心组件
.\tools\Build-Radio.ps1
.\tools\Build-Awdl.ps1
cmake -S src\awdl_netd -B build\awdl_netd -A x64 && cmake --build build\awdl_netd --config Release
.\tools\Build-Supervisor.ps1 -Test
.\tools\Build-UiRust.ps1

# 3. 完整构建分发包与安装包
.\tools\Package-Distributable.ps1     # 生成便携版 dist\DropBridge\
.\tools\Build-Installer.ps1           # 生成桌面安装向导 dist\DropBridge-Setup.exe
.\tools\Build-Msix.ps1                # 生成微軟商店 dist\DropBridge.msix & .msixupload
```

---

## 状态与实测

源码实现、本机编译、本机硬件、真实文件传输四层分开记录。当前进度为 **Q84**。

| 测试场景 | 实测数据 | 记录出处 |
| :--- | :--- | :--- |
| **小文件传输（1.2 MB 图片）** | 1.23 秒（约 0.98 MB/s） | Q45 |
| **大文件传输（29.5 MB 视频）** | 26.84 秒（约 1.10 MB/s） | Q46 / Q54 |
| **离线接收吞吐上限** | compressed 228 MB/s、stored 278 MB/s | Q1 |
| **电脑 ➔ 手机反向投送** | 离线代理回环 94.2 MB/s；真机双向链路调通 | Q73 / Q77 / Q79 |
| **网卡兼容性** | RTL8821CU 与 RTL8811CU 均通过真机双向验证 | Q71 / Q77 |

---

## 常见问题

<details>
<summary><b>手机隔空投送列表中找不到 DropBridge？</b></summary>

1. 确认电脑端主界面状态显示为「就绪」或「运行中」，且蓝牙 Beacon 开关已开启；
2. 点击主界面首页的 **「唤醒附近 iPhone（BLE 脉冲）」**，触发一次 2.5 秒蓝牙重新广播；
3. 如果 iPhone 设置了「仅限联系人」，请在 DropBridge 主界面「联系人验证」页填入您的 Apple ID 邮箱或手机号生成哈希前缀，或将 iPhone 隔空投送临时切换为「所有人（10 分钟）」。
</details>

<details>
<summary><b>电脑向手机发送时找不到目标设备？</b></summary>

1. 确认 iPhone 处于亮屏解锁状态；
2. 确保 iPhone 控制中心中的隔空投送临时设置为 **「所有人（10 分钟）」**；
3. 在电脑端弹出的设备列表中点击刷新重试。
</details>

<details>
<summary><b>如何恢复网卡原有的普通 Wi-Fi 功能？</b></summary>

非常简单。在 DropBridge 主界面的「安装与驱动」页，或系统托盘图标右键菜单中，点击 **「恢复原厂 Wi-Fi 驱动」**，系统会全自动卸载 WinUSB 绑定并重新拉起系统自带的 Realtek Wi-Fi 驱动，无需手动修改注册表。
</details>

<details>
<summary><b>程序运行时是否会占用或影响我的正常上网？</b></summary>

完全不会。DropBridge 独占使用您插入的那张专用 USB 网卡（RTL8821CU/8811CU），您电脑原有的主网卡（如内置 Wi-Fi、以太网有线网卡等）不受任何影响，外网访问完全独立运行。
</details>

---

## 文档索引

- [docs/WORK_QUEUE.md](docs/WORK_QUEUE.md)：**跨会话进度与任务队列（以此为准）**
- [WORK_LOG.md](WORK_LOG.md)：历次任务与演进详细记录
- [docs/PRIVACY.md](docs/PRIVACY.md)：DropBridge 隐私权原则
- [docs/FINAL_PLAN.md](docs/FINAL_PLAN.md)：架构设计与技术决策
- [docs/BINDING_RUNBOOK.md](docs/BINDING_RUNBOOK.md)：网卡驱动绑定与安全回退手册

---

## 许可证

本仓库原创代码和文档采用 [MIT 许可证](LICENSE)。  
第三方组件及上游依赖保持各自许可证（devourer 为 GPL-2.0，OWL 为 GPL-3.0-or-later），架构上通过独立进程通信严格隔离。详见 [NOTICE](NOTICE) 与 [docs/LICENSE_MATRIX.md](docs/LICENSE_MATRIX.md)。

<sub>DropBridge 由 URL Time 维护 · 与 Apple Inc. 官方无关</sub>
