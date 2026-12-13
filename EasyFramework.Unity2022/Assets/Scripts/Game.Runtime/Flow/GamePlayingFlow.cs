using System.Threading;
using EasyFramework;

namespace Game.Runtime
{
    public class GamePlayingFlow : FlowState
    {
        protected override async ETask OnEnterAsync(CancellationToken token)
        {
            await F.SceneManager.EnterAsync<PlayingScene>();
        }

        protected override ETask OnExitAsync(CancellationToken token)
        {
            return F.SceneManager.ExitAsync<PlayingScene>();
        }
    }
}
