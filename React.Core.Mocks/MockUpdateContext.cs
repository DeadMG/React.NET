using System;
using System.Collections.Generic;

namespace React.Core.Mocks
{
    /// <summary>Holds queued updates until the test runs them.</summary>
    public class MockUpdateContext : IUpdateContext
    {
        private readonly Queue<Action> actions = new Queue<Action>();

        public int PendingActions => actions.Count;
        public List<IEvent> Events { get; } = new List<IEvent>();

        public void OnNextUpdate(Action a)
        {
            actions.Enqueue(a);
        }

        public void OnNextUpdate(IEvent cause)
        {
            Events.Add(cause);
        }

        public void RunPending()
        {
            while (actions.Count != 0) actions.Dequeue()();
        }
    }
}
