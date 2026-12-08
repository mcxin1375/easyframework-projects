
using EasyFramework;
using UnityEngine.UI;

namespace Game.Runtime
{
    public class LoginWindowUI : WindowComponent
    {
        public Button Btn_Login;
    }

    [WindowConfig(DestroyTime = 0)]
    public partial class LoginWindow : Window, IWindowUI<LoginWindowUI>
    {
        protected override void OnButtonClick(Button btn)
        {
            switch (btn.name)
            {
                case "Btn_Login":
                    G.GameFlow.EnterAsync<GameMainFlow>().Forget();
                    break;
            }
        }
    }
}
