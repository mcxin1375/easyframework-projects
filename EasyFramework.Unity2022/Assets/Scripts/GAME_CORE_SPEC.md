# Game.Core 开发规范

本文适用于示例工程 `EasyFramework.Unity2022/Assets/Scripts/Game.Core`。`Game.Core` 用于封装可在游戏业务中复用的通用功能；具体游戏流程和业务模块位于 `Game.Runtime`，负责按需要组合这些功能。

## 程序集与目录

```text
EasyFramework.Unity2022/Assets/Scripts/
├── Game.Core/                 # 通用功能，命名空间 Game.Core
│   └── Manager/
│       ├── GameManager.cs     # 可选的管理器基类
│       └── LoadingManager/    # 加载功能及其窗口
└── Game.Runtime/              # 业务流程、Controller 和业务窗口，命名空间 Game.Runtime
```

- `Game.Runtime` 引用 `Game.Core`；`Game.Core` 不引用 `Game.Runtime`。两个程序集都可以使用各自已引用的 EasyFramework 能力。
- `Game.Core` 中的代码使用 `Game.Core` 命名空间，`Game.Runtime` 中的代码使用 `Game.Runtime` 命名空间；文件夹不另加命名空间层级。
- 当前工程的 HybridCLR 配置已将 `Game.Core` 和 `Game.Runtime` 都列为热更新程序集，默认列表中的 `Game.Core` 排在 `Game.Runtime` 前。调整程序集引用或配置自定义加载列表时，应保持该加载顺序，并确保两个程序集都在进入业务前加载。
- 通用功能的实现和专有类型按功能组织，资源遵循工程的资源目录和加载规则。例如 `LoadingWindow` 类型位于加载功能目录，预制体位于 `Assets/Res_DLC/Windows/LoadingWindow`；登录窗口、主界面及游戏流程属于 `Game.Runtime`。

## Manager 的职责与依赖

1. 一个 Manager 负责一项明确的通用功能，拥有该功能的状态和操作。对外提供调用该功能实际需要的接口，不暴露其他 Manager 的内部状态。
2. `Game.Core` 中的 Manager 之间不直接引用、调用、持有或创建彼此，也不依赖其他 Manager 的初始化、执行或销毁顺序。不要通过全局事件等方式让一个 Manager 隐式驱动另一个 Manager。
3. Manager 可以使用它自身功能所需的 EasyFramework、Unity 能力和内部类型。例如 `LoadingManager` 使用框架的窗口服务打开自己的 `LoadingWindow`，并不调用另一个 `Game.Core` Manager。
4. Manager 不依赖 `Game.Runtime` 的 `G`、Flow、Controller 或业务窗口，不决定业务流程跳转。需要业务提供状态或操作时，可以定义属于本功能的接口，由业务侧实现并传入；无需为假设的变化预先增加接口或抽象。
5. 不同功能之间需要交换数据、决定调用时机或安排先后顺序时，由 `Game.Runtime` 的 Flow、Controller 等业务代码完成。删除一个未被使用的功能时，不应要求修改其他 `Game.Core` Manager。

## 创建与调用

按功能在 `Game.Core/Manager/<功能名>/` 中放置 Manager 及其专有类型。需要单例与框架逐帧回调的 Manager 可以继承现有的 `GameManager<T>`：实例创建时会注册到 `F.Behaviour`，可按需重写 `OnUpdate` 和 `OnLateUpdate`。不需要逐帧回调的功能不必为了统一形式引入该基类。

在业务层按需引用 `Game.Core`。现有 `G` 暴露 `LoadingManager.Instance`，业务也可以直接访问该实例；`G` 是业务侧的访问入口，不是 `Game.Core` 的依赖。不要在一个 Manager 中通过 `G` 或其他全局入口调用另一个 Manager。

当前 `GameMainFlow` 实现 `ILoadingHandler` 并调用 `G.LoadingManager.EnterAsync(this)`，随后进入 `MainController`。加载状态由业务设置，`LoadingManager` 只负责登记任务、统计进度和显示自己的加载窗口。其他业务要组合多个通用功能时，也由业务层调用各自的接口并安排顺序。

使用依赖框架的功能前，先完成框架初始化；示例由 `Main.Startup` 等待 `F.InitializeAsync()`，再进入热更新业务。异步操作和输入参数的约束应写在各功能的文档中，由业务调用方遵守。新增功能时，优先使用假数据验证 Manager 自身行为，以及业务层传入数据和组合调用的结果。

## 加载功能的现有约定

`LoadingManager` 接收实现 `ILoadingHandler` 的任务：`IsLoading` 表示是否仍在加载，`Progress` 是 0 到 1 的进度，`Weight` 是大于 0 的整数。`Add` 和 `EnterAsync` 都会登记任务并请求打开窗口，`EnterAsync` 还会等待打开操作完成，但不返回窗口或打开结果；同一任务不会重复计入统计。

总进度为 `Σ(任务进度 × 任务权重) / Σ任务权重`。已结束的任务按进度 1 计算，无任务时总进度为 1。`Remove` 只移除统计，不取消任务；所有登记任务结束后，管理器会清空任务集合，加载窗口显示至 100% 后关闭。调用方负责维护任务状态，且登记期间权重必须始终为正。具体游戏流程见 [游戏架构模板](GAME_ARCHITECTURE.md)。
