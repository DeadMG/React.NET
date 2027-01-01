using React.Box.Events;
using React.Core;
using System;

namespace React.Box.Elements
{
    public class HandleEvents
    {
        public static EventHandlingElement<T> With<T>(Func<IEvent, T, IEventResult?> onEvent, IElement<T> child)
            where T : class, IElementState
        {
            return new EventHandlingElement<T>(null, (@event, state, path) => onEvent(@event, state), child);
        }

        /// <summary>
        /// Gives the handler a place of its own in the tree, so that events can be targetted at it.
        /// The handler is passed its path, which ends with the id.
        /// </summary>
        public static EventHandlingElement<T> With<T>(Guid id, Func<IEvent, T, ElementPath, IEventResult?> onEvent, IElement<T> child)
            where T : class, IElementState
        {
            return new EventHandlingElement<T>(id, onEvent, child);
        }
    }

    public class EventHandlingElement<T> : Element<EventHandlingElementState<T>, EventHandlingElement<T>>
        where T : class, IElementState
    {
        public EventHandlingElement(Guid? id, Func<IEvent, T, ElementPath, IEventResult?> onEvent, IElement<T> child)
        {
            this.Id = id;
            this.OnEvent = onEvent;
            this.Child = child;
        }

        public Guid? Id { get; }
        public Func<IEvent, T, ElementPath, IEventResult?> OnEvent { get; }
        public IElement<T> Child { get; }
    }

    public class EventHandlingElementState<T> : IElementState
        where T : class, IElementState
    {
        private readonly IComponentContext context;
        private readonly Func<IEvent, T, ElementPath, IEventResult?> onEvent;
        private readonly T nestedState;
        private readonly ElementPath ownPath;

        public EventHandlingElementState(EventHandlingElementState<T>? existing, EventHandlingElement<T> element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            this.context = context.Context;
            (ElementPath, T) UpdateChild() => (path.Materialise(), element.Child.Update(existing?.nestedState, context, bounds, path));

            onEvent = element.OnEvent;
            (ownPath, nestedState) = element.Id == null ? UpdateChild() : path.With(element.Id.Value.ToString(), UpdateChild);
        }

        public Bounds BoundingBox => nestedState.BoundingBox;

        public IEventResult? FireEvent(IEvent @event)
        {
            if (!@event.CanReach(BoundingBox, ownPath, context)) return null;

            // Targetted events pass through the elements above their targets without being handled there.
            if (@event is not ITargettedEvent targetted || targetted.IsTarget(ownPath, context))
            {
                var result = onEvent(@event, nestedState, ownPath);
                if (result != null) return result;
            }

            return nestedState.FireEvent(@event);
        }

        public void Render(IRenderer r)
        {
            nestedState.Render(r);
        }
    }
}
