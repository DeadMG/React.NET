using React.Core;
using System;

namespace React.Box.Elements
{
    public class HandleEvents
    {
        public static EventHandlingElement<T> With<T>(Func<IEvent, T, IEventResult> onEvent, IElement<T> child)
            where T : class, IElementState
        {
            return new EventHandlingElement<T>(onEvent, child);
        }
    }

    public class EventHandlingElement<T> : Element<EventHandlingElementState<T>, EventHandlingElement<T>>
        where T : class, IElementState
    {
        public EventHandlingElement(Func<IEvent, T, IEventResult> onEvent, IElement<T> child)
        {
            this.OnEvent = onEvent;
            this.Child = child;
        }

        public Func<IEvent, T, IEventResult> OnEvent { get; }
        public IElement<T> Child { get; }
    }

    public class EventHandlingElementState<T> : IElementState
        where T : class, IElementState
    {
        private readonly Func<IEvent, T, IEventResult> onEvent;
        private readonly T nestedState;

        public EventHandlingElementState(EventHandlingElementState<T> existing, EventHandlingElement<T> element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            onEvent = element.OnEvent;
            nestedState = element.Child?.Update(existing?.nestedState, context, bounds, path);
        }

        public Bounds BoundingBox => nestedState.BoundingBox;

        public IEventResult FireEvent(IEvent @event)
        {
            var result = onEvent(@event, nestedState);
            if (result != null) return result;
            return nestedState?.FireEvent(@event);
        }

        public void Render(IRenderer r)
        {
            nestedState?.Render(r);
        }
    }
}
