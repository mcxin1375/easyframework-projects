using System;
using System.Collections.Generic;
using EasyFramework;

namespace Game.Runtime
{
    public interface ILoadingHandler
    {
        bool IsLoading { get; }
        float Progress => 0;
        int Weight => 100;
    }

    public sealed class LoadingManager : GameManager<LoadingManager>, ILoadingWindowHandler
    {
        private readonly HashSet<ILoadingHandler> _handlers = new();

        public bool IsLoading
        {
            get
            {
                foreach (var handler in _handlers)
                {
                    if (handler.IsLoading)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public float Progress
        {
            get
            {
                if (_handlers.Count == 0)
                {
                    return 1f;
                }

                var weightedProgress = 0f;
                var totalWeight = 0f;
                foreach (var handler in _handlers)
                {
                    var weight = handler.Weight;
                    var progress = handler.IsLoading ? handler.Progress : 1f;
                    weightedProgress += progress * weight;
                    totalWeight += weight;
                }

                return weightedProgress / totalWeight;
            }
        }
        
        public async ETask EnterAsync(ILoadingHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (handler.Weight <= 0) throw new ArgumentException("Loading handler weight must be greater than zero.", nameof(handler));

            _handlers.Add(handler);

            await F.WindowManager.OpenAsync<LoadingWindow, ILoadingWindowHandler>(this);
        }

        public void Add(ILoadingHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (handler.Weight <= 0) throw new ArgumentException("Loading handler weight must be greater than zero.", nameof(handler));

            _handlers.Add(handler);

            F.WindowManager.Open<LoadingWindow, ILoadingWindowHandler>(this);
        }

        public void Remove(ILoadingHandler handler)
        {
            _handlers.Remove(handler);
        }

        protected override void OnUpdate()
        {
            if (!IsLoading) _handlers.Clear();
        }
    }
}
