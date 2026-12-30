# EasyFramework 1.0.10 优化方案

2026-12-30 · 适用 [框架包 dev · 31f278d](https://github.com/mcxin1375/easyframework-unity/commit/31f278deefd2200cdafcdecd057029dd6d8292a4) 及 [示例工程 main · f2c38ef](https://github.com/mcxin1375/easyframework-projects/commit/f2c38ef2d2d164a7a5681f9b8a222569ecde88f7) · [调研与选型依据](UnityFrameworkComparison.md)

**优先让业务能识别失败、正确退出，并让发布流程能证明跑了哪些测试、带了哪版资源。** 保留现有 F 入口、ETask、Scene、Window 与 DLC 体系。性能改动先做同条件对照，达到门槛再合并。本文为实施建议，没有改动运行时代码。除合成 XML 检查外，问题依据来自静态源码，故障表现和性能收益均需按下述用例验证。

## 交付顺序

P0 是建议的下一轮必做项，P1 在相应回归用例稳定后推进，P2 由业务数据触发。优先级反映风险和实施顺序，不表示已发生线上事故。工作量按单人有效开发日估计，含对应自动化用例，假设现有编辑器、测试机与构建环境可用，外部联调和多平台适配另计。

| 编号 | 优先级与估算 | 改动位置 | 完成条件 |
| --- | --- | --- | --- |
| A | P0 · 1–2 日 | 父仓验证脚本 | 漏掉任一必需程序集即失败，可见实际执行的环境与数量。 |
| B | P0 · 2–3 日 | 父仓启动、业务 Scene、流程和 PlayMode 用例 | 缺窗口不误报启动成功，失败能重试，返回后玩法场景已卸载。 |
| C | P0 · 2–4 日 | 包内 Window、Scene 与运行时测试 | 一个组件解绑抛错，其他清理仍完成，原始错误可查。 |
| D | P0 · 1–2 日复现，确认后另 2–3 日 | 包内 Bundle 加载和真实依赖测试资源 | 原生依赖加载失败可识别，重试与共享引用均正确。 |
| E | P1 · 2–3 日 | 包内构建工具与发布测试 | 使用内置资源的项目可在打包前拒绝错误版本。正式发布此模式前优先实施。 |
| F | P1 · 3–5 日 | 包内初始化、DLC 与 RuntimeWindow，父仓示例 | 能区分卡在哪个阶段、哪项资源失败、能否重试。 |
| G | P1 · 2–3 日 | 包清单、快速开始、父仓验证矩阵 | 干净工程可重复接入，Old、New、Both 各有对应证据。 |
| H | P2 · 首次实验 2–3 日 | 包内加载器、性能用例 | 只在冷缓存收益足够且未损害正确性时采用并发。 |

**第一轮建议先做 A、B、C，以及 D 的复现，合计约 6–11 人日。** 若确认 D 需要修复，再增加 2–3 人日。这个估算不含 E 至 H。

A 可与 C、D 并行，B 的业务回归用例由 A 检查是否执行。D 先提交能区分成功与失败的测试，若未触发预期风险，记录环境和实际行为，保留生产代码。E 可独立验证，F 复用 B、D 的故障样本，H 依赖 D 的正确性基线。

## 一、先确认测试确实执行

### A · 按运行配置核对测试程序集

[现有脚本](../Test-EasyFramework.ps1#L21-L65) 先运行 .NET 工具测试，再在工程副本中跑 EditMode、PlayMode 并导入 Samples。过滤器包含 EasyFramework 和 Game，但每阶段只要求一个核心程序集有用例，再检查全局通过数等于总数。**本次把两份合成 XML 代入脚本第 36–38 行的条件，两个阶段都会接受只有核心套件通过的报告。** 这证明判定条件允许漏测，无法据此推断过去的实际执行结果。

```xml
<test-run total="1" passed="1">
  <test-suite name="EasyFramework.Tests.dll" total="1" />
</test-run>
```

PlayMode 反例把上面的名称换成 `EasyFramework.Lifecycle.Tests.dll`。建议从 [业务 EditMode](../EasyFramework.Unity2022/Assets/Tests/Editor/Game.Architecture.Tests.asmdef)、[业务 PlayMode](../EasyFramework.Unity2022/Assets/Tests/PlayMode/Game.Window.PlayModeTests.asmdef) 及包内 asmdef 建立下表。多项条件同时满足时，累加对应程序集。名称省略 `.dll`。预期集合根据启动验证时指定的工程配置决定，不能从已经发现的测试反推。

| 环境 | 必需 EditMode | 必需 PlayMode |
| --- | --- | --- |
| 示例工程基础集合 | EasyFramework.Tests、EasyFramework.Profiler.Editor.Tests、Game.Architecture.Tests | EasyFramework.Lifecycle.Tests、EasyFramework.Profiler.Tests、Game.Window.PlayModeTests |
| 已引入 HybridCLR 9.x | 加 [EasyFramework.HybridCLR.Tests](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework.HybridCLR/Tests/Editor/EasyFramework.HybridCLR.Tests.asmdef) | 沿用基础集合 |
| 已引入 URP | 沿用基础集合 | 加 [EasyFramework.URP.Tests](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework.URP/Tests/EasyFramework.URP.Tests.asmdef) |
| 安装 Input System 且只启用新版 | 加 [EasyFramework.InputSystem.Tests](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework.InputSystem/Tests/EasyFramework.InputSystem.Tests.asmdef) | 沿用基础集合 |

对每个必需程序集核对节点、用例数大于零、通过数等于总数，保留全局失败检查、退出码、编译错误、生成器告警与 Samples DLL 检查。缺失时输出环境、程序集名及报告路径。工具测试同步核对 Excel、SSH、Roslyn 三个项目的 TRX。用正确报告、删除业务套件、零用例、失败、跳过、可选包开关各做正反例。先归档一轮真实报告校对 Unity XML 的名称和层级，再启用阻断。

## 二、让界面与流程的结果一致

### B · 在业务入口确认就绪，在所有者退出时清理

下图是现有示例里登录路径的关键调用关系。虚线指向建议增加的校验点。

```mermaid
flowchart TD
    S["Startup.Run · 首屏"] --> I["F.InitializeAsync · DLC 与资源索引"]
    I --> H["FHybridCLR.Manager.EnterAsync"]
    H --> G["HotUpdate.Enter → G.InitializeAsync"]
    G --> F["GameFlow.EnterAsync · GameLoginFlow"]
    F --> C["SceneManager · LoginScene 先入栈"]
    C --> W["WindowManager.OpenAsync · LoginWindow"]
    W -.-> Q{"窗口非空且已打开？"}
    Q -->|是| R["确认本轮 Flow 已提交，再关闭首屏"]
    Q -->|否| X["本轮失败，清理已进入部分，保留首屏重试"]
    I -.->|异常| X
```

[Startup](../EasyFramework.Unity2022/Assets/Main/Runtime/Startup.cs#L18-L50) 先显示内置首屏，再初始化并判断 HybridCLR 的返回值。[HybridCLRManager](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework.HybridCLR/Runtime/HybridCLRManager.cs#L20-L49) 成功后会记住已进入状态。[HotUpdate.Enter](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/HotUpdate.cs) 等待 [G.InitializeAsync](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/G.cs#L16-L22)，后者加载 ConfigData 后等待登录 Flow。

| 现有行为与证据 | 建议改动 | 必测结果 |
| --- | --- | --- |
| [LoginScene](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Scene/LoginScene.cs#L8-L23) 与 [MainScene](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Scene/MainScene.cs#L24-L39) 等待打开但未检查返回值。[窗口冲突、提前关闭或加载失败均可能返回空](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/WindowManager/WindowManager.cs#L251-L298)。 | 必需窗口打开后检查非空和 IsOpen。缺失时让本次 Scene 进入失败。可选提示窗仍由业务决定是否跳过。ConfigData 缺失时报告资源名。 | 登录或主界面 Prefab 缺失、打开中撤销、重复点击分别注入。只允许当前有效请求提交，失败不关闭最后一个可恢复界面。 |
| [SceneManager](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/SceneManager/SceneManager.cs#L163-L194) 先入栈再执行回调，进入异常向上传递。[FlowMachine](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Core/Flow/FlowMachine.cs#L17-L65) 捕获异常并记录，[被打断的切换](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Core/Flow/FlowMachine.cs#L107-L137) 也可能正常返回。 | 在 Scene 的外层调用者对本轮已入栈部分做补偿退出。首次启动串行执行，G 在等待后校验登录 Flow 和必需窗口，再允许热更入口返回成功。Startup 捕获初始化异常，在内置首屏显示失败阶段和重试。 | 资源初始化异常、进入中抛错、修复后重试。失败轮不被 HybridCLR 记作成功，重试只出现一份登录界面，不重复绑定监听。 |
| [GameMainFlow](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Flow/GameMainFlow.cs#L10-L25) 在正常末尾才清除 IsLoading。[LoadingManager](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Manager/LoadingManager/LoadingManager.cs#L49-L81) 持有各个处理器。 | 让每轮逻辑在 `finally` 清理自己的标记与登记。若进入失败，清理 MainSceneLoading，避免依赖尚未执行的 AfterEnter。入口防重复点击，允许并发时按轮次判断归属，旧回调不能清除新一轮标记。 | 在等待一帧、开窗、进入主场景三处分别打断。旧任务晚到不能隐藏新 Loading，所有任务结束后无残留。 |
| [PlayingScene](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Scene/PlayingScene.cs#L7-L15) 叠加加载 ScenePlaying，退出仅记日志。[测试清理](../EasyFramework.Unity2022/Assets/Tests/PlayMode/WindowHandlerTests.cs#L18-L35) 另用 Unity API 卸载。 | 若场景仅归该玩法持有，复用 [SceneResLoader](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/SceneManager/SceneResLoader.cs#L27-L76) 作为字段并通过它加载，退出时由组件卸载。共享场景移交共同上层，避免多方各自卸载。 | 对登录 → 主界面 → 玩法 → 登录循环 10 次。在测试兜底清理前断言 Unity 场景已卸载、框架登记已清、下一轮能进入。卸载失败保留登记并能重试。 |

**实现边界。** 不在同一 Scene 的 OnEnterAsync 内等待自身退出，避免排队互等。旧状态已经退出时，由示例明确回到登录或错误页。不要让框架自动回滚全部场景。并发时 `IsEnter<T>()` 只表示当前类型，同类型旧请求也可能看见新一轮成功，须结合请求归属。保留 [请求覆盖、参数延后应用及池化语义](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/Documentation/Runtime/SceneManager.md#L33-L59)。

扩充 [WindowHandlerTests](../EasyFramework.Unity2022/Assets/Tests/PlayMode/WindowHandlerTests.cs#L103-L126) 时，对 `enter` 和清理中的 `reset` 在确认完成后各调用一次 `GetResult()`。只轮询 `IsCompleted` 不会消费结果。[池化任务](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/Documentation/Runtime/ETask.md#L40-L55) 每次只能消费一次，已有 await 或 Forget 的路径不再补取。

### C · 一个回调失败时，继续执行剩余清理

**触发路径。** [Window.Close](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/WindowManager/Window.cs#L164-L181) 先将 IsOpen 置为 false，再顺序解绑和关闭。若第一个解绑抛错，后续回调会被跳过。已有 finally 会取消窗口等待。[管理器捕获后销毁](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/WindowManager/WindowManager.cs#L300-L337)，[销毁再次调用 Close](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/WindowManager/Window.cs#L76-L99) 时已关闭，无法补完上一轮。类似地，[Scene 退出](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/SceneManager/Scene.cs#L26-L53) 的早期异常可能跳过后续组件卸载。[事件列表](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/Event/Event.cs#L17-L69) 仍可能持有未解绑的处理器。

**建议实现。** 保留正常顺序，逐项保护本轮已经开始绑定的对象与组件，部分绑定失败的当前组件也要能清理。解绑、关闭或退出、销毁分别处理，取消等待和必要的登记清理放在可靠执行的路径上。先保留原始异常，再记录后续失败的组件名与阶段，统一在原管理器边界处理。维持 Window 关闭异常后销毁、Scene 退出异常仅记录、失败时不伪造成功事件的约定。不要因一处失败重新调用整轮生命周期。

**验收。** 在第一个、中间和最后一个组件分别注入解绑异常，确认其余应清理的组件各执行一次。覆盖部分绑定失败、关闭后立刻重开、重复销毁、窗口结果等待取消和场景组件异步释放。当前派发已获取的事件快照按既有规则完成，下一轮派发没有旧监听。用 [WindowManagerReviewDiagnostics](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Runtime/WindowManagerReviewDiagnostics.cs)、[SceneManagerTests](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Runtime/SceneManagerTests.cs) 扩展，保留缓存、重入和参数回池测试。

## 三、确认依赖和交付内容

### D · 先复现 Bundle 依赖的原生加载失败

[加载器](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleLoader.cs#L154-L169) 已检查索引和热更下载结果。值得单独验证的是 **清单正确、文件已交给 Unity、依赖未形成有效 Bundle** 的路径。[同步加载](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleRequest.cs#L63-L84) 未使用各依赖的返回值，[异步完成判断](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleRequest.cs#L119-L132) 等待依赖不再加载后只返回主包。[原生请求结束](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleInfo.cs#L59-L76) 与 Bundle 有效性是两件事。

1. 用目标平台的真实构建产物组成 A → B、C → B。先在隔离副本验证完整文件可读，再令 B 在原生阶段失败。例如在副本中将 B 换成无法被 Unity 解析的文件，让测试清单匹配该文件并保留 A、C 的依赖关系。关闭 Editor 直读，记录依赖是否真的进入原生加载。若只触发下载或文件校验失败，不能算复现。
2. 同步和异步均记录主包返回值、依赖 Bundle、资源实例、持有者、引用数、请求回池和版本切换状态。如果主包可返回但必要依赖无效，按 [IResLoader](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/IResLoader.cs#L7-L20) 的缺包规则返回空并记录主包、依赖和失败阶段。
3. 只撤销本次新增的持有关系，区分同一持有者重复申请、同一请求的多个等待者、多个主包共享依赖。不能对共享包直接调用 UnloadForce。主包已驻留但依赖失败时，重试仍须能补齐依赖。
4. 补件重试成功，C 的有效引用未被 A 清除。全部使用者释放且缓存到期后，[CanChangeVersion](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleLoader.cs#L28-L35) 恢复，失败期间不替换活动索引。把本组用例与 [下载去重和失败测试](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Editor/DLCUpdaterTests.cs#L441-L530) 分开归档。

### E · 把资源版本与 Player 构建关联起来

[示例实际配置](../EasyFramework.Unity2022/Assets/EasyFrameworkData/Resources/EasyFrameworkSettings.asset#L17-L24) 是 Editor 直读、Player 使用 HotUpdate，下载上限为 3。[模式定义](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Core/ProjectSettings/EasyFrameworkSettings.cs#L19-L55) 的代码默认值为 StreamingAssets。[DLC 构建设置](../EasyFramework.Unity2022/ProjectSettings/EasyFramework/DLCBuilderSettings.asset#L18-L19) 开启复制，这个开关只影响构建输出。运行时如何取清单由 [DLCManager](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/DLCManager/DLCManager.cs#L17-L50) 决定。

[DLCBuilderUtility](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Editor/Tools/DLCBuilder/DLCBuilderUtility.cs#L192-L239) 已验证源目录、平铺清单和文件完整性，有 [发布失败保护测试](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Editor/BuildPublicationTests.cs#L125-L214)。风险在于随后独立运行 [PlayerBuilder](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilder.cs#L29-L51) 时，磁盘上可能保留一份文件完整、版本却不符合本次选择的旧包。建议在调用 handler 前复用现有校验逻辑，覆盖普通构建和 Gradle 导出。继续遵守 [单跑 Player 跳过资源构建](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Editor/BuildLifecycleTests.cs#L119-L128) 的约定。

| 路径 | 检查和交付证据 | 失败处理 |
| --- | --- | --- |
| StreamingAssets | 读取本次 CI 指定或按目标平台和 releaseVersion 选择的预期版本，空值跟随对应最新构建。核对平铺目录 `StreamingAssets/ResList` 的 versionUid、dlcVersionInfoUid、清单 uid、文件长度与现有摘要。明确选定的历史版本合法。 | 缺件、损坏、完整旧包与指定版本不同，严格发布时在 handler 前中止。旧工程先警告，无法取得预期来源时标为未核实，严格模式要求提供。只读检查，不重建或补拷。 |
| HotUpdate | 跳过内置内容强制检查。验证版本 URL 配置、目标平台和版本兼容索引。发布后用受控地址验证实际清单、首次启动、断网提示和重试。 | 配置缺失需明确指出。远端不可达与本地构建失败分开记录，失败不得把新版本标为已验证。 |
| Editor 直读 | 验证资源名、业务交互及生成代码。另建关闭直读的副本测试真实 Bundle。 | 不用直读的成功结果替代 Player 验收。 |

发布记录至少包含框架提交、构建目标、资源模式、预期与实际版本标识、文件数量、BuildReport 结果和产物路径。配置中的 URL 去掉敏感参数。严格模式失败时验证后续 [CI 上传步骤](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Editor/Tools/CIBuilder/CIBuilder.cs#L12-L35) 未执行、已有内容未变。成功后抽验成品内部清单，内置模式做一次离线冷启动。自定义 handler 若自行准备内容，需要明确校验时点并提交相同证据。

## 四、让接入和排障更容易

### F · 在已有面板展示启动、更新和任务状态

[RuntimeWindow](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Editor/Window/RuntimeWindow/RuntimeWindow.cs#L13-L73) 已有调试、资源包与加载器页面。[IDLCManager](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/DLCManager/IDLCManager.cs#L9-L34) 暴露三种更新结果，[DLCUpdater](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/DLCManager/DLCUpdater.cs#L239-L294) 已做并发限制、同文件合并、缓存校验和单文件日志。首批只扩展现有页面及示例首屏，按以下顺序交付。

| 顺序 | 记录什么 | 如何使用与验收 |
| --- | --- | --- |
| 1. 启动与开窗 | 本轮编号、阶段、开始时间、耗时、资源逻辑名、结果和原始异常类型。窗口区分正在加载、缺少层、关闭撤销、资源或回调失败。 | 诊断页可从登录失败追到对应窗口请求。A 被销毁，B 同类型重开，A 较晚返回也不会覆盖 B。保留 [原异常可查](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Tests/Runtime/WindowManagerReviewDiagnostics.cs#L157-L173) 和 OpenAsync 返回空的约定。 |
| 2. DLC 进度 | 依次记录版本查询、清单读取、下载、校验和版本切换。按物理文件去重，分开统计缓存命中、预计网络字节和已校验字节。 | 初期由包内记录供面板读取。业务确需进度时，提供可选观察入口，保留既有方法与 EResult，避免给所有 IDLCManager 实现新增必选成员。零文件、共享文件、下载中断、占用导致切换失败各有明确提示，重试不重复下载已验证内容。 |
| 3. ETask 排障 | 先在 Editor 按需记录池化任务源的类型、代次、开始、完成与消费时间，堆栈单独开启。 | 区分等待中与已完成未消费。使用有界记录和弱引用，不为观察任务再次 await 或 GetResult。关掉跟踪后不采集堆栈，不强持有业务对象。覆盖延迟消费、Forget、Preserve、取消、回池复用与关闭 Domain Reload 连续进入 Play。 |

例如某次启动记录可显示为 `#17 · LoginWindow · 预加载 · 资源缺失 · 420 ms`。这是建议展示格式。首屏只展示可理解的提示和下一步，技术详情留在诊断面板。沿用 [F.InitializeAsync](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/F.cs#L70-L98) 的并发共享和失败重试，不为统计创建全部 Manager。任务追踪应观察 [TaskAwaiter 的实际消费与清理](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/ETask/ETask.TaskAwaiter.cs#L150-L207)，单看 Ticker 会漏掉已完成未消费的任务。

### G · 在干净项目验证安装，并覆盖输入与渲染组合

[package.json](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/package.json) 只声明 Newtonsoft.Json 和 SBP。[快速开始](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/Documentation/GettingStarted.md#L3-L55) 另要求 UGUI 与 TMP。当前 [Runtime asmdef](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/EasyFramework.asmdef) 引用 TMP，且 [IWindowComponent](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/WindowManager/IWindow.cs#L36-L50) 公开 Button。[示例 manifest](../EasyFramework.Unity2022/Packages/manifest.json) 已安装 UI、URP 和 HybridCLR，所以只复制现有工程无法证明最小安装路径可用。

- **最小接入。** 用 2022.3.61f1、2022.3.62f3 的全新项目按固定提交安装，不复用示例 PackageCache。在 2022.3 验证通过后，建议包清单声明相应 Unity 版本及实际必需的 UI 依赖，文档保留开发分支入口并给出固定版本安装方式。若决定让 TMP 可选，先迁出 [Editor 适配代码](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleLoaderHelper.cs#L62-L87) 与硬引用，再验证无 TMP 工程。
- **可选能力。** 分别验证未装和已装 URP、HybridCLR 9.x 的工程。检查核心编译、导入 Samples 后两个程序集、最小资源初始化和开关一个窗口。记录 [Samples 的可选程序集引用](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/Samples~/Runtime/EasyFramework.Samples.Modules.asmdef) 在缺少依赖时的实际表现。纯 UPM 消费项目若运行包测试，在该测试项目显式启用包测试发现。最小项目无需示例的 Game 测试。
- **输入组合。** 当前 [activeInputHandler 为 0](../EasyFramework.Unity2022/ProjectSettings/ProjectSettings.asset#L922)，示例未引入 Input System。在独立副本验证 Old 无新版包、New 仅新版、Both 两套共存。按 [1.0.10 约定](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/CHANGELOG.md#L3-L17)，Old 和 Both 走旧版，New 走新版。各测一次短按、双指抬起、最后退订、默认 UI 点击与 Profiler 拖动。Both 一次点击只派发一次。设备触摸验收单列。
- **回退。** 先提交可重复的安装脚本和验证结果，再单独调整包清单。发生解析冲突时可独立撤回声明并恢复已有手动安装步骤，保留失败报告与复现工程配置。

## 五、用数据决定后续性能投入

### H · 对照首次加载的依赖下载策略

[单资源 HotUpdate 加载](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/ResLoader/AssetBundleLoader/AssetBundleLoader.cs#L154-L169) 在主包未驻留时逐个等待缺失依赖，然后再请求主包。与之不同，[整版更新](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/Manager/DLCManager/DLCUpdater.cs#L90-L122) 已批量等待下载。收益假设仅针对有多个缺失依赖的首次进入。

| 试验项 | 方案 |
| --- | --- |
| 分组 | A 保持现状。B 仅并发缺失依赖，成功后取主包。C 主包和依赖同时请求。复用原有同文件去重和限流，对比并发上限 1 和 3。 |
| 测量 | 同一目标机、同一构建参数与资源树、固定网络限速和往返延迟。分冷缓存、磁盘命中、内存驻留。记录按下进入到首个可交互帧、下载耗时、主线程最长帧、GC 分配、实际字节和峰值并发。各组预热后独立采样，冷缓存每次重置，建议每组至少 50 次并报告 P50、P95 和失败次数。 |
| 正确性 | 每个 [ETask 只消费一次](https://github.com/mcxin1375/easyframework-unity/blob/31f278deefd2200cdafcdecd057029dd6d8292a4/EasyFramework/Runtime/ETask/ETask.cs#L178-L203)，本轮任务全部结束后才释放下载中标记，失败不提前租用 Bundle 请求，不中断其他持有者的共享下载。不得为了加速删除校验。 |
| 建议合并门槛 | D 的用例全通过，共享文件只发起一次实际下载。冷缓存进入耗时 P95 至少降低 15%，磁盘命中和驻留 P95 退化均不超过 5%，成功路径无额外流量，失败率不升。检查失败路径的额外字节与最长帧，收益相近时选 B。未达标保留 A。 |

这些数值是首轮建议目标，尚无设备基线。若磁盘命中仍慢，应先分离文件校验、Unity 原生加载与 UI 初始化的耗时。示例 [MainSceneLoading](../EasyFramework.Unity2022/Assets/Scripts/Game.Runtime/Scene/MainScene.cs#L6-L23) 有 2 秒模拟等待，性能测试须隔离这段等待，业务验收仍保留原流程。

**暂缓事项。** 只有明确出现首包上限、关卡包按需交付或独立更新诉求，才在现有清单 UID 下试验资源分组预下载，先做传递依赖、物理文件去重和失败保留旧版。涉及清单格式、旧包回退或资源服务整体替换时，单独评估兼容性与迁移成本。现阶段保留 F 入口、业务自行持有 FlowMachine 以及按需接入的 HybridCLR、URP、Input System。

## 六、怎样判断可以发布

| 层级 | 必需证据 |
| --- | --- |
| 源码与构建 | 父仓和包各自的提交、引擎版本、依赖锁文件、编译日志、生成器与 Samples 结果。 |
| 自动化 | [Test-EasyFramework.ps1](../Test-EasyFramework.ps1) 的 TRX、两种模式 XML、实际发现程序集、失败注入和清理前断言。缺少环境时单列未执行范围。 |
| Player 内容与启动 | 真实资源模式、版本记录、产物内清单或受控远端版本、冷启动及断网恢复日志。 |
| 设备与玩法 | 目标设备上的登录、主界面、进入玩法、返回、再次进入，以及触摸、弱网和内存记录。性能用例附设备、网络条件与原始样本。 |

实施时先分开提交框架包与父仓变更，由父仓固定已经验证的包提交。对外 API 或生命周期变化同步更新包内文档、示例与变更说明。若项目已有自定义加载器、窗口或构建处理器，保留旧调用路径作为升级对照。
