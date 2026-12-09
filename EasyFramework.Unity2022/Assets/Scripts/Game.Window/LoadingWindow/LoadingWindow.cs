
using EasyFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Window
{
    public interface ILoadingWindowHandler
    {
        bool IsLoading { get; }
        float Progress { get; }
    }
    
    public class LoadingWindowUI : WindowComponent
    {
        public Image ImgProgress;
    }

    [WindowConfig(Layer = UILayer.Loading, DestroyTime = 0)]
    public sealed partial class LoadingWindow : EasyFramework.Window, IWindowUI<LoadingWindowUI>, ITParams<ILoadingWindowHandler>
    {
        protected override void OnOpen()
        {
            UI.ImgProgress.fillAmount = 0;
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            bool isLoading = T1.IsLoading;
            var progress = isLoading ? Mathf.Min(T1.Progress, 0.99f) : 1f;
            if (UI.ImgProgress.fillAmount < progress)
            {
                UI.ImgProgress.fillAmount = Mathf.MoveTowards(UI.ImgProgress.fillAmount,
                    Mathf.Clamp01(progress), Time.unscaledDeltaTime);
            }
            if (!isLoading && UI.ImgProgress.fillAmount >= 1) Close();
        }
    }
}
