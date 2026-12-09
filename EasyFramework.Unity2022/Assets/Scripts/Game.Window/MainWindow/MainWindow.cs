
using EasyFramework;
using UnityEngine.UI;

namespace Game.Window
{
    public interface IMainWindowHandler
    {
        void OnStartGame();
    }

    public class MainWindowUI : WindowComponent
    {
        public UIScrollRectBehaviour SR_List;

        public readonly UIScrollRectList<MainWindowItem, int> List = new();

        protected override void OnWindowLoaded()
        {
            List.Initialize(SR_List);
        }
    }

    public class MainWindowItem : UIGridItemBehaviour<int>
    {
        
    }

    [WindowConfig(DestroyTime = 1)]
    public partial class MainWindow : EasyFramework.Window, IWindowUI<MainWindowUI>, ITParams<IMainWindowHandler>
    {
        protected override void OnOpen()
        {
            FDebug.Log($"MainWindow - Open");

            int[] arr = new int[100];
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i] = i;
            }
            UI.List.Refresh(arr);
        }

        protected override void OnClose()
        {
            FDebug.Log($"MainWindow - Close");
        }

        protected override void OnButtonClick(Button btn)
        {
            switch (btn.name)
            {
                case "BtnPlaying":
                    T1.OnStartGame();
                    break;
            }
        }
    }
}
