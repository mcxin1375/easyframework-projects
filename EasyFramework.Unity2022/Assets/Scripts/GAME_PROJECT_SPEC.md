# 示例项目开发规范

本文适用于 `EasyFramework.Unity2022/Assets/Scripts` 中的示例游戏代码。游戏代码按数据、界面和逻辑分为三个程序集，程序集和命名空间使用相同名称，文件夹不再增加命名空间层级。

## 程序集与目录

```text
Assets/Scripts/
├── Game.Data/                 # 表数据及生成代码
│   └── Excel/                 # Excel 生成的表类型、枚举和 TableLoader
├── Game.Window/               # 窗口、UI 组件和窗口 Handler 契约
│   ├── LoadingWindow/
│   ├── LoginWindow/
│   └── MainWindow/
└── Game.Runtime/              # 流程、Scene、Manager 和游戏行为
    ├── Scene/
    ├── Flow/
    └── Manager/
        └── LoadingManager/    # LoadingManager 和 ILoadingHandler
```

依赖由上层指向下层：`Game.Runtime → Game.Window → Game.Data`。`Game.Runtime` 也可以直接引用 `Game.Data`。数据层不引用界面层或逻辑层，界面层不引用逻辑层。各程序集可以引用自身需要的 EasyFramework 和 Unity 能力。

`ILoadingHandler.cs` 位于 `Game.Runtime/Manager/LoadingManager/`，与 `LoadingManager` 同属 `Game.Runtime` 程序集和命名空间。该接口是加载管理器的任务契约，业务任务实现接口，由 `LoadingManager` 读取其加载状态和进度；它不是数据类。

示例工程将三个程序集都配置为 HybridCLR 热更新程序集，默认加载顺序为 `Game.Data`、`Game.Window`、`Game.Runtime`。自定义加载列表时应保持依赖顺序，并在进入业务前加载所需程序集。程序集或窗口资源发生变化后，需要重新构建并配套发布热更新 DLL 和相应资源。

配置表的生成代码位于 `Game.Data/Excel`，导出的数据文件位于 `Assets/Res_DLC/Data/Excel`。运行时由 `Game.Runtime` 的 `G.InitializeAsync` 加载数据并保存 `G.TableLoader`，业务在初始化完成后读取。导出、资源构建与访问方式见 [配置表导出与运行时加载](../../Config/README.md)。

## 界面与逻辑

窗口及其展示组件、交互契约放在 `Game.Window`。窗口不访问 `G`、`GameFlow`、Scene 或其他逻辑层类型，也不自行决定业务流程跳转。

窗口需要业务状态或操作时，在界面层定义该窗口所需的 `IXxxWindowHandler`，通过 `ITParams<IXxxWindowHandler>` 接收。逻辑层的 Scene 或 Manager 实现接口，并在打开窗口时传入自身；窗口只调用 Handler，不关心具体实现。例如：

```csharp
// Game.Window
public interface ILoginWindowHandler
{
    void OnLogin();
}

// LoginWindow 的按钮回调中：T1.OnLogin();

// Game.Runtime：LoginScene 实现 ILoginWindowHandler。
await F.WindowManager.OpenAsync<LoginWindow, ILoginWindowHandler>(this);
```

当前 `LoginScene` 处理登录按钮并切换到主界面流程，`MainScene` 处理开始按钮并切换到游戏流程；`LoadingManager` 通过 `ILoadingWindowHandler` 向加载窗口提供状态和进度。窗口预制体仍按工程的资源加载规则放在 `Assets/Res_DLC/Windows/`。

## Manager 的职责与依赖

1. 一个 Manager 负责一项明确的通用功能，拥有该功能的状态和操作，只暴露实际需要的接口。
2. Manager 之间不直接引用、调用、持有或创建彼此，也不依赖彼此的初始化、执行或销毁顺序；不要通过全局事件让一个 Manager 隐式驱动另一个 Manager。
3. Manager 可以使用自身功能所需的 EasyFramework、Unity、数据和窗口类型。例如 `LoadingManager` 通过窗口服务打开 `LoadingWindow`，并实现该窗口所需的 Handler。
4. Manager 不依赖 `G`、Flow 或 Scene，也不决定业务流程跳转。需要业务提供状态或操作时，可以定义属于该功能的接口，由业务侧实现并传入。
5. 不同功能需要交换数据或安排调用顺序时，由 Flow、Scene 等业务代码组合。不要为假设的变化预先增加接口或抽象。

按功能在 `Game.Runtime/Manager/<功能名>/` 中放置 Manager 及其专有类型。需要单例与框架逐帧回调的 Manager 可以继承 `BaseManager<T>`：实例创建时注册到 `F.Behaviour`，可按需重写 `OnUpdate` 和 `OnLateUpdate`。不需要逐帧回调的功能不必为了统一形式引入该基类。现有 `G` 暴露 `LoadingManager.Instance`，业务也可以直接访问该实例；不要在一个 Manager 中通过 `G` 或其他全局入口调用另一个 Manager。

使用依赖框架的功能前，先完成框架初始化；示例由 `Main.Startup` 等待 `F.InitializeAsync()`，再进入热更新业务。新增功能时，优先使用假数据验证自身行为，以及业务传入数据和组合调用的结果。

## 加载功能的现有约定

`LoadingManager` 接收实现 `Game.Runtime.ILoadingHandler` 的任务：`IsLoading` 表示是否仍在加载，`Progress` 是 0 到 1 的进度，`Weight` 是大于 0 的整数。`Add` 和 `EnterAsync` 都会登记任务并请求打开窗口，`EnterAsync` 还会等待打开操作完成，但不返回窗口或打开结果；同一任务不会重复计入统计。

总进度为 `Σ(任务进度 × 任务权重) / Σ任务权重`。已结束的任务按进度 1 计算，无任务时总进度为 1。`Remove` 只移除统计，不取消任务；所有登记任务结束后，管理器会清空任务集合，加载窗口显示至 100% 后关闭。调用方负责维护任务状态，且登记期间权重必须始终为正。具体游戏流程见 [游戏架构模板](GAME_ARCHITECTURE.md)。

## 命令行验证

示例项目的 `Game.Tests.GameArchitectureTests` 使用假 Handler 检查按钮转发，并检查程序集归属、预制体脚本和默认热更新加载顺序。`Game.Tests.WindowHandlerTests` 在 PlayMode 中使用窗口预制体和假 Handler 验证交互与加载状态，并检查实际 Scene 驱动的登录、主界面和游戏流程。PlayMode 测试使用工程当前的 Editor 资源加载模式和 `ScenePlaying`。

2026-12-09 使用 Unity 2022.3.62f3 在当时的代码版本通过命令行运行以下测试：EditMode 的 `GameArchitectureTests` 共 4 项，全部通过，包含 `ILoadingHandler` 的程序集与命名空间归属检查；PlayMode 的 `WindowHandlerTests` 共 3 项，全部通过。结果和日志保存在本机工程 `Logs/COO29-editmode.xml`、`Logs/COO29-editmode.log`、`Logs/COO29-playmode.xml` 和 `Logs/COO29-playmode.log`，不会随仓库提交。上述历史结果不代表当前代码、Player 构建或目标设备已验证。

2026-12-11 的 Scene 迁移使用相同版本及当前工程的命令行模式验证：PlayMode 的 Scene 管理器和窗口流程共 31/31 通过，EditMode 的调试面板和示例架构共 5/5 通过。结果位于本机 `Logs/YF48-final-playmode.xml` 和 `Logs/YF48-final-editmode.xml`。迁移期间较早版本的全量 PlayMode 为 122/123，通过图形设备运行后剩余初始化日志预期失败；全量 EditMode 为 326 通过、16 失败、27 未判定，失败集中在构建发布测试，未判定项避免覆盖工程已有工具。完整日志分别为 `Logs/YF48-playmode-graphics.log` 和 `Logs/YF48-editmode.log`。这些结果不代表 Player 构建或目标设备已验证。

使用与工程版本匹配的 Unity Editor，通过命令行分别运行：

```text
Unity.exe -batchmode -nographics -projectPath "<工程绝对路径>" -runTests -testPlatform EditMode -testFilter Game.Tests.GameArchitectureTests -testResults "<EditMode结果路径>" -logFile "<EditMode日志路径>"
Unity.exe -batchmode -nographics -projectPath "<工程绝对路径>" -runTests -testPlatform PlayMode -testFilter Game.Tests.WindowHandlerTests -testResults "<PlayMode结果路径>" -logFile "<PlayMode日志路径>"
```
