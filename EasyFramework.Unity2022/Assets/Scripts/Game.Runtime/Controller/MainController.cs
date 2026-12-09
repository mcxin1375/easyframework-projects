using EasyFramework;
using Game.Data;
using Game.Window;

namespace Game.Runtime
{
    public class MainControllerLoading : ControllerComponent, ILoadingHandler
    {
        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }
        public int Weight { get; private set; } = 100;

        
        protected override ETask OnPreEnterAsync()
        {
            IsLoading = true;
            return G.LoadingManager.EnterAsync(this);
        }

        protected override ETask OnAfterEnterAsync()
        {
            IsLoading = false;
            return ETask.DelaySeconds(2); // 模拟加载等待2秒
        }
    }

    public class MainController : Controller<MainController>, IMainWindowHandler
    {
        public readonly MainControllerLoading MainControllerLoading = new();
        
        protected override async ETask OnEnterAsync()
        {
            await F.WindowManager.OpenAsync<MainWindow, IMainWindowHandler>(this);
        }

        protected override void OnExit() => F.WindowManager.Close<MainWindow>();

        void IMainWindowHandler.OnStartGame() => G.GameFlow.EnterAsync<GamePlayingFlow>().Forget();
    }
}
