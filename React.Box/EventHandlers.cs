using React.Core;
using System;
using System.Collections.Generic;

namespace React.Box
{
    public class EventHandlers
    {
        private readonly Dictionary<Type, Action<IEvent>> eventHandlers = new Dictionary<Type, Action<IEvent>>();

        public EventHandlers Add<T>(Action<T> handler)
            where T : IEvent
        {
            eventHandlers[typeof(T)] = (IEvent ev) =>
            {
                if (ev is T t) handler(t);
            };

            return this;
        }

        public void Execute(IEnumerable<IEvent> events)
        {
            foreach (var ev in events)
            {
                if (eventHandlers.TryGetValue(ev.GetType(), out var handler)) handler(ev);
            }
        }
    }

    public class EventHandlers<S>
    {
        private readonly Dictionary<Type, Func<S, IEvent, S>> eventHandlers = new Dictionary<Type, Func<S, IEvent, S>>();

        public EventHandlers<S> Add<T>(Func<S, T, S> handler)
            where T : IEvent
        {
            eventHandlers[typeof(T)] = (S current, IEvent ev) =>
            {
                if (ev is T t) return handler(current, t);
                return current;
            };

            return this;
        }

        public S Execute(S start, IEnumerable<IEvent> events)
        {
            S current = start;

            foreach (var ev in events)
            {
                if (eventHandlers.TryGetValue(ev.GetType(), out var handler)) current = handler(current, ev);
            }

            return current;
        }
    }
}
