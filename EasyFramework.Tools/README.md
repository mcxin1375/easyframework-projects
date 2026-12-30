# EasyFramework 配套工具

本目录是配套工具的源码目录。Excel 导出器和 SSH 上传器通过框架包提供给 Unity 工程使用；Roslyn 生成器作为编译分析器随框架包分发。框架和示例工程入口见[仓库 README](../README.md)。

| 项目 | 用途 |
| --- | --- |
| `EasyFramework.Excel` | 将 Excel 工作簿导出为 C# 表类型和 JSON 或二进制数据。 |
| `EasyFramework.SSH` | 按配置通过 SFTP 或 FTP 上传目录和文件。 |
| `EasyFramework.UnityRoslyn2022` | 在编译期为框架接口等生成代码，例如窗口 UI 绑定和参数接口成员。 |
| `EasyFramework.Excel.Tests` / `EasyFramework.SSH.Tests` / `EasyFramework.UnityRoslyn2022.Tests` | 验证导表、镜像上传以及生成器源码与包内 DLL 的实际编译行为。 |

## 构建源码

安装 .NET 10 SDK，并确保可以还原项目所需的 NuGet 依赖。在仓库根目录运行：

```shell
dotnet build EasyFramework.Tools/EasyFramework.Tools.slnx
```

该解决方案包含三个工具项目以及 各自对应的测试项目。Excel 和 SSH 面向 `net10.0`，Roslyn 生成器面向 `netstandard2.0`。默认构建产物放在各项目的 `bin/<配置>/<目标框架>/` 目录；构建不会自动把产物更新到框架包或 Unity 工程。

## 发布和安装

源码项目的 `EasyFramework.Tools/` 与示例工程的 `EasyFramework.Unity2022/EasyFramework.Tools/` 是两个不同目录：前者存放源码，后者存放示例工程使用的工具和配置。

1. **更新框架包内的程序**：按[仓库 README 的发布命令](../README.md#配套工具)将 Excel 和 SSH 发布到 `EasyFramework.Unity2022/Packages/easyframework-unity/Tool~/` 下各自的目录。该框架包是独立 Git 子模块，发布会修改其中的产物，需同时检查子模块的变更。
2. **安装到 Unity 工程**：在目标 Unity 工程选择 `EasyFramework > Editor > Install Tools~`。工具从包内 `Tool~` 安装到工程根目录的 `EasyFramework.Tools`；可执行文件的版本或内容不同时会更新，已有配置和其他文件保留。
3. 包内提供的 Excel 和 SSH 程序面向 Windows x64，以依赖框架的单文件形式发布。运行这些程序需要 Windows x64 的 .NET 10 Runtime；安装相应 SDK 也包含运行时。可用 `dotnet --list-runtimes` 检查 `Microsoft.NETCore.App 10.x`。

构建工具源码需要 SDK；使用已发布的程序不需要 SDK。上述安装菜单处理的是 `Tool~` 下的 Excel 和 SSH 工具，Roslyn 生成器的 DLL 不通过此菜单更新。

## Excel 配置表导出

任一参与导出的工作簿读取失败时，导出在生成代码与数据前终止并返回非零退出码。暂不发布的工作簿可用 `#` 开头的文件名或目录名排除。导出测试同时用 C# 9 编译生成代码。

导出器的默认配置为可执行文件同目录的 `EasyFramework.Excel.Config.json`，也可通过 `--config <配置文件路径>` 指定。配置中的输入和输出目录相对于该配置文件所在目录；输入目录、代码输出目录和数据输出目录不能相同或互相包含。工具的默认配置与示例工程的配置不同。

示例工程的配置位于 `EasyFramework.Unity2022/EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.Config.json`，由命令行批处理和 Unity 的 ExcelImporter 共用：

1. 安装工具后，运行示例工程的 `Config/ExportExcel.bat`，或通过 `EasyFramework/Tools/ExcelImporter - Execute` 执行导出。
2. 示例配置读取 `Config/Excels`，生成代码到 `Assets/Scripts/Game.Data/Excel`，生成 JSON 数据到 `Assets/Res_DLC/Data/Excel/ConfigData.json`。修改表结构或字段时应修改 Excel，再重新导出。
3. 编辑器资源加载模式可直接读取项目资源；Player 使用资源包时，更新配置表后还需构建并发布对应的 AssetBundle 和 DLC。ExcelImporter 是独立工具，AssetBuilder 不会自动执行导表。

批处理和 Unity 导入器先导出到临时目录，再复制生成文件；旧的不同名生成文件不会自动删除。配置字段、运行时加载及旧文件迁移见[示例工程配置表说明](../EasyFramework.Unity2022/Config/README.md)和框架包的 [ExcelImporter](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/ExcelImporter.md)。

## SSH 上传

`MirrorLocal` 会删除目标目录的多余内容。FTP 和 SFTP 的相对路径按登录工作目录解析后统一比较，镜像目录映射请勿包含 `..`，并使用专用目录。

在 Unity 的 `Project Settings > EasyFramework Tools > SSHUploader` 选择并编辑配置，设置协议、连接信息以及目录或文件映射。默认执行会打开独立命令行窗口，Unity 不等待上传完成；`SSHUploader - Execute Sync` 同步等待并显示进度。命令行可执行文件默认读取同目录的 `EasyFramework.SSH.Config.json`，也支持通过 `--config <配置文件路径>` 选择配置。

工具按文件大小和修改时间跳过未变化的文件。完整配置、执行方式和差异判断的限制见框架包的 [SSHUploader](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Editor/SSHUploader.md)。

## Roslyn 生成器

`EasyFramework.UnityRoslyn2022` 的源码在本目录下，框架包中的分析器位于 `Plugins/netstandard2.0/EasyFramework.UnityRoslyn2022.dll`，其 `.meta` 包含 `RoslynAnalyzer` 标签。解决方案构建生成源码项目的 DLL，但不会自动更新包内的 DLL；修改生成器后需要重新构建并同步包内对应产物，保留已有 `.meta`，再核对 Unity 实际使用的生成器。

窗口的 `IWindowUI` 和 `ITParams` 用法及生成代码的约定见框架包的 [WindowManager](https://github.com/mcxin1375/easyframework-unity/blob/main/Documentation/Runtime/WindowManager.md)。

框架包在线文档链接指向独立仓库的 `main` 分支；如果与示例工程的子模块提交不同，以当前子模块中的文档与实现为准。
