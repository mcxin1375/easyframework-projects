# EasyFramework Unity 示例工程

本工程展示 EasyFramework 的启动、业务流程、窗口和配置表接入。本文介绍仓库中的示例工程；在其他 Unity 工程中单独安装框架包，请参阅 [EasyFramework for Unity](https://github.com/mcxin1375/easyframework-unity)。

## 准备环境

- 安装 Git，并确保可以访问本仓库、框架子模块和 Unity Package Manager 使用的 Git 仓库。
- 安装 Unity **2022.3.62f3**；工程实际要求的 Editor 版本记录在 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)。
- 示例的 [manifest.json](Packages/manifest.json) 包含 HybridCLR、Unity MCP 等 Git 依赖；首次导入时还需要访问 Unity 包注册服务并等待依赖解析。
- 仓库中已包含示例配置数据。需要重新导出 Excel 配置表或使用 SSH 上传工具时，再按[仓库配套工具说明](../README.md#配套工具)准备 Windows x64 和 .NET 10 Runtime；仅查看示例源码不需要执行导表。

## 获取仓库

首次克隆时，在希望存放仓库的目录执行：

```shell
git clone --recurse-submodules https://github.com/mcxin1375/easyframework-projects.git
```

如果已经克隆但未初始化子模块，在 `easyframework-projects` 根目录执行：

```shell
git submodule update --init --recursive
git submodule status
```

`EasyFramework.Unity2022/Packages/easyframework-unity` 是嵌入示例工程的 Git 子模块，外层仓库记录其应使用的提交。`git submodule status` 的提交前出现 `-` 表示尚未初始化，出现 `+` 表示当前检出提交与外层记录不同；已有本地修改时先确认后再切换提交。

示例使用这个本地嵌入包；在其他工程通过 UPM Git URL 安装框架包是另一种接入方式，使用的分支和版本可能不同。下载仓库 ZIP 不会自动包含子模块内容。

## 打开并运行示例

1. 在 Unity Hub 中添加并打开仓库内的 `EasyFramework.Unity2022` 目录，等待 Package Manager 完成解析和脚本编译。不要把仓库根目录或 `Packages/easyframework-unity` 当作 Unity 工程目录。
2. 打开 `Assets/Main/Main.unity`。该场景也是 [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset) 中启用的启动场景。
3. 进入 Play 模式。`Startup` 先用 Unity Resources 打开首屏，等待框架初始化后调用 HybridCLR 入口 `HotUpdate.Enter`。入口成功后关闭首屏，业务初始化加载 `ConfigData` 并进入登录流程。若 HybridCLR 返回失败，首屏保留并显示错误。
4. 登录窗口的 **Login** 按钮进入主界面，主界面的 **EnterPlaying** 按钮进入游戏流程，并以 Additive 模式加载 `ScenePlaying`。

这些步骤描述当前源码中的预期流程：示例没有接入实际登录服务，游戏流程当前也没有自动结束或退出时卸载 `ScenePlaying` 的实现。流程与扩展方式见[游戏架构模板](Assets/Scripts/GAME_ARCHITECTURE.md)和[示例项目开发规范](Assets/Scripts/GAME_PROJECT_SPEC.md)。

## 资源和热更新前提

当前工程的 `resLoaderEditorMode` 已开启；Editor 资源加载器可以直接读取项目资源。示例配置表数据位于 `Assets/Res_DLC/Data/Excel/ConfigData.json`，窗口和 `ScenePlaying` 也位于 `Assets/Res_DLC`。如果修改了 Excel 源表，按[配置表导出与运行时加载](Config/README.md)重新导出；生成数据和代码需要匹配。

本工程的启动代码直接使用 HybridCLR。Editor 实现读取 HybridCLRBuilder 的入口配置，并查找 Unity 已加载的程序集；这与 Player 从 DLC 获取热更新配置和程序集的过程不同。需要构建 Player 时，先按实际目标平台配置 HybridCLR，并构建对应资源和 DLC；具体流程见框架包的 [HybridCLRManager](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Runtime/HybridCLRManager.md)、[AssetBuilder](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/AssetBuilder.md) 和 [PlayerBuilder](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/PlayerBuilder.md)。在线文档指向框架仓库 `main`，与本地子模块提交可能不同，具体版本以本地包为准。

## 常见问题与验证

- **框架包缺失**：在仓库根目录检查 `git submodule status`，确认 `Packages/easyframework-unity` 已初始化到外层仓库记录的提交。
- **包解析或编译失败**：先检查 Git 命令和网络访问，以及 Package Manager 中 HybridCLR 等依赖的解析结果；使用 [manifest.json](Packages/manifest.json) 和 [packages-lock.json](Packages/packages-lock.json) 核对配置。
- **启动后未进入登录界面**：检查 Console 中的初始化错误、HybridCLRBuilder 入口配置、`ConfigData.json` 和 Editor 资源加载设置；排查配置表加载的步骤见[配置表文档](Config/README.md)。
- **Player 缺少资源或热更新文件**：核对目标平台的资源构建、DLC 和 HybridCLR 设置；Editor 能读取项目资源不代表 Player 已准备好。

工程测试仅通过命令行模式运行。EditMode 和 PlayMode 的测试命令、筛选条件与结果路径说明见[开发规范中的命令行验证](Assets/Scripts/GAME_PROJECT_SPEC.md#命令行验证)。

本文于 2026-12-09 根据仓库源码和配置进行静态核对；未重新克隆仓库、手动运行完整示例或构建 Player。当前工程的命令行测试结果见[开发规范中的命令行验证](Assets/Scripts/GAME_PROJECT_SPEC.md#命令行验证)；实际运行及目标平台行为需要在相应环境中验证。

示例工程跟踪的 Excel 和 SSH 可执行文件与当前框架包 Tool~ 目录同步。升级时保留工程原有的配置和工作簿模板。框架包、生成器与配套工具的命令行验证见[仓库说明](../README.md#命令行验证)。
