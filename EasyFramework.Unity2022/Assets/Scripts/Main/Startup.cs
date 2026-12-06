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
            AwakeWindow awakeWindow = F.WindowManager.Open<AwakeWindow>();
            
            await ETask.NextFrame();
            await F.InitializeAsync();

            await FHybridCLR.Manager.EnterAsync();

            await ETask.WaitUntil(() => awakeWindow.PlayLogoCompleted);
            await ETask.NextFrame();

            F.WindowManager.Close<AwakeWindow>();
        }
    }
}
