using System.Threading;
using EasyFramework;

namespace Game.Runtime
{
    public class GamePlayingFlow : FlowState
    {
        protected override async ETask OnEnterAsync(CancellationToken token)
        {
            await PlayingController.Instance.EnterAsync();
        }

        protected override ETask OnExitAsync(CancellationToken token)
        {
            return PlayingController.Instance.ExitAsync();
        }
    }
}
