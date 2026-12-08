using System.Threading;
using EasyFramework;
using Game.Core;

namespace Game.Runtime
{
    public class GameMainFlow : FlowState, ILoadingHandler
    {
        public bool IsLoading { get; private set; }
        public int Weight => 1;

        protected override async ETask OnEnterAsync(CancellationToken token)
        {
            IsLoading = true;
            
            await G.LoadingManager.EnterAsync(this);
            await ETask.NextFrame(token);
            
            await MainController.Instance.EnterAsync();
            
            IsLoading = false;
        }

        protected override ETask OnExitAsync(CancellationToken token)
        {
            return MainController.Instance.ExitAsync();
        }
    }
}
