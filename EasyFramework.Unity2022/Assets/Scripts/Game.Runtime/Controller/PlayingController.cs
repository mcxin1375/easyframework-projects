using EasyFramework;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    public class PlayingController : Controller<PlayingController>
    {
        protected override void OnEnter() => FDebug.Log("PlayingController - Enter");
        protected override async ETask OnEnterAsync()
        {
            await F.SceneLoader.LoadSceneAsync("ScenePlaying", LoadSceneMode.Additive);
        }

        protected override void OnExit() => FDebug.Log("PlayingController - Exit");
    }
}
