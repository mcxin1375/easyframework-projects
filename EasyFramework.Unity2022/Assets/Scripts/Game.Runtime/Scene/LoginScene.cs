using EasyFramework;
using Game.Window;

namespace Game.Runtime
{
    public class LoginScene : Scene<LoginScene>, ILoginWindowHandler
    {
        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("LoginScene - OnEnter");
            FDebug.Log("LoginScene - OnEnterAsync");
            await F.WindowManager.OpenAsync<LoginWindow, ILoginWindowHandler>(this);
        }

        protected override ETask OnExitAsync()
        {
            FDebug.Log("LoginScene - OnExit");
            
            F.WindowManager.Close<LoginWindow>();
            return ETask.CompletedTask;
        }

        void ILoginWindowHandler.OnLogin() => G.GameFlow.EnterAsync<GameMainFlow>().Forget();
    }
}
