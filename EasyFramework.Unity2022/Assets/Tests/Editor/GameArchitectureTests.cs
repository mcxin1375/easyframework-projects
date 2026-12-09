using System;
using System.Linq;
using System.Reflection;
using Game.Runtime;
using Game.Window;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    public class GameArchitectureTests
    {
        [Test]
        public void LoginButton_NotifiesTheCurrentHandler()
        {
            var window = new TestLoginWindow();
            var first = new LoginHandler();
            var second = new LoginHandler();
            ILoginWindowHandler handler = first;
            window.SetParams(in handler);
            var button = FindButton("LoginWindow", "Btn_Login");

            window.Click(button);
            handler = second;
            window.SetParams(in handler);
            window.Click(button);

            Assert.That(first.Clicks, Is.EqualTo(1));
            Assert.That(second.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void StartButton_NotifiesTheCurrentHandler()
        {
            var window = new TestMainWindow();
            var first = new MainHandler();
            var second = new MainHandler();
            IMainWindowHandler handler = first;
            window.SetParams(in handler);
            var button = FindButton("MainWindow", "BtnPlaying");

            window.Click(button);
            handler = second;
            window.SetParams(in handler);
            window.Click(button);

            Assert.That(first.Clicks, Is.EqualTo(1));
            Assert.That(second.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void AssembliesAndPrefab_ResolveAfterMigration()
        {
            Assert.That(typeof(ILoadingHandler).Assembly.GetName().Name, Is.EqualTo("Game.Runtime"));
            Assert.That(typeof(ILoadingHandler).Namespace, Is.EqualTo("Game.Runtime"));
            Assert.That(typeof(LoadingWindow).Assembly.GetName().Name, Is.EqualTo("Game.Window"));
            Assert.That(typeof(LoadingManager).Assembly.GetName().Name, Is.EqualTo("Game.Runtime"));
            Assert.That(typeof(LoginWindow).Assembly.GetReferencedAssemblies().Select(a => a.Name), Does.Not.Contain("Game.Runtime"));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Res_DLC/Windows/MainWindow/MainWindow.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<MainWindowTest>(true), Is.Not.Null);
        }

        [Test]
        public void DefaultHotUpdateLoadOrder_FollowsAssemblyDependencies()
        {
            var builder = Type.GetType("EasyFramework.HybridCLR.Editor.HybridCLRBuilderUtility, EasyFramework.HybridCLR.Editor", true);
            var config = builder.GetMethod("CreateLoadConfig", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
            var loadDlls = (string[])config.GetType().GetField("loadDlls").GetValue(config);

            Assert.That(loadDlls, Is.EqualTo(new[] { "Game.Data", "Game.Window", "Game.Runtime" }));
        }

        private static Button FindButton(string windowName, string buttonName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Res_DLC/Windows/{windowName}/{windowName}.prefab");
            Assert.That(prefab, Is.Not.Null);
            var button = prefab.GetComponentsInChildren<Button>(true).SingleOrDefault(b => b.name == buttonName);
            Assert.That(button, Is.Not.Null);
            return button;
        }

        private sealed class TestLoginWindow : LoginWindow
        {
            public void Click(Button button) => OnButtonClick(button);
        }

        private sealed class TestMainWindow : MainWindow
        {
            public void Click(Button button) => OnButtonClick(button);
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
    }
}
