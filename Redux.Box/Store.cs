using System;
using Redux.Core;

namespace Redux.Box
{
    public class Store<TState, Action> : IReduxStore<TState, Action>
    {
        private readonly Func<TState, Action, TState> reducer;

        public Store(TState initial, Func<TState, Action, TState> reducer)
        {
            this.reducer = reducer;
            State = initial;
        }
        
        public TState State { get; private set; }

        public void Dispatch(Action a)
        {
            var existing = State;
            try
            {
                State = reducer(State, a);
            }
            catch (Exception)
            {
                State = existing;
                throw;
            }
        }
    }
}
