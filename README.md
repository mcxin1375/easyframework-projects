# easyframework-unity
GameFramework for unity

EasyFramework 是面向 Unity 项目的模块化 C# 框架，通过统一入口和清晰的生命周期组织异步任务、业务流程、资源、UI 与编辑器构建工具。

框架包、安装方式和核心模块介绍见 [EasyFramework for Unity](https://github.com/mcxin1375/easyframework-unity)。本仓库还包含 Unity 示例工程与配套的 [EasyFramework.Tools](EasyFramework.Tools/) 工具项目。

## 配套工具

`EasyFramework.Tools` 包含 Excel 配置导出工具 `EasyFramework.Excel` 和 Unity Roslyn 代码生成器 `EasyFramework.UnityRoslyn2022`。使用 .NET 10 SDK 在仓库根目录构建：

```shell
dotnet build EasyFramework.Tools/EasyFramework.Tools.slnx
```
