using EasyFramework;
using EasyFramework.HybridCLR;
using UnityEngine;

namespace Main
{
    public class Startup : MonoBehaviour
    {
        void Start()
        {
            Application.runInBackground = true;
            Run().Forget();
        }

        private async ETask Run()
        {
            await ETask.NextFrame();
            await F.InitializeAsync();

            AwakeWindow awakeWindow = F.WindowManager.Open<AwakeWindow>();
            await ETask.WaitUntil(() => awakeWindow.PlayLogoCompleted);

            await FHybridCLR.Manager.EnterAsync();
            await ETask.NextFrame();

            F.WindowManager.Close<AwakeWindow>();
        }
    }
}
