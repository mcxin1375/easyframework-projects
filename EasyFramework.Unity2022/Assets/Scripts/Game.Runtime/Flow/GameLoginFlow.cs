using System.Threading;
using EasyFramework;

namespace Game.Runtime
{
    public class GameLoginFlow : FlowState
    {
        protected override async ETask OnEnterAsync(CancellationToken token)
        {
            await LoginController.Instance.EnterAsync();
        }

        protected override ETask OnExitAsync(CancellationToken token)
        {
            return LoginController.Instance.ExitAsync();
        }
    }
}
