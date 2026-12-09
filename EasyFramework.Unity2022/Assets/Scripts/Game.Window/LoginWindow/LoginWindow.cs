
using EasyFramework;
using UnityEngine.UI;

namespace Game.Window
{
    public interface ILoginWindowHandler
    {
        void OnLogin();
    }

    public class LoginWindowUI : WindowComponent
    {
        public Button Btn_Login;
    }

    [WindowConfig(DestroyTime = 0)]
    public partial class LoginWindow : EasyFramework.Window, IWindowUI<LoginWindowUI>, ITParams<ILoginWindowHandler>
    {
        protected override void OnButtonClick(Button btn)
        {
            switch (btn.name)
            {
                case "Btn_Login":
                    T1.OnLogin();
                    break;
            }
        }
    }
}
