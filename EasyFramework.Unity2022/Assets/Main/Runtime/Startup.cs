using EasyFramework;
using EasyFramework.HybridCLR;
using UnityEngine;

namespace Main
{
    /*
     * Main 位于不可热更新程序集，用于负责游戏底包的启动流程跟初始化
     */
    public class Startup : MonoBehaviour
    {
        void Start()
        {
            Application.runInBackground = true;
            Run().Forget();
        }

        private async ETask Run()
        {
            // 打开首屏界面
            AwakeWindow awakeWindow = F.WindowManager.Open<AwakeWindow>();
            
            // 等待首屏渲染
            await ETask.NextFrame();
            
            // 初始化 热更新、资源加载
            await F.InitializeAsync();

            // 进入热更新程序集，触发：ETask/void HotUpdate.Enter
            // 业务程序集自行决定，是否要定义入口触发事件
            await FHybridCLR.Manager.EnterAsync();

            await ETask.WaitUntil(() => awakeWindow.PlayLogoCompleted);
            await ETask.NextFrame();

            F.WindowManager.Close<AwakeWindow>();
        }
    }
}
