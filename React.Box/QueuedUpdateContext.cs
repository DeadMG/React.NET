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
        private readonly RenderCheckedUpdateContext checkedContext;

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

            checkedContext = new RenderCheckedUpdateContext(this);

            currentDisposables = new HashSet<IDisposable>();
            currentElementState = checkedContext.Render(() => root.Update(null, new RenderContext(renderer, context, checkedContext, currentDisposables), initialBounds, new ElementPathBuilder()));
            renderer.RenderFrame(currentElementState);
        }

        public Task RenderFrame(Bounds bounds)
        {
            return Task.Run(() =>
            {
                var targetters = context.AllImplementing<IEventTargetter>().ToArray();
                var resultHandlers = context.AllImplementing<IEventResultHandler>().ToArray();

                while (queuedUpdates.TryDequeue(out var update))
                {
                    HandleUpdate(bounds, update, targetters, resultHandlers);
                }

                renderer.RenderFrame(currentElementState);
            });
        }

        private void HandleUpdate(Bounds bounds, Update update, IEventTargetter[] targetters, IEventResultHandler[] resultHandlers)
        {
            var resultQueue = new LocalQueue();
            if (update.UserDefinedAction != null)
            {
                update.UserDefinedAction();
            }
            else
            {
                // Earlier events in the frame can move the focus, so targets are only chosen now.
                var @event = targetters.Aggregate(update.ExternalEvent, (current, targetter) => targetter.Target(current));
                var result = currentElementState.FireEvent(@event);
                foreach (var handler in resultHandlers)
                {
                    handler.ProcessEventResult(resultQueue, @event, result);
                }
            }

            var newDisposables = new HashSet<IDisposable>();
            var newElementState = checkedContext.Render(() => root.Update(currentElementState, new RenderContext(renderer, context, checkedContext, newDisposables), bounds, new ElementPathBuilder()));
            foreach (var disposable in currentDisposables)
            {
                if (!newDisposables.Contains(disposable))
                    disposable.Dispose();
            }
            currentDisposables = newDisposables;
            currentElementState = newElementState;

            foreach(var item in resultQueue.Updates)
            {
                HandleUpdate(bounds, item, targetters, resultHandlers);
            }
        }

        private class LocalQueue : IUpdateContext
        {
            public Queue<Update> Updates { get; } = new Queue<Update>();

            public void OnNextUpdate(Action a) => Updates.Enqueue(new Update { UserDefinedAction = a });
            public void OnNextUpdate(IEvent cause) => Updates.Enqueue(new Update { ExternalEvent = cause });
        }

        private class RenderCheckedUpdateContext : IUpdateContext
        {
            private readonly QueuedUpdateContext parent;
            private bool rendering = false;

            public RenderCheckedUpdateContext(QueuedUpdateContext parent)
            {
                this.parent = parent;
            }

            public T Render<T>(Func<T> render)
            {
                rendering = true;
                try
                {
                    return render();
                }
                finally
                {
                    rendering = false;
                }
            }

            public void OnNextUpdate(Action a)
            {
                if (rendering) throw new InvalidOperationException("Can't cause effects whilst rendering!");
                parent.OnNextUpdate(a);
            }

            public void OnNextUpdate(IEvent cause)
            {
                if (rendering) throw new InvalidOperationException("Can't cause effects whilst rendering!");
                parent.OnNextUpdate(cause);
            }
        }
    }
}
