# 配置表导出与运行时加载

Excel 源文件位于 `Config/Excels`。示例工程使用的导表配置为 `EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.Config.json`，Unity 的 `Project Settings > EasyFramework Tools > ExcelImporter` 和命令行导表读取同一份文件。

本文件中的路径以 `EasyFramework.Unity2022` 工程根目录为基准。这里的 `EasyFramework.Tools/` 是工程内的工具安装和配置目录，与仓库根目录下的[工具源码目录](../../EasyFramework.Tools/README.md)不同。示例配置随工程保存；如果配置文件缺失，安装工具时补充的是工具默认配置，需要按示例的输入和输出目录重新设置。

运行 `Config/ExportExcel.bat`，或在 Unity 中执行 `EasyFramework/Tools/ExcelImporter - Execute`。批处理从自身所在目录定位项目内的 `EasyFramework.Tools/EasyFramework.Excel`，不依赖启动时的工作目录。需要 Windows x64 和 .NET 10 Runtime。生成的代码写入 `Assets/Scripts/Game.Data/Excel`，命名空间为 `Game.Data`；当前配置为 JSON，更新后的工具将数据写入 `Assets/Res_DLC/Data/Excel/ConfigData.json`。二进制格式使用 Unity 可识别的 `.bytes` 后缀。

批处理和 Unity 导入器都会先导出到临时目录，再复制生成文件，保留输出目录内的 `.meta` 和其他文件。旧的不同名输出文件不会自动删除。旧版 JSON 输出的 `ConfigData.bytes` 与新输出的 `ConfigData.json` 不应同时作为同名资源使用；确认没有依赖旧文件及其 GUID 后再移除旧文件与 `.meta`，需要保留 GUID 时在 Unity 中迁移资源。JSON 中的三个目录可使用相对路径或绝对路径；相对路径以配置文件所在目录为基准。

导出后，`Game.Data/Excel` 中的 `Table.Class.g.cs`、`Table.Enum.g.cs` 和 `Table.Loader.g.cs` 分别提供表数据类型、枚举和读取入口。旧版生成的 `TableLoader.g.cs` 不会自动删除，升级时应先迁移或移除该文件及其 `.meta`，避免重复定义。它们是生成文件，修改表结构或字段时应修改 Excel 后重新导出。生成代码依赖 Newtonsoft.Json，示例工程当前通过 EasyFramework 包声明的 `com.unity.nuget.newtonsoft-json` 依赖取得该库。

## 资源构建

`Project Settings > EasyFramework Tools > AssetBundleBuilder` 当前扫描 `Assets/Res_DLC`，包含 `Assets/Res_DLC/Data/Excel/ConfigData.json`。该文件按文件名生成资源包：使用当前 `.ab` 后缀时，包索引为 `configdata.ab`，资源地址为 `ConfigData`。运行时代码传入 `ConfigData` 即可，名称需要与导出的文件名对应。

更新 Excel 后应先执行导表，再执行资源构建。`ExcelImporter` 是独立工具，不会随 `AssetBuilder` 自动执行；使用 CIBuilder 时，需按实际需要启用 ExcelImporter，再执行资源构建。Editor 的资源加载模式可直接读取项目资源；Player 使用资源包时，需要先构建并发布包含配置数据的 AssetBundle 和 DLC，确保运行时使用的资源版本与生成代码匹配。

## 运行时加载

`Main.Startup` 等待 `F.InitializeAsync()` 后进入热更新入口；`Game.Runtime.G.InitializeAsync()` 在进入登录流程前加载并保存表对象：

```csharp
var ta = await F.ResLoader.LoadAssetAsync<TextAsset>("ConfigData");
TableLoader = TableLoader.LoadFromText(ta.text);

await GameFlow.EnterAsync<GameLoginFlow>();
```

初始化完成后，业务代码可通过 `G.TableLoader` 获取表；例如读取当前示例中的关卡和模板数据：

```csharp
var level = G.TableLoader.Level.Get(10001);
var templates = G.TableLoader.Template.Items;
```

`Get` 按 ID 查找，找不到时返回 `null`；`Items` 是表中的全部条目。当前导出配置为 JSON，`LoadFromText` 读取的是 JSON 文本。若将 `OutputDataType` 改为 `binary`，现有的 `ta.text` / `LoadFromText` 加载方式需要相应调整；生成的 `LoadFromFile` 接收的是原始数据文件路径，不是 AssetBundle 文件路径。

当前初始化模板假定 `ConfigData` 存在且内容有效：资源不存在或 JSON 解析失败时，初始化无法继续到登录流程。排查时先核对导出文件名、资源包扫描范围及正在使用的资源版本。完整流程见 [游戏架构模板](../Assets/Scripts/GAME_ARCHITECTURE.md)。

新版导出器在 `Table.Loader.g.cs` 中启用可空引用注解，按键查询时先检查 Get 的返回值。导出遇到损坏的工作簿会停止并报告失败，修复输入后再重新执行。
