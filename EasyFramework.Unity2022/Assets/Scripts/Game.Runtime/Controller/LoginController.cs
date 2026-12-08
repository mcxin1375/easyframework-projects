using EasyFramework;

namespace Game.Runtime
{
    public class LoginController : Controller<LoginController>
    {
        protected override void OnEnter() => FDebug.Log("LoginController - OnEnter");

        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("LoginController - OnEnterAsync");
            await F.WindowManager.OpenAsync<LoginWindow>();
        }

        protected override void OnExit()
        {
            FDebug.Log("LoginController - OnExit");
            
            F.WindowManager.Close<LoginWindow>();
        }
    }
}
