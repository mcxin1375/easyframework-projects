using EasyFramework;
using Game.Window;

namespace Game.Runtime
{
    public class LoginController : Controller<LoginController>, ILoginWindowHandler
    {
        protected override void OnEnter() => FDebug.Log("LoginController - OnEnter");

        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("LoginController - OnEnterAsync");
            await F.WindowManager.OpenAsync<LoginWindow, ILoginWindowHandler>(this);
        }

        protected override void OnExit()
        {
            FDebug.Log("LoginController - OnExit");
            
            F.WindowManager.Close<LoginWindow>();
        }

        void ILoginWindowHandler.OnLogin() => G.GameFlow.EnterAsync<GameMainFlow>().Forget();
    }
}
