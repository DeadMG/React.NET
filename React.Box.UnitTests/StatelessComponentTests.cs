using NUnit.Framework;
using React.Core;
using React.Core.Mocks;
using System;
using System.Collections.Generic;
using static React.Core.Mocks.Rendering;

namespace React.Box.UnitTests
{
    public class StatelessComponentTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        public class Props
        {
            public MockElement Child { get; } = new MockElement(30, 40);
            public List<Component> Instances { get; } = new List<Component>();
            public List<IComponentContext> Contexts { get; } = new List<IComponentContext>();
        }

        public class Component : StatelessComponent<Props, Component>, IDisposable
        {
            public Component(Props initialProps)
            {
                this.InitialProps = initialProps;
            }

            public Props InitialProps { get; }

            public override IElement Render(Props props, IComponentContext context)
            {
                props.Instances.Add(this);
                props.Contexts.Add(context);
                return props.Child;
            }

            public void Dispose()
            {
            }
        }

        public class NoPropsComponent : StatelessComponent<NoPropsComponent>
        {
            public override IElement Render(EmptyProps props, IComponentContext context) => new MockElement(1, 2);
        }

        public class UnconstructibleComponent : StatelessComponent<Props, UnconstructibleComponent>
        {
            public override IElement Render(Props props, IComponentContext context) => props.Child;
        }

        [Test]
        public void RendersWithItsPropsAndContext()
        {
            var props = new Props();
            var context = Context();

            var state = Component.CreateElement(props).Update(null, context, bounds);

            Assert.That(props.Contexts, Is.EqualTo(new[] { context.Context }));
            Assert.That(props.Instances, Has.Count.EqualTo(1));
            Assert.That(props.Instances[0].InitialProps, Is.SameAs(props));
            Assert.That(props.Child.LastState.AvailableBounds, Is.SameAs(bounds));
            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
        }

        [Test]
        public void UpdatingReusesTheInstanceAndChildStateButUsesNewProps()
        {
            var first = new Props();
            var second = new Props();

            var state = Component.CreateElement(first).Update(null, Context(), bounds);
            Component.CreateElement(second).Update(state, Context(), bounds);

            Assert.That(second.Instances, Is.EqualTo(new[] { first.Instances[0] }));
            Assert.That(second.Child.LastState.Existing, Is.SameAs(first.Child.LastState));
        }

        [Test]
        public void PassesEventsAndRenderingToWhatItRendered()
        {
            var props = new Props();

            var state = Component.CreateElement(props).Update(null, Context(), bounds);
            state.FireEvents(new MockEvent());
            state.Render(new MockRenderer());

            Assert.That(props.Child.LastState.Events, Has.Count.EqualTo(1));
            Assert.That(props.Child.LastState.RenderedWith, Has.Count.EqualTo(1));
        }

        [Test]
        public void DisposableComponentsAreRegisteredOnEveryUpdate()
        {
            var props = new Props();
            var firstContext = Context();
            var secondContext = Context();

            var state = Component.CreateElement(props).Update(null, firstContext, bounds);
            Component.CreateElement(props).Update(state, secondContext, bounds);

            Assert.That(firstContext.Disposables, Is.EqualTo(new[] { props.Instances[0] }));
            Assert.That(secondContext.Disposables, Is.EqualTo(new[] { props.Instances[0] }));
        }

        [Test]
        public void ComponentsWithoutPropsCanUseADefaultConstructor()
        {
            AssertBounds(NoPropsComponent.CreateElement(new EmptyProps()).Update(null, Context(), bounds).BoundingBox, 10, 20, 1, 2);
        }

        [Test]
        public void ComponentsWithPropsNeedAConstructorThatTakesThem()
        {
            // The element creates its state by reflection, which wraps the exception.
            var exception = Assert.Catch(() => UnconstructibleComponent.CreateElement(new Props()).Update(null, Context(), bounds));

            Assert.That(exception?.GetBaseException(), Is.TypeOf<InvalidOperationException>());
        }
    }
}
