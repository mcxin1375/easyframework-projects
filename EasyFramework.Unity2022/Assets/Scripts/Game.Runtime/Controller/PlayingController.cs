using EasyFramework;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    public class PlayingController : Controller<PlayingController>
    {
        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("PlayingController - Enter");
            await F.SceneLoader.LoadSceneAsync("ScenePlaying", LoadSceneMode.Additive);
        }

        protected override ETask OnExitAsync() { FDebug.Log("PlayingController - Exit"); return ETask.CompletedTask; }
    }
}
