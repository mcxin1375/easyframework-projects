# 游戏架构模板

示例工程使用 EasyFramework 的 `FlowMachine` 编排游戏流程，使用 Scene 承载各业务模块的核心入口和模块内部流程。`Game.Data` 程序集保存表数据，`Game.Window` 程序集保存窗口及其 Handler 契约，`Game.Runtime` 程序集保存流程、Scene 和 Manager。依赖从逻辑层指向界面层和数据层；三个程序集均配置为热更新程序集。`ILoadingHandler` 是 `LoadingManager` 使用的加载任务契约，与其同属 `Game.Runtime` 命名空间和程序集。Manager 各自负责独立功能，跨功能组合由业务层完成；程序集依赖、命名和扩展约定见 [示例项目开发规范](GAME_PROJECT_SPEC.md)。

```text
Startup → HybridCLR 入口 HotUpdate.Enter → G.InitializeAsync
                                              ↓
                              加载 ConfigData → G.TableLoader
                                              ↓
                                    G.GameFlow (FlowMachine)
                                              ↓
  GameLoginFlow → GameMainFlow → GamePlayingFlow
        ↓               ↓                 ↓
 LoginScene   MainScene   PlayingScene
```

`Main.Startup` 先打开 `AwakeWindow` 并等待一帧，再等待 `F.InitializeAsync()`，通过 `FHybridCLR.Manager.EnterAsync()` 进入热更新入口；入口完成后还会等待 Logo 播放结束并关闭首屏。`HotUpdate.Enter` 调用 `G.InitializeAsync()`：先通过 `F.ResLoader` 加载 `ConfigData`，使用生成的 `TableLoader.LoadFromText` 解析并保存到 `G.TableLoader`，再由 `G.GameFlow` 进入登录流程。导表配置、资源构建和表数据读取方式见 [配置表导出与运行时加载](../../Config/README.md)。`G.GameFlow` 是全局持有的 `FlowMachine`，具体的流程状态直接继承框架的 `FlowState`，由 `FlowMachine` 创建、缓存并驱动。当前三个状态各自进入和退出对应的 Scene；一个阶段需要协调多个模块时，可以在状态的进入和退出回调中按依赖顺序编排多个 Scene。

Scene 负责各自的业务和内部流程，例如 `MainScene` 打开和关闭 `MainWindow`，并实现 `IMainWindowHandler`。窗口只通过传入的 Handler 通知 Scene；状态切换由 Scene 执行。场景、资源和其他窗口也应由实际负责它们的模块按需管理。

## 状态切换

状态切换入口为 `G.GameFlow.EnterAsync<T>()`，当前已完成进入的状态可通过 `G.GameFlow.CurrentState` 查询。状态首次进入时按类型创建，无需注册或反射扫描。状态切换和 Scene 入口均在 Unity 主线程调用。

```csharp
// 在登录业务确认成功后调用。
await G.GameFlow.EnterAsync<GameMainFlow>();

// 在主界面开始游戏后调用。
await G.GameFlow.EnterAsync<GamePlayingFlow>();

// 战斗结束后返回主界面。
await G.GameFlow.EnterAsync<GameMainFlow>();
```

`FlowMachine` 先执行目标状态的预进入，再等待旧状态退出及新状态进入。旧状态开始退出后、目标状态进入完成前，`CurrentState` 为 `null`；重复进入同一状态也会执行退出和重新进入。进入尚未完成时发起新的进入会取消旧流程的令牌，但不会等待旧回调结束。业务 Scene 通过 `F.SceneManager` 进入和退出，同一 Scene 的生命周期按请求顺序推进，未开始的旧请求会被最新请求覆盖；不同 Scene 可以并发。Scene 的进入和退出不接受流程的取消令牌。

业务 Scene 是模块生命周期，不要求对应 Unity 场景。`PlayingScene` 使用 `F.SceneLoader` 加载名为 `ScenePlaying` 的 Unity 场景；业务 Scene 自身的进出并不自动加载或卸载 Unity 场景。接口迁移及并发规则见框架包内的 `Documentation/Runtime/SceneManager.md`。

旧的 `Controller<T>`、实例 Enter / Exit 扩展和 `F.ControllerManager` 已移除。业务类型改继承 `Scene<T>`，通过 `F.SceneManager.EnterAsync<T>()` 和 `ExitAsync<T>()` 编排；使用 HybridCLR 发布时，按项目发布流程重新生成 AOT 泛型引用和热更新产物。

`FlowMachine.EnterAsync` 会记录流程回调异常并结束，不将原异常重新抛给调用方。调用完成后可以通过 `CurrentState` 查询当前状态，但它不是操作结果码：例如重新进入同一状态时，预进入失败会保留原状态。当前模板不自动回滚已开始的 Scene；实际业务需要处理的清理和恢复由对应流程负责。

`FlowMachine.Destroy()` 不会等待或调用当前状态的异步退出。需要结束流程时，应由业务先等待当前状态及其持有的模块完成清理，再销毁流程机。`G.GameFlow` 是固定实例，销毁后不能再次进入状态。

## 加载进度

示例通过 `G.LoadingManager` 访问 `Game.Runtime.LoadingManager` 单例，将实现 `Game.Runtime.ILoadingHandler` 的任务传给 `Add` 或 `EnterAsync`；后者等待窗口打开操作完成，但不返回窗口或打开结果。任务通过 `IsLoading` 表示是否仍在加载，通过 `Progress` 提供 0 到 1 的进度，通过 `Weight` 提供大于 0 的整数权重。`LoadingManager` 读取这些成员来判断加载状态和计算总进度。`Add` 和 `EnterAsync` 会拒绝空任务和非正权重；任务注册期间权重必须始终为正。相同任务不会重复计入进度。

`LoadingManager` 使用 `Σ(任务进度 × 任务权重) / Σ任务权重` 计算总进度，读取时使用各任务当前的权重。已结束的任务按进度 1 计算，无任务时总进度为 1。例如权重分别为 1 和 3 的两个任务，进度分别为 0.5 和 0.25 时，总进度为 0.3125。

`Add` 和 `EnterAsync` 会请求打开 `LoadingWindow`，窗口使用 `IsLoading` 和总进度展示加载状态，所有任务结束后会将进度显示至 100% 并关闭。`Remove` 只将任务移出进度统计，不会取消实际任务；管理器在所有已注册任务结束后清空任务集合。

## 当前示例边界

- `LoginScene` 进入时打开 `LoginWindow` 并传入 `ILoginWindowHandler`；登录按钮通过 Handler 通知 Scene 切换至 `GameMainFlow`。当前示例没有接入实际登录服务。
- `GameMainFlow` 通过 `G.LoadingManager` 显示加载窗口，再进入 `MainScene`；Scene 的进入回调先启动 `MainSceneLoading`，再打开主窗口。主界面的开始按钮通过 `IMainWindowHandler` 通知 Scene 切换至 `GamePlayingFlow`。
- `PlayingScene` 进入时以 Additive 模式加载 `ScenePlaying`；当前退出回调只记录日志，尚未卸载该场景或实现战斗结束后的自动切换。
- 场景和 UI 与流程状态不要求一一对应。扩展时可在 Scene 中调用 `F.SceneLoader`、`F.WindowManager` 等现有服务，并在退出时清理本模块持有的内容。
- 新状态直接继承 `FlowState`，在回调中按业务需要编排 Scene、场景及其他操作。需要传递状态参数时，可调用 `G.GameFlow` 的强类型参数重载。
