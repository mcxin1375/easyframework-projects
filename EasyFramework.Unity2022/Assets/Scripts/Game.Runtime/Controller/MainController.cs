
using EasyFramework;

namespace Game.Runtime
{
    public class MainController : Controller<MainController>
    {
        protected override async ETask OnEnterAsync()
        {
            await F.WindowManager.OpenAsync<MainWindow>();
        }
    }
}