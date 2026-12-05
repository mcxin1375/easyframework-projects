using EasyFramework;

namespace Game.Runtime
{
    public static class HotUpdate
    {
        public static async ETask Enter()
        {
            FDebug.Log("Game.Runtime: HotUpdate-Enter");

            await MainController.Instance.EnterAsync();
        }
    }
}