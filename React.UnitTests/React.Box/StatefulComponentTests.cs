using NUnit.Framework;
using React.Box;
using React.Core;
using React.UnitTests.Fakes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static React.UnitTests.Fakes.Rendering;

namespace React.UnitTests.ReactBox
{
    public class StatefulComponentTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        public class Props
        {
            public FakeElement Child { get; } = new FakeElement(30, 40);
            public List<Component> Instances { get; } = new List<Component>();
            public List<string> States { get; } = new List<string>();
        }

        public class Component : StatefulComponent<Props, string, Component>, IDisposable
        {
            public Component(Props props)
                : base("initial")
            {
            }

            public override IElement Render(Props props, string state, IComponentContext context)
            {
                props.Instances.Add(this);
                props.States.Add(state);
                return props.Child;
            }

            public void Dispose()
            {
            }
        }

        public class NoPropsComponent : StatefulComponent<int, NoPropsComponent>
        {
            public NoPropsComponent()
                : base(5)
            {
            }

            public override IElement Render(EmptyProps props, int state, IComponentContext context) => new FakeElement(state, state);
        }

        private readonly Props props = new Props();
        private readonly FakeUpdateContext updates = new FakeUpdateContext();

        private IElementState Update(IElementState existing) => Component.CreateElement(props).Update(existing, Context(updateContext: updates), bounds);

        [Test]
        public void FirstRenderUsesTheInitialState()
        {
            var state = Update(null);

            Assert.That(props.States, Is.EqualTo(new[] { "initial" }));
            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
        }

        [Test]
        public void SetStateIsAppliedByTheNextUpdate()
        {
            var state = Update(null);

            var task = props.Instances[0].SetState("changed");
            Assert.That(task.IsCompleted, Is.False);

            updates.RunPending();
            Assert.That(task.IsCompletedSuccessfully, Is.True);

            Update(state);
            Assert.That(props.States, Is.EqualTo(new[] { "initial", "changed" }));
        }

        [Test]
        public void UpdatingReusesTheInstanceAndChildState()
        {
            Update(Update(null));

            Assert.That(props.Instances[1], Is.SameAs(props.Instances[0]));
            Assert.That(props.Child.States[1].Existing, Is.SameAs(props.Child.States[0]));
        }

        [Test]
        public void SeparateElementsHaveSeparateState()
        {
            Update(null);
            var second = Update(null);

            _ = props.Instances[0].SetState("changed");
            updates.RunPending();
            Update(second);

            Assert.That(props.Instances[1], Is.Not.SameAs(props.Instances[0]));
            Assert.That(props.States[2], Is.EqualTo("initial"));
        }

        [Test]
        public async Task WithStateSeesEarlierStateChanges()
        {
            Update(null);

            _ = props.Instances[0].SetState("changed");
            var length = props.Instances[0].WithState(s => s.Length);
            string seen = null;
            var action = props.Instances[0].WithState(s => { seen = s; });
            Assert.That(length.IsCompleted, Is.False);
            updates.RunPending();

            Assert.That(await length, Is.EqualTo("changed".Length));
            await action;
            Assert.That(seen, Is.EqualTo("changed"));
        }

        [Test]
        public void WithStateReportsExceptionsThroughItsTask()
        {
            Update(null);

            var task = props.Instances[0].WithState(new Func<string, int>(s => throw new FormatException()));
            updates.RunPending();

            Assert.That(() => task, Throws.TypeOf<FormatException>());
        }

        [Test]
        public void StateChangesGoToTheLatestUpdateContext()
        {
            var latest = new FakeUpdateContext();
            var state = Update(null);
            Component.CreateElement(props).Update(state, Context(updateContext: latest), bounds);

            _ = props.Instances[0].SetState("changed");

            Assert.That(updates.PendingActions, Is.EqualTo(0));
            Assert.That(latest.PendingActions, Is.EqualTo(1));
        }

        [Test]
        public void PassesEventsAndRenderingToWhatItRendered()
        {
            var state = Update(null);
            state.FireEvents(new[] { new FakeEvent() });
            state.Render(new FakeRenderer());

            Assert.That(props.Child.LastState.Events, Has.Count.EqualTo(1));
            Assert.That(props.Child.LastState.RenderedWith, Has.Count.EqualTo(1));
        }

        [Test]
        public void DisposableComponentsAreRegisteredOnEveryUpdate()
        {
            var firstContext = Context(updateContext: updates);
            var secondContext = Context(updateContext: updates);

            var state = Component.CreateElement(props).Update(null, firstContext, bounds);
            Component.CreateElement(props).Update(state, secondContext, bounds);

            Assert.That(firstContext.Disposables, Is.EqualTo(new[] { props.Instances[0] }));
            Assert.That(secondContext.Disposables, Is.EqualTo(new[] { props.Instances[0] }));
        }

        [Test]
        public void ComponentsWithoutPropsCanUseADefaultConstructor()
        {
            AssertBounds(NoPropsComponent.CreateElement(null).Update(null, Context(), bounds).BoundingBox, 10, 20, 5, 5);
        }
    }
}
