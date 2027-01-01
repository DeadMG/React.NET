using React.Box.Elements;
using React.Core;
using System;
using System.Threading.Tasks;

namespace React.Box
{
    public abstract class StatefulComponent<P, S, C>
        where C : StatefulComponent<P, S, C>
    {
        internal S state;
        internal IUpdateContext? updateContext;

        public StatefulComponent(S initialState)
        {
            state = initialState;
        }

        public static StatefulComponentElement<P, S, C> CreateElement(P currentProps)
        {
            return new StatefulComponentElement<P, S, C>(currentProps);
        }

        public abstract IElement Render(P props, S state, IComponentContext context);

        public Task SetState(Func<S, S> newState)
        {
            if (updateContext == null) throw new InvalidOperationException("Can't set the state of a component before it is first rendered.");

            var source = new TaskCompletionSource();
            updateContext.OnNextUpdate(() =>
            {
                state = newState(state);
                source.TrySetResult();
            });
            return source.Task;
        }
    }

    public abstract class StatefulComponent<S, C> : StatefulComponent<EmptyProps, S, C>
        where C : StatefulComponent<S, C>
    {
        public StatefulComponent(S initialState)
            : base(initialState)
        {
        }
    }
}
