using EasyFramework;

namespace Game.Runtime
{
    public abstract class GameManager<T> : Singleton<T>, IFrameworkTick where T : GameManager<T>, new()
    {
        protected GameManager()
        {
            F.Behaviour.Add(this);
        }

        void IFrameworkTick.OnUpdate() => OnUpdate();
        void IFrameworkTick.OnLateUpdate() => OnLateUpdate();
        void IFrameworkTick.OnDestroy() => OnDestroy();
        
        protected virtual void OnUpdate() { }
        protected virtual void OnLateUpdate() { }
    }
}
