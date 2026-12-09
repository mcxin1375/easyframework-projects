# 示例项目开发规范

本文适用于 `EasyFramework.Unity2022/Assets/Scripts` 中的示例游戏代码。游戏代码按数据、界面和逻辑分为三个程序集；新增代码约定使用与程序集相同的命名空间，文件夹不再增加命名空间层级。当前已有的命名空间与程序集归属例外见下文。

## 程序集与目录

```text
Assets/Scripts/
├── Game.Data/                 # 表数据及生成代码
│   └── Excel/                 # Excel 生成的表类型、枚举和 TableLoader
├── Game.Window/               # 窗口、UI 组件和窗口 Handler 契约
│   ├── LoadingWindow/
│   ├── LoginWindow/
│   └── MainWindow/
└── Game.Runtime/              # 流程、Controller、Manager 和游戏行为
    ├── Controller/
    ├── Flow/
    └── Manager/
        └── LoadingManager/    # LoadingManager 和 ILoadingHandler
```

依赖由上层指向下层：`Game.Runtime → Game.Window → Game.Data`。`Game.Runtime` 也可以直接引用 `Game.Data`。数据层不引用界面层或逻辑层，界面层不引用逻辑层。各程序集可以引用自身需要的 EasyFramework 和 Unity 能力。

当前 `ILoadingHandler.cs` 位于 `Game.Runtime/Manager/LoadingManager/`，因此属于 `Game.Runtime` 程序集；它声明的命名空间是 `Game.Data`。引用该类型时应根据程序集归属添加引用，不要仅凭命名空间推断。该现状与上面的新增代码命名约定不同。

示例工程将三个程序集都配置为 HybridCLR 热更新程序集，默认加载顺序为 `Game.Data`、`Game.Window`、`Game.Runtime`。自定义加载列表时应保持依赖顺序，并在进入业务前加载所需程序集。程序集或窗口资源发生变化后，需要重新构建并配套发布热更新 DLL 和相应资源。

配置表的生成代码位于 `Game.Data/Excel`，导出的数据文件位于 `Assets/Res_DLC/Data/Excel`。运行时由 `Game.Runtime` 的 `G.InitializeAsync` 加载数据并保存 `G.TableLoader`，业务在初始化完成后读取。导出、资源构建与访问方式见 [配置表导出与运行时加载](../../Config/README.md)。

## 界面与逻辑

窗口及其展示组件、交互契约放在 `Game.Window`。窗口不访问 `G`、`GameFlow`、Controller 或其他逻辑层类型，也不自行决定业务流程跳转。

窗口需要业务状态或操作时，在界面层定义该窗口所需的 `IXxxWindowHandler`，通过 `ITParams<IXxxWindowHandler>` 接收。逻辑层的 Controller 或 Manager 实现接口，并在打开窗口时传入自身；窗口只调用 Handler，不关心具体实现。例如：

```csharp
// Game.Window
public interface ILoginWindowHandler
{
    void OnLogin();
}

// LoginWindow 的按钮回调中：T1.OnLogin();

// Game.Runtime：LoginController 实现 ILoginWindowHandler。
await F.WindowManager.OpenAsync<LoginWindow, ILoginWindowHandler>(this);
```

当前 `LoginController` 处理登录按钮并切换到主界面流程，`MainController` 处理开始按钮并切换到游戏流程；`LoadingManager` 通过 `ILoadingWindowHandler` 向加载窗口提供状态和进度。窗口预制体仍按工程的资源加载规则放在 `Assets/Res_DLC/Windows/`。

## Manager 的职责与依赖

1. 一个 Manager 负责一项明确的通用功能，拥有该功能的状态和操作，只暴露实际需要的接口。
2. Manager 之间不直接引用、调用、持有或创建彼此，也不依赖彼此的初始化、执行或销毁顺序；不要通过全局事件让一个 Manager 隐式驱动另一个 Manager。
3. Manager 可以使用自身功能所需的 EasyFramework、Unity、数据和窗口类型。例如 `LoadingManager` 通过窗口服务打开 `LoadingWindow`，并实现该窗口所需的 Handler。
4. Manager 不依赖 `G`、Flow 或 Controller，也不决定业务流程跳转。需要业务提供状态或操作时，可以定义属于该功能的接口，由业务侧实现并传入。
5. 不同功能需要交换数据或安排调用顺序时，由 Flow、Controller 等业务代码组合。不要为假设的变化预先增加接口或抽象。

按功能在 `Game.Runtime/Manager/<功能名>/` 中放置 Manager 及其专有类型。需要单例与框架逐帧回调的 Manager 可以继承 `BaseManager<T>`：实例创建时注册到 `F.Behaviour`，可按需重写 `OnUpdate` 和 `OnLateUpdate`。不需要逐帧回调的功能不必为了统一形式引入该基类。现有 `G` 暴露 `LoadingManager.Instance`，业务也可以直接访问该实例；不要在一个 Manager 中通过 `G` 或其他全局入口调用另一个 Manager。

使用依赖框架的功能前，先完成框架初始化；示例由 `Main.Startup` 等待 `F.InitializeAsync()`，再进入热更新业务。新增功能时，优先使用假数据验证自身行为，以及业务传入数据和组合调用的结果。

## 加载功能的现有约定

`LoadingManager` 接收实现 `Game.Data.ILoadingHandler` 的任务：`IsLoading` 表示是否仍在加载，`Progress` 是 0 到 1 的进度，`Weight` 是大于 0 的整数。`Add` 和 `EnterAsync` 都会登记任务并请求打开窗口，`EnterAsync` 还会等待打开操作完成，但不返回窗口或打开结果；同一任务不会重复计入统计。

总进度为 `Σ(任务进度 × 任务权重) / Σ任务权重`。已结束的任务按进度 1 计算，无任务时总进度为 1。`Remove` 只移除统计，不取消任务；所有登记任务结束后，管理器会清空任务集合，加载窗口显示至 100% 后关闭。调用方负责维护任务状态，且登记期间权重必须始终为正。具体游戏流程见 [游戏架构模板](GAME_ARCHITECTURE.md)。

## 命令行验证

示例项目的 `Game.Tests.GameArchitectureTests` 使用假 Handler 检查按钮转发，并检查程序集归属、预制体脚本和默认热更新加载顺序。`Game.Tests.WindowHandlerTests` 在 PlayMode 中使用窗口预制体和假 Handler 验证交互与加载状态，并检查实际 Controller 驱动的登录、主界面和游戏流程。PlayMode 测试使用工程当前的 Editor 资源加载模式和 `ScenePlaying`。

2026-12-09 使用 Unity 2022.3.62f3 在当前工程通过命令行运行以下测试：EditMode 的 `GameArchitectureTests` 共 4 项，3 项通过、1 项失败。失败项 `AssembliesAndPrefab_ResolveAfterMigration` 期望 `ILoadingHandler` 属于 `Game.Data` 程序集，实际为 `Game.Runtime`，与该文件的源码布局一致；接口的目标归属以及对应的代码或测试调整尚待确定。PlayMode 的 `WindowHandlerTests` 共 3 项，全部通过。结果和日志保存在本机工程 `Logs/COO28-editmode.xml`、`Logs/COO28-editmode.log`、`Logs/COO28-playmode.xml` 和 `Logs/COO28-playmode.log`，不会随仓库提交。上述结果不代表 Player 构建或目标设备已验证。

使用与工程版本匹配的 Unity Editor，通过命令行分别运行：

```text
Unity.exe -batchmode -nographics -projectPath "<工程绝对路径>" -runTests -testPlatform EditMode -testFilter Game.Tests.GameArchitectureTests -testResults "<EditMode结果路径>" -logFile "<EditMode日志路径>"
Unity.exe -batchmode -nographics -projectPath "<工程绝对路径>" -runTests -testPlatform PlayMode -testFilter Game.Tests.WindowHandlerTests -testResults "<PlayMode结果路径>" -logFile "<PlayMode日志路径>"
```
