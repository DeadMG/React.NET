using Redux.Core;
using System;

namespace Redux.Box.UnitTests
{
    /// <summary>Runs the given function for each action, and records the store it was given.</summary>
    public class MockMiddleware : IMiddleware<string, string>
    {
        private readonly Action<Action<string>, string> dispatch;

        public MockMiddleware(Action<Action<string>, string> dispatch)
        {
            this.dispatch = dispatch;
        }

        public IReduxStore<string, string>? Store { get; private set; }

        public void Dispatch(Action<string> next, string action, IReduxStore<string, string> root)
        {
            Store = root;
            dispatch(next, action);
        }
    }
}
