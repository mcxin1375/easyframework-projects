using EasyFramework;
using Game.Window;

namespace Game.Runtime
{
    public class LoginController : Controller<LoginController>, ILoginWindowHandler
    {
        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("LoginController - OnEnter");
            FDebug.Log("LoginController - OnEnterAsync");
            await F.WindowManager.OpenAsync<LoginWindow, ILoginWindowHandler>(this);
        }

        protected override ETask OnExitAsync()
        {
            FDebug.Log("LoginController - OnExit");
            
            F.WindowManager.Close<LoginWindow>();
            return ETask.CompletedTask;
        }

        void ILoginWindowHandler.OnLogin() => G.GameFlow.EnterAsync<GameMainFlow>().Forget();
    }
}
