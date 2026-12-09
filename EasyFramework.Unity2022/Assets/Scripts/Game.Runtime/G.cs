
using EasyFramework;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    public static class G
    {
        public static readonly FlowMachine GameFlow = new();

        public static LoadingManager LoadingManager => LoadingManager.Instance;

        public static TableLoader TableLoader { get; private set; }

        public static async ETask InitializeAsync()
        {
            var ta = await F.ResLoader.LoadAssetAsync<TextAsset>("ConfigData");
            TableLoader = TableLoader.LoadFromText(ta.text);

            await GameFlow.EnterAsync<GameLoginFlow>();
        }
    }
}
