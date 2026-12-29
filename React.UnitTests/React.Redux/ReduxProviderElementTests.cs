using NUnit.Framework;
using React.Box;
using React.Core;
using React.Redux;
using React.UnitTests.Fakes;
using Redux.Box;
using System;
using System.Collections.Generic;
using static React.UnitTests.Fakes.Rendering;

namespace React.UnitTests.ReactRedux
{
    public class ReduxProviderElementTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        private readonly Store<string, string> store = new Store<string, string>("initial", (state, action) => action);
        private readonly FakeElement child = new FakeElement(30, 40);

        private IElementState Update(IElementState existing) => new ReduxProviderElement<string, string>(store, child).Update(existing, Context(), bounds);
        private IReduxComponentContext<string, string> ReduxContext => (IReduxComponentContext<string, string>)child.LastState.Context.Context;

        [Test]
        public void GivesItsChildTheStoreState()
        {
            Update(null);

            Assert.That(ReduxContext.State, Is.EqualTo("initial"));
        }

        [Test]
        public void DispatchingFromAChildReachesTheStore()
        {
            Update(null);

            ReduxContext.Dispatch("changed");

            Assert.That(store.State, Is.EqualTo("changed"));
        }

        [Test]
        public void ChildrenSeeANewStateOnlyOnceItsChangeEventArrives()
        {
            var state = Update(null);
            store.Dispatch("changed");

            state = Update(state);
            Assert.That(ReduxContext.State, Is.EqualTo("initial"));

            state.FireEvents(new[] { new ChangeEvent<string>("initial", "changed") });
            Assert.That(ReduxContext.State, Is.EqualTo("changed"));

            Update(state);
            Assert.That(ReduxContext.State, Is.EqualTo("changed"));
        }

        [Test]
        public void ChildrenAlreadySeeTheNewStateWhenTheChangeEventReachesThem()
        {
            var state = Update(null);
            string seen = null;
            child.LastState.OnEvent = _ => seen = ReduxContext.State;

            state.FireEvents(new[] { new ChangeEvent<string>("initial", "changed") });

            Assert.That(seen, Is.EqualTo("changed"));
        }

        [Test]
        public void TheRestOfTheRenderContextIsPassedOn()
        {
            var context = Context();

            new ReduxProviderElement<string, string>(store, child).Update(null, context, bounds);

            Assert.That(child.LastState.Context.Renderer, Is.SameAs(context.Renderer));
            Assert.That(child.LastState.Context.UpdateContext, Is.SameAs(context.UpdateContext));
            Assert.That(child.LastState.Context.Disposables, Is.SameAs(context.Disposables));
        }

        [Test]
        public void PassesLayoutStateEventsAndRenderingToItsChild()
        {
            var state = Update(Update(null));
            var @event = new FakeEvent();
            state.FireEvents(new[] { @event });
            state.Render(new FakeRenderer());

            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
            Assert.That(child.LastState.Existing, Is.SameAs(child.States[0]));
            Assert.That(child.LastState.Events, Is.EqualTo(new[] { @event }));
            Assert.That(child.LastState.RenderedWith, Has.Count.EqualTo(1));
        }

        public class Component : ReduxComponent<string, string, List<string>, Component>
        {
            public Component(List<string> props)
            {
            }

            public override IElement Render(List<string> props, IReduxComponentContext<string, string> redux)
            {
                props.Add(redux.State);
                return new FakeElement();
            }
        }

        [Test]
        public void ReduxComponentsRenderWithTheStoreState()
        {
            var rendered = new List<string>();

            new ReduxProviderElement<string, string>(store, Component.CreateElement(rendered)).Update(null, Context(), bounds);

            Assert.That(rendered, Is.EqualTo(new[] { "initial" }));
        }

        [Test]
        public void ReduxComponentsNeedAProvider()
        {
            // The element creates its state by reflection, which wraps the exception.
            var exception = Assert.Catch(() => Component.CreateElement(new List<string>()).Update(null, Context(), bounds));

            Assert.That(exception.GetBaseException(), Is.TypeOf<InvalidOperationException>());
        }
    }
}
