# easyframework-unity
GameFramework for unity

EasyFramework 是面向 Unity 项目的模块化 C# 框架，通过统一入口和清晰的生命周期组织异步任务、业务流程、资源、UI 与编辑器构建工具。

框架包、安装方式和核心模块介绍见 [EasyFramework for Unity](https://github.com/mcxin1375/easyframework-unity)。本仓库还包含 Unity 示例工程与配套的 [EasyFramework.Tools](EasyFramework.Tools/) 工具项目。

Unity 示例工程的游戏状态、业务 Controller 和扩展方式见 [游戏架构模板](EasyFramework.Unity2022/Assets/Scripts/GAME_ARCHITECTURE.md)；程序集划分、窗口与管理器的依赖约定见 [示例项目开发规范](EasyFramework.Unity2022/Assets/Scripts/GAME_PROJECT_SPEC.md)。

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

未指定 `--config` 时读取可执行文件旁的默认配置。JSON 中的相对路径以该配置文件所在目录为基准，导出只覆盖本次生成的文件，保留输出目录中的其他文件和 `.meta`。具体配置字段及 Unity 导入方式见 [ExcelImporter](EasyFramework.Unity2022/Packages/easyframework-unity/Documentation/Editor/ExcelImporter.md)。

Unity 示例工程中的配置表及批处理导出方式见 [示例工程配置表](EasyFramework.Unity2022/Config/README.md)；批处理和 Unity 导入器共用示例工程的导表配置，并先在临时目录生成文件。

SSH 工具使用 JSON 配置 FTP/SFTP 连接及上传目录、单文件映射；工具目录中的 `EasyFramework.SSH.Config.example.json` 提供带中文注释的示例，通过文件大小和修改时间跳过未变化的文件。Unity 中可在 `Project Settings > EasyFramework Tools > SSHUploader` 编辑并启动，默认使用独立命令行窗口，也可同步执行并显示 Unity 进度弹窗；CIBuilder 可分别配置两种调用，详见 [SSHUploader](EasyFramework.Unity2022/Packages/easyframework-unity/Documentation/Editor/SSHUploader.md)。
