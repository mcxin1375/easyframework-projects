using EasyFramework;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    public class PlayingScene : Scene<PlayingScene>
    {
        protected override async ETask OnEnterAsync()
        {
            FDebug.Log("PlayingScene - Enter");
            await F.SceneLoader.LoadSceneAsync("ScenePlaying", LoadSceneMode.Additive);
        }

        protected override ETask OnExitAsync() { FDebug.Log("PlayingScene - Exit"); return ETask.CompletedTask; }
    }
}
