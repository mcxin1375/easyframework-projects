
using EasyFramework;
using Game.Core;

namespace Game.Runtime
{
    public static class G
    {
        public static readonly FlowMachine GameFlow = new();

        public static LoadingManager LoadingManager => LoadingManager.Instance;
        
        public static async ETask InitializeAsync()
        {
            await GameFlow.EnterAsync<GameLoginFlow>();
        }
    }
}
