# NV显卡控制面板安装器

[English](README.en.md) | 简体中文

**NVIDIAControlPanel-APPX-Installer** — A Windows utility that checks system status and helps install the legacy NVIDIA Control Panel via APPX. Intended for LTSC and trimmed-down systems without the Microsoft Store.

---

通过检测系统状态，协助安装旧版 NVIDIA 控制面板的 Windows 小工具。

## 用途

适用于无微软商店的 LTSC 与精简版系统，以及需要旧版控制面板的旧机型与特殊用途。

NVIDIA 已停止提供旧版控制面板，改推新版 NVIDIA App。旧版仍可通过安装 APPX 的方式装入，只是手工步骤繁琐，本工具将其简化。

## 前置条件

`Add-AppxPackage` 成功执行需两项服务处于运行状态：

- Windows Defender Firewall 防火墙服务
- NVIDIA Display Container LS 驱动服务

两者缺一不可。部分精简系统会禁用这些服务，本工具可检测并协助启用。

## 功能

- 安装环境检测：显卡型号与驱动版本、NV 服务状态、防火墙服务状态、控制面板安装状态
- 安装 NVIDIA 控制面板：内置 APPX，无需另行下载，支持覆盖安装
- 启用 / 禁用防火墙服务
- 启用 / 禁用 NV 服务
- 中英文界面即时切换

## 使用方法

1. 以管理员身份运行 `NVIDIAControlPanelInstaller.exe`
2. 点击蓝色的「安装环境检测」
3. 按状态提示操作，三项条件满足后绿色安装按钮变为可点
4. 点击安装，等待 PowerShell 窗口执行完毕

防火墙服务若处于关闭状态，启用后需重启电脑方可生效。

## 系统要求

- Windows 10 / 11
- .NET Framework 4.8.1
- 管理员权限

## 内置 APPX 版本

`NVIDIACorp.NVIDIAControlPanel_8.1.969.0_x64`

## 构建

```
cd src
dotnet build NvidiaPanelTool.csproj -c Release
```

产物位于 `src/bin/Release/net48/NVIDIAControlPanelInstaller.exe`。

## 目录结构

```
src/
  NvidiaPanelTool.csproj     项目文件
  app.manifest               清单，声明管理员权限与 DPI 感知
  app.ico                    程序图标
  Program.cs                 入口
  MainForm.cs                主窗体
  Lang.cs                    中英文文本资源
  EnvironmentChecker.cs      环境检测
  ServiceManager.cs          服务查询与启停
  PackageInstaller.cs        APPX 部署
  Logger.cs                  日志
  Resources/                 嵌入的 APPX
```

## 作者

SUNNY15007

## 许可证

GPL-3.0，详见 [LICENSE](LICENSE)。
