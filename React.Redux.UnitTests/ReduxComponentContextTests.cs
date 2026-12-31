using NUnit.Framework;
using React.Box;
using React.Box.ComponentContext;
using React.Core;
using React.Core.Mocks;
using Redux.Core;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace React.Redux.UnitTests
{
    public class ReduxComponentContextTests
    {
        /// <summary>A store whose state is the last action.</summary>
        private class MockStore : IReduxStore<string, string>
        {
            public string State { get; private set; } = "initial";

            public void Dispatch(string action) => State = action;
        }

        private readonly MockStore store = new MockStore();

        [Test]
        public void AlwaysGivesTheCurrentStoreState()
        {
            var context = ReduxComponentContext.For(store);
            Assert.That(context.State, Is.EqualTo("initial"));

            store.Dispatch("changed");
            Assert.That(context.State, Is.EqualTo("changed"));
        }

        [Test]
        public void DispatchReachesTheStore()
        {
            ReduxComponentContext.For(store).Dispatch("changed");

            Assert.That(store.State, Is.EqualTo("changed"));
        }

        public class Component : StatelessComponent<List<string>, Component>
        {
            public Component(List<string> props)
            {
            }

            public override IElement Render(List<string> props, IComponentContext context)
            {
                props.Add(context.Get<IReduxComponentContext<string, string>>().State);
                return new MockElement();
            }
        }

        [Test]
        public async Task ComponentsRenderEachUpdateWithTheCurrentStoreState()
        {
            var bounds = new Bounds(0, 0, 100, 200);
            var rendered = new List<string>();
            var context = new TypedComponentContext().Add(ReduxComponentContext.For(store));
            var updater = new QueuedUpdateContext(Component.CreateElement(rendered), new MockRenderer(), context, bounds);

            store.Dispatch("changed");
            // The tree is only updated when something is queued.
            updater.OnNextUpdate(() => { });
            await updater.RenderFrame(bounds);

            Assert.That(rendered, Is.EqualTo(new[] { "initial", "changed" }));
        }
    }
}
