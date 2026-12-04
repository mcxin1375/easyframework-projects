# easyframework-unity
GameFramework for unity

EasyFramework 是面向 Unity 项目的模块化 C# 框架，通过统一入口和清晰的生命周期组织异步任务、业务流程、资源、UI 与编辑器构建工具。

框架包、安装方式和核心模块介绍见 [EasyFramework for Unity](https://github.com/mcxin1375/easyframework-unity)。本仓库还包含 Unity 示例工程与配套的 [EasyFramework.Tools](EasyFramework.Tools/) 工具项目。

## 配套工具

`EasyFramework.Tools` 包含 Excel 配置导出工具 `EasyFramework.Excel` 和 Unity Roslyn 代码生成器 `EasyFramework.UnityRoslyn2022`。使用 .NET 10 SDK 在仓库根目录构建：

```shell
dotnet build EasyFramework.Tools/EasyFramework.Tools.slnx
```

将当前 Excel 工具发布到 Unity 包的 `Tool~` 目录（Windows x64，依赖 .NET 10 运行时的单文件）：

```shell
dotnet publish EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.csproj -c Release -r win-x64 --self-contained false -p:DebugType=none -p:DebugSymbols=false -o EasyFramework.Unity2022/Packages/easyframework-unity/Tool~/EasyFramework.Excel
```

在 Unity 中选择 `EasyFramework > Editor > Install Tools~`，将尚不存在的包内工具目录复制到项目根目录的 `EasyFramework.Tools`；已有工具目录会跳过。运行 Excel 工具的机器需要安装 Windows x64 版 .NET 10 Runtime。

发布目录中，`EasyFramework.Excel.exe`、默认配置 `EasyFramework.Excel.Config.json` 和工作簿示例 `#Template.xlsx` 位于同一目录。修改 JSON 配置输入、输出路径和导出格式后执行：

```shell
EasyFramework.Excel.exe
EasyFramework.Excel.exe --config <配置文件路径>
```

未指定 `--config` 时读取可执行文件旁的默认配置。JSON 中的相对路径以该配置文件所在目录为基准，导出会清空配置的代码和数据输出目录。具体配置字段及 Unity 导入方式见 [ExcelImporter](EasyFramework.Unity2022/Packages/easyframework-unity/Documentation/Editor/ExcelImporter.md)。
