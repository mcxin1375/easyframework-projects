# easyframework-projects
GameFramework for Unity

EasyFramework 是面向 Unity 项目的模块化 C# 框架，通过统一入口和清晰的生命周期组织异步任务、业务流程、资源、UI 与编辑器构建工具。

框架包、安装方式和核心模块介绍见 [EasyFramework for Unity](https://github.com/mcxin1375/easyframework-unity)。本仓库还包含 Unity 示例工程与配套的 [EasyFramework.Tools](EasyFramework.Tools/) 工具项目。

Unity 示例工程的游戏状态、业务 Controller 和扩展方式见 [游戏架构模板](EasyFramework.Unity2022/Assets/Scripts/GAME_ARCHITECTURE.md)；程序集划分、窗口与管理器的依赖约定见 [示例项目开发规范](EasyFramework.Unity2022/Assets/Scripts/GAME_PROJECT_SPEC.md)。

## 仓库结构

| 路径 | 内容 |
| --- | --- |
| [EasyFramework.Unity2022](EasyFramework.Unity2022/) | 使用 EasyFramework 的 Unity 示例工程，包含启动场景、游戏模板和配置表。 |
| `EasyFramework.Unity2022/Packages/easyframework-unity` | 嵌入示例工程的框架包，是指向 [easyframework-unity](https://github.com/mcxin1375/easyframework-unity) 独立仓库的 Git 子模块。 |
| [EasyFramework.Tools](EasyFramework.Tools/) | Excel 配置导出、SSH 上传和 Unity Roslyn 代码生成器的源码及测试。 |

本仓库的子模块引用固定到外层仓库记录的提交。框架包也可以单独通过 UPM 安装，安装说明见框架包仓库；这与示例工程使用本地嵌入包的方式不同。

## 获取仓库与打开示例

首次获取仓库时一并初始化子模块：

```shell
git clone --recurse-submodules https://github.com/mcxin1375/easyframework-projects.git
```

如果已经克隆但未初始化子模块，在仓库根目录执行：

```shell
git submodule update --init --recursive
```

示例工程使用 Unity 2022.3.62f3，版本记录在 [ProjectVersion.txt](EasyFramework.Unity2022/ProjectSettings/ProjectVersion.txt)。使用对应的 Unity Editor 打开 `EasyFramework.Unity2022` 工程，并等待 Package Manager 解析依赖；工程包含 Git 依赖，需要能访问对应仓库。示例的启动场景是 `Assets/Main/Main.unity`，构建场景设置见 [EditorBuildSettings.asset](EasyFramework.Unity2022/ProjectSettings/EditorBuildSettings.asset)。完整步骤和运行前提见 [Unity 示例工程启动指南](EasyFramework.Unity2022/README.md)。

## 文档导航

- **框架调研与演进**：[GitHub 开源 Unity 游戏框架对比](Documentation/UnityFrameworkComparison.md) 和 [EasyFramework 1.0.10 优化方案](Documentation/EasyFrameworkOptimization.md)。
- **示例工程架构与开发**：[游戏架构模板](EasyFramework.Unity2022/Assets/Scripts/GAME_ARCHITECTURE.md)介绍启动和业务流程；[示例项目开发规范](EasyFramework.Unity2022/Assets/Scripts/GAME_PROJECT_SPEC.md)介绍程序集、窗口和 Manager 约定。
- **配置表与工具**：[示例工程配置表](EasyFramework.Unity2022/Config/README.md)介绍导表、资源构建和运行时加载；[配套工具指南](EasyFramework.Tools/README.md)介绍工具源码、发布和安装；本文件的[配套工具](#配套工具)章节提供常用命令。
- **框架包接入与模块**：[框架包 README](https://github.com/mcxin1375/easyframework-unity/blob/main/README.md)、[快速开始](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/GettingStarted.md)、[示例索引](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Examples.md)及 [F 总览](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Runtime/F.md)。

框架包在线文档链接指向其独立仓库的 `main` 分支，本地子模块使用的提交可能不同；核对具体版本时，请以本地子模块中的文档和代码为准。

## 命令行验证

在 Windows PowerShell 7 使用 `./Test-EasyFramework.ps1`。默认按 ProjectVersion.txt 查找 Unity Hub 下的编辑器，可传 `-UnityPath` 指定同版本 Unity.exe。需 .NET 10 或更高版本 SDK、.NET 10 Runtime 和可用图形设备。

脚本先执行配套工具测试，再把当前 Unity 工程的 Assets、Packages、ProjectSettings 和 Config 复制到独立临时目录。若本地已有 PackageCache 会一并复用副本。测试不读取已有工具安装目录和发布输出。Unity 通过命令行依次运行 EasyFramework 和 Game 的 EditMode、PlayMode，最后导入包内 Samples 并检查两个示例程序集。测试未发现、失败、无结论、生成器 CS8785 或示例编译失败时脚本会报错。启动时输出的验证目录包含 XML、TRX、日志和工程副本，供排查与 CI 归档。

## 配套工具

`EasyFramework.Tools` 包含 Excel 配置导出工具 `EasyFramework.Excel`、FTP/SFTP 上传工具 `EasyFramework.SSH` 和 Unity Roslyn 代码生成器 `EasyFramework.UnityRoslyn2022`。使用 .NET 10 SDK 在仓库根目录构建：

```shell
dotnet build EasyFramework.Tools/EasyFramework.Tools.slnx
```

将 Excel 和 SSH 工具发布到 Unity 包的 `Tool~` 目录（Windows x64，依赖 .NET 10 运行时的单文件）：

```shell
dotnet publish EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.csproj -c Release -r win-x64 --self-contained false -p:DebugType=none -p:DebugSymbols=false -o EasyFramework.Unity2022/Packages/easyframework-unity/Tool~/EasyFramework.Excel
dotnet publish EasyFramework.Tools/EasyFramework.SSH/EasyFramework.SSH.csproj -c Release -r win-x64 --self-contained false -p:DebugType=none -p:DebugSymbols=false -o EasyFramework.Unity2022/Packages/easyframework-unity/Tool~/EasyFramework.SSH
```

在 Unity 中选择 `EasyFramework > Editor > Install Tools~`，将包内工具安装到项目根目录的 `EasyFramework.Tools`；已有可执行文件的版本或内容不同时更新，保留已有配置和其他文件。运行工具需要安装 Windows x64 版 .NET 10 Runtime。

发布目录中，`EasyFramework.Excel.exe`、默认配置 `EasyFramework.Excel.Config.json` 和工作簿示例 `#Template.xlsx` 位于同一目录。修改 JSON 配置输入、输出路径和导出格式后执行：

```shell
EasyFramework.Excel.exe
EasyFramework.Excel.exe --config <配置文件路径>
```

未指定 `--config` 时读取可执行文件旁的默认配置。JSON 中的相对路径以该配置文件所在目录为基准，导出只覆盖本次生成的文件，保留输出目录中的其他文件和 `.meta`。具体配置字段及 Unity 导入方式见 [ExcelImporter](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/ExcelImporter.md)。

Unity 示例工程中的配置表及批处理导出方式见 [示例工程配置表](EasyFramework.Unity2022/Config/README.md)；批处理和 Unity 导入器共用示例工程的导表配置，并先在临时目录生成文件。

SSH 工具使用 JSON 配置 FTP/SFTP 连接及上传目录、单文件映射；工具目录中的 `EasyFramework.SSH.Config.example.json` 提供带中文注释的示例，通过文件大小和修改时间跳过未变化的文件。Unity 中可在 `Project Settings > EasyFramework Tools > SSHUploader` 编辑并启动，默认使用独立命令行窗口，也可同步执行并显示 Unity 进度弹窗；CIBuilder 可分别配置两种调用，详见 [SSHUploader](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/SSHUploader.md)。
