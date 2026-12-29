using React.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace React.Box
{
    public class QueuedUpdateContext : IUpdateContext
    {
        // Immutable- no sync required
        private readonly IElement root;
        private readonly IRenderer renderer;
        private readonly IComponentContext context;
        private readonly ConcurrentQueue<Update> queuedUpdates = new ConcurrentQueue<Update>();

        private IElementState currentElementState;
        private HashSet<IDisposable> currentDisposables;
        private Bounds currentBounds;

        private class Update
        {
            public Action UserDefinedAction { get; set; }
            public IEvent ExternalEvent { get; set; }
        }
                
        public void OnNextUpdate(Action a)
        {
            queuedUpdates.Enqueue(new Update { UserDefinedAction = a });
        }

        public void OnNextUpdate(IEvent cause)
        {
            queuedUpdates.Enqueue(new Update { ExternalEvent = cause });
        }
        
        public QueuedUpdateContext(IElement root, IRenderer renderer, IComponentContext context, Bounds initialBounds)
        {
            this.root = root;
            this.renderer = renderer;
            this.context = context;

            currentBounds = initialBounds;
            currentDisposables = new HashSet<IDisposable>();
            currentElementState = root.Update(null, new RenderContext(renderer, context, this, currentDisposables), currentBounds);
            renderer.RenderFrame(currentElementState);
        }

        public Task RenderFrame()
        {
            return Task.Run(() =>
            {
                var events = new List<IEvent>();
                while(queuedUpdates.TryDequeue(out var update))
                {
                    if (update.UserDefinedAction != null) update.UserDefinedAction();
                    else events.Add(update.ExternalEvent);
                }
                if (events.Count > 0) currentElementState.FireEvents(new FrameEvents { Events = events.ToArray() });

                var newDisposables = new HashSet<IDisposable>();
                var newElementState = root.Update(currentElementState, new RenderContext(renderer, context, this, newDisposables), currentBounds);
                foreach (var disposable in currentDisposables)
                {
                    if (!newDisposables.Contains(disposable))
                        disposable.Dispose();
                }
                currentDisposables = newDisposables;
                currentElementState = newElementState;

                renderer.RenderFrame(currentElementState);
            });
        }
    }
}
