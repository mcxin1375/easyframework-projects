using System.Collections;
using System.Linq;
using EasyFramework;
using Game.Runtime;
using Game.Window;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public class WindowHandlerTests
    {
        private bool _flowStarted;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_flowStarted)
            {
                var reset = G.GameFlow.EnterAsync<GameLoginFlow>();
                var deadline = Time.realtimeSinceStartup + 10;
                while (!reset.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

                var scene = UnitySceneManager.GetSceneByName("ScenePlaying");
                if (scene.isLoaded) yield return UnitySceneManager.UnloadSceneAsync(scene);
                _flowStarted = false;
            }
            F.WindowManager.Destroy<LoginWindow>();
            F.WindowManager.Destroy<MainWindow>();
            F.WindowManager.Destroy<LoadingWindow>();
        }

        [UnityTest]
        public IEnumerator MainWindow_AsyncOpenInitializesPrefabAndInjectedHandler()
        {
            var initialization = F.InitializeAsync();
            var deadline = Time.realtimeSinceStartup + 10;
            while (!initialization.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(initialization.GetAwaiter().IsCompleted, Is.True);
            initialization.GetAwaiter().GetResult();

            var handler = new MainHandler();
            var loading = F.WindowManager.OpenAsync<MainWindow, IMainWindowHandler>(handler);
            deadline = Time.realtimeSinceStartup + 10;
            while (!loading.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(loading.GetAwaiter().IsCompleted, Is.True);
            var window = loading.GetAwaiter().GetResult();
            Assert.That(window, Is.Not.Null);
            var obj = window.WindowObject;
            Assert.That(obj.activeSelf, Is.True);
            Assert.That(window.IsOpen, Is.True);
            Assert.That(F.WindowManager.IsOpen<MainWindow>(), Is.True);
            Assert.That(window.UI.SR_List.Grid, Is.Not.Null);

            var button = obj.GetComponentsInChildren<Button>(true).Single(b => b.name == "BtnPlaying");
            button.onClick.Invoke();
            Assert.That(handler.Clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PrefabButtons_NotifyInjectedHandlers()
        {
            var loginHandler = new LoginHandler();
            var login = F.WindowManager.Open<LoginWindow, ILoginWindowHandler>(loginHandler);
            Assert.That(login, Is.Not.Null);
            var loginButton = login.WindowObject.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Login");
            loginButton.onClick.Invoke();
            Assert.That(loginHandler.Clicks, Is.EqualTo(1));

            var mainHandler = new MainHandler();
            var main = F.WindowManager.Open<MainWindow, IMainWindowHandler>(mainHandler);
            Assert.That(main, Is.Not.Null);
            Assert.That(main.WindowObject.GetComponentInChildren<MainWindowTest>(true), Is.Not.Null);
            var startButton = main.WindowObject.GetComponentsInChildren<Button>(true).Single(b => b.name == "BtnPlaying");
            startButton.onClick.Invoke();
            Assert.That(mainHandler.Clicks, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LoadingWindow_DisplaysTheInjectedLoadingState()
        {
            var handler = new LoadingHandler { IsLoading = true, Progress = 0.75f };
            var window = F.WindowManager.Open<LoadingWindow, ILoadingWindowHandler>(handler);
            Assert.That(window, Is.Not.Null);
            yield return null;
            yield return null;
            Assert.That(window.IsOpen, Is.True);
            Assert.That(window.UI.ImgProgress.fillAmount, Is.GreaterThan(0));
            Assert.That(window.UI.ImgProgress.fillAmount, Is.LessThan(1));

            handler.IsLoading = false;
            window.UI.ImgProgress.fillAmount = 1;
            yield return null;
            yield return null;
            Assert.That(window.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator SceneHandlers_AdvanceTheGameFlow()
        {
            _flowStarted = true;
            var enter = G.GameFlow.EnterAsync<GameLoginFlow>();
            var deadline = Time.realtimeSinceStartup + 10;
            while (!enter.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(G.GameFlow.CurrentState, Is.InstanceOf<GameLoginFlow>());

            var login = F.WindowManager.GetWindow<LoginWindow>();
            Assert.That(login, Is.Not.Null);
            login.WindowObject.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Login").onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 10;
            while (G.GameFlow.CurrentState is not GameMainFlow && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(G.GameFlow.CurrentState, Is.InstanceOf<GameMainFlow>());

            var main = F.WindowManager.GetWindow<MainWindow>();
            Assert.That(main, Is.Not.Null);
            main.WindowObject.GetComponentsInChildren<Button>(true).Single(b => b.name == "BtnPlaying").onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 10;
            while (G.GameFlow.CurrentState is not GamePlayingFlow && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(G.GameFlow.CurrentState, Is.InstanceOf<GamePlayingFlow>());
            Assert.That(UnitySceneManager.GetSceneByName("ScenePlaying").isLoaded, Is.True);
        }

        private sealed class LoginHandler : ILoginWindowHandler
        {
            public int Clicks;
            public void OnLogin() => Clicks++;
        }

        private sealed class MainHandler : IMainWindowHandler
        {
            public int Clicks;
            public void OnStartGame() => Clicks++;
        }

        private sealed class LoadingHandler : ILoadingWindowHandler
        {
            public bool IsLoading { get; set; }
            public float Progress { get; set; }
        }
    }
}
