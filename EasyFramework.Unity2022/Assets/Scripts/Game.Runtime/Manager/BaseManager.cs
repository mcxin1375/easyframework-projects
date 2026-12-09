using EasyFramework;

namespace Game.Runtime
{
    public abstract class BaseManager<T> : Singleton<T>, IFrameworkTick where T : BaseManager<T>, new()
    {
        protected BaseManager()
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
