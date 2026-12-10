using EasyFramework;
using Game.Window;

namespace Game.Runtime
{
    public class MainControllerLoading : ControllerComponent, ILoadingHandler
    {
        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }
        public int Weight { get; private set; } = 100;

        
        public ETask StartAsync()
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
            await MainControllerLoading.StartAsync();
            await F.WindowManager.OpenAsync<MainWindow, IMainWindowHandler>(this);
        }

        protected override ETask OnExitAsync() { F.WindowManager.Close<MainWindow>(); return ETask.CompletedTask; }

        void IMainWindowHandler.OnStartGame() => G.GameFlow.EnterAsync<GamePlayingFlow>().Forget();
    }
}
