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
            if (awakeWindow == null)
            {
                FDebug.LogError("启动失败，无法创建首屏 AwakeWindow。");
                return;
            }
            
            // 等待首屏渲染
            await ETask.NextFrame();
            
            // 初始化 热更新、资源加载
            await F.InitializeAsync();

            // 进入热更新程序集，触发：ETask/void HotUpdate.Enter
            // 业务程序集自行决定，是否要定义入口触发事件
            var result = await FHybridCLR.Manager.EnterAsync();
            if (result != IHybridCLRManager.EResult.Success)
            {
                var error = $"启动失败，HybridCLR 入口返回 {result}。";
                FDebug.LogError(error);
                var label = awakeWindow.WindowObject.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label != null) label.text = error;
                return;
            }

            await ETask.WaitUntil(() => awakeWindow.PlayLogoCompleted);
            await ETask.NextFrame();

            F.WindowManager.Close<AwakeWindow>();
        }
    }
}
