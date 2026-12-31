using React.Box.ComponentContext;
using React.Box.EventResults;
using React.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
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

            currentDisposables = new HashSet<IDisposable>();
            currentElementState = root.Update(null, new RenderContext(renderer, context, this, currentDisposables), initialBounds);
            renderer.RenderFrame(currentElementState);
        }

        public Task RenderFrame(Bounds bounds)
        {
            return Task.Run(() =>
            {
                var resultHandlers = context.AllImplementing<IEventResultHandler>().ToArray();

                while (queuedUpdates.TryDequeue(out var update))
                {
                    if (update.UserDefinedAction != null)
                    {
                        update.UserDefinedAction();
                    }
                    else
                    {
                        var result = currentElementState.FireEvent(update.ExternalEvent);
                        foreach (var handler in resultHandlers)
                        {
                            handler.ProcessEventResult(this, update.ExternalEvent, result);
                        }
                    }

                    var newDisposables = new HashSet<IDisposable>();
                    var newElementState = root.Update(currentElementState, new RenderContext(renderer, context, this, newDisposables), bounds);
                    foreach (var disposable in currentDisposables)
                    {
                        if (!newDisposables.Contains(disposable))
                            disposable.Dispose();
                    }
                    currentDisposables = newDisposables;
                    currentElementState = newElementState;
                }

                renderer.RenderFrame(currentElementState);
            });
        }
    }
}
