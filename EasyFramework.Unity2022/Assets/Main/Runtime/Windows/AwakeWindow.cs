
using EasyFramework;
using UnityEngine;

namespace Main
{
    public class AwakeWindow : WindowResources
    {
        public bool PlayLogoCompleted => Time.time >= _logoTime;

        private float _logoTime;

        protected override void OnOpen()
        {
            FDebug.Log($"AwakeWindow - Open");

            _logoTime = Time.time + 2;
        }

        protected override void OnClose()
        {
            FDebug.Log($"AwakeWindow - Close");

            _logoTime = 0;
        }
    }
}