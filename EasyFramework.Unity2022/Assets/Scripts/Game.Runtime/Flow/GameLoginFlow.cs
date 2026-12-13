using System.Threading;
using EasyFramework;

namespace Game.Runtime
{
    public class GameLoginFlow : FlowState
    {
        protected override async ETask OnEnterAsync(CancellationToken token)
        {
            await F.SceneManager.EnterAsync<LoginScene>();
        }

        protected override ETask OnExitAsync(CancellationToken token)
        {
            return F.SceneManager.ExitAsync<LoginScene>();
        }
    }
}
