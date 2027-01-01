using NUnit.Framework;
using React.Box.ComponentContext;
using React.Box.Elements;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace React.Box.UnitTests
{
    public class QueuedUpdateContextTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        private class FrameRenderer : MockRenderer
        {
            public List<IElementState> Frames { get; } = new List<IElementState>();
            public MockElementState LastFrame => (MockElementState)Frames[Frames.Count - 1];

            public override void RenderFrame(IElementState root) => Frames.Add(root);
        }

        private class Disposable : IDisposable
        {
            private int disposals;
            public int Disposals => Volatile.Read(ref disposals);
            public void Dispose() => Interlocked.Increment(ref disposals);
        }

        /// <summary>Registers the next set of disposables each time it is updated.</summary>
        private class DisposableElement : IElement
        {
            private readonly Queue<IDisposable[]> disposables;

            public DisposableElement(params IDisposable[][] disposables)
            {
                this.disposables = new Queue<IDisposable[]>(disposables);
            }

            public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
            {
                foreach (var disposable in disposables.Dequeue()) renderContext.Disposables.Add(disposable);
                return new MockElementState(existing, renderContext, bounds, bounds);
            }
        }

        private readonly FrameRenderer renderer = new FrameRenderer();
        private readonly MockComponentContext componentContext = new MockComponentContext();

        private QueuedUpdateContext Create(IElement root) => new QueuedUpdateContext(root, renderer, componentContext, bounds);

        /// <summary>The tree is only updated when something is queued.</summary>
        private static Task UpdateAndRender(QueuedUpdateContext updater, Bounds bounds)
        {
            updater.OnNextUpdate(() => { });
            return updater.RenderFrame(bounds);
        }

        [Test]
        public void RendersTheFirstFrameImmediately()
        {
            var root = new MockElement();

            Create(root);

            var frame = renderer.LastFrame;
            Assert.That(renderer.Frames, Is.EqualTo(root.States));
            Assert.That(frame.Existing, Is.Null);
            Assert.That(frame.AvailableBounds, Is.SameAs(bounds));
            Assert.That(frame.Context.Renderer, Is.SameAs(renderer));
            Assert.That(frame.Context.Context, Is.SameAs(componentContext));
        }

        [Test]
        public async Task UpdatesQueuedByElementsRunInTheNextFrame()
        {
            var updater = Create(new MockElement());
            var first = renderer.LastFrame;
            var @event = new MockEvent();
            var ran = false;

            first.Context.UpdateContext.OnNextUpdate(() => ran = true);
            first.Context.UpdateContext.OnNextUpdate(@event);
            Assert.That(ran, Is.False);

            await updater.RenderFrame(bounds);

            Assert.That(ran, Is.True);
            Assert.That(((MockElementState)renderer.LastFrame.Existing).Events, Is.EqualTo(new[] { @event }));
        }

        [Test]
        public async Task QueuedUpdatesWaitForTheNextFrame()
        {
            var root = new MockElement();
            var updater = Create(root);
            var first = renderer.LastFrame;
            var ran = false;

            updater.OnNextUpdate(() => ran = true);
            updater.OnNextUpdate(new MockEvent());

            Assert.That(ran, Is.False);
            Assert.That(first.Events, Is.Empty);
            Assert.That(renderer.Frames, Has.Count.EqualTo(1));

            await updater.RenderFrame(bounds);

            Assert.That(ran, Is.True);
            Assert.That(root.States.Sum(s => s.Events.Count), Is.EqualTo(1));
            Assert.That(renderer.Frames, Has.Count.EqualTo(2));
            Assert.That(renderer.LastFrame, Is.SameAs(root.LastState));
            Assert.That(renderer.LastFrame.Events, Is.Empty);
        }

        [Test]
        public async Task TheTreeIsUpdatedAfterEachEventButRenderedOnce()
        {
            var root = new MockElement();
            var updater = Create(root);
            var events = new[] { new MockEvent(), new MockEvent(), new MockEvent() };

            foreach (var @event in events) updater.OnNextUpdate(@event);
            await updater.RenderFrame(bounds);

            Assert.That(root.States.Select(s => s.Events), Is.EqualTo(new[] { new[] { events[0] }, new[] { events[1] }, new[] { events[2] }, new MockEvent[0] }));
            Assert.That(root.States.Skip(1).Select(s => s.Existing), Is.EqualTo(root.States.Take(3)));
            Assert.That(renderer.Frames, Is.EqualTo(new[] { root.States[0], root.States[3] }));
        }

        private class MockResult : IEventResult
        {
        }

        private class ResultHandler : IEventResultHandler
        {
            public Action<IUpdateContext, IEvent, IEventResult> OnResult { get; set; }

            public void ProcessEventResult(IUpdateContext updateContext, IEvent @event, IEventResult result) => OnResult(updateContext, @event, result);
        }

        [Test]
        public async Task ResultHandlersAreGivenEachEventAndItsResult()
        {
            var results = new List<(IEvent, IEventResult)>();
            var handler = new ResultHandler { OnResult = (_, @event, result) => results.Add((@event, result)) };
            var updater = new QueuedUpdateContext(new MockElement(), renderer, new TypedComponentContext().Add(handler), bounds);
            var handled = new MockEvent();
            var ignored = new MockEvent();
            var expected = new MockResult();
            renderer.LastFrame.OnEvent = _ => expected;

            updater.OnNextUpdate(handled);
            updater.OnNextUpdate(() => { });
            updater.OnNextUpdate(ignored);
            await updater.RenderFrame(bounds);

            Assert.That(results, Is.EqualTo(new (IEvent, IEventResult)[] { (handled, expected), (ignored, null) }));
        }

        private class Targetter : IEventTargetter
        {
            public Func<IEvent, IEvent> OnTarget { get; set; }

            public IEvent Target(IEvent @event) => OnTarget(@event);
        }

        [Test]
        public async Task EventsAreTargettedJustBeforeTheyAreFired()
        {
            var root = new MockElement();
            var (first, second) = (new MockEvent(), new MockEvent());
            var (firstTargetted, secondTargetted) = (new MockEvent(), new MockEvent());
            var results = new List<IEvent>();
            var targetter = new Targetter
            {
                OnTarget = @event =>
                {
                    if (@event == first) return firstTargetted;
                    Assert.That(root.States[0].Events, Is.EqualTo(new[] { firstTargetted }));
                    return secondTargetted;
                }
            };
            var handler = new ResultHandler { OnResult = (_, @event, _) => results.Add(@event) };
            var updater = new QueuedUpdateContext(root, renderer, new TypedComponentContext().Add(targetter).Add(handler), bounds);

            updater.OnNextUpdate(first);
            updater.OnNextUpdate(second);
            await updater.RenderFrame(bounds);

            Assert.That(root.States[1].Events, Is.EqualTo(new[] { secondTargetted }));
            Assert.That(results, Is.EqualTo(new[] { firstTargetted, secondTargetted }));
        }

        [Test]
        public async Task UpdatesQueuedByResultHandlersRunBeforeTheNextInput()
        {
            var order = new List<string>();
            var root = new MockElement();
            var input = new MockEvent();
            var followUp = new MockEvent();
            var handler = new ResultHandler
            {
                OnResult = (updates, @event, _) =>
                {
                    order.Add(@event == input ? "input" : "follow-up event");
                    if (@event != input) return;
                    updates.OnNextUpdate(followUp);
                    updates.OnNextUpdate(() => order.Add("follow-up action"));
                }
            };
            var updater = new QueuedUpdateContext(root, renderer, new TypedComponentContext().Add(handler), bounds);

            updater.OnNextUpdate(input);
            updater.OnNextUpdate(() => order.Add("next input"));
            await updater.RenderFrame(bounds);

            Assert.That(order, Is.EqualTo(new[] { "input", "follow-up event", "follow-up action", "next input" }));
            Assert.That(root.States[0].Events, Is.EqualTo(new[] { input }));
            Assert.That(root.States[1].Events, Is.EqualTo(new[] { followUp }));
        }

        /// <summary>Runs an action whenever it is updated.</summary>
        private class ActingElement : IElement
        {
            public Action<IUpdateContext> OnUpdate { get; set; }

            public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
            {
                OnUpdate?.Invoke(renderContext.UpdateContext);
                return new MockElementState(existing, renderContext, bounds, bounds);
            }
        }

        [Test]
        public async Task ElementsCannotQueueUpdatesWhileRendering()
        {
            var root = new ActingElement();
            var updater = Create(root);

            root.OnUpdate = updates => updates.OnNextUpdate(() => { });
            await Assert.ThrowsAsync<InvalidOperationException>(() => UpdateAndRender(updater, bounds));
            root.OnUpdate = updates => updates.OnNextUpdate(new MockEvent());
            await Assert.ThrowsAsync<InvalidOperationException>(() => UpdateAndRender(updater, bounds));

            // Failing doesn't stop later frames from working.
            root.OnUpdate = null;
            await UpdateAndRender(updater, bounds);
            Assert.That(renderer.Frames, Has.Count.EqualTo(2));
            Assert.DoesNotThrow(() => renderer.LastFrame.Context.UpdateContext.OnNextUpdate(() => { }));
        }

        [Test]
        public async Task ActionsRunInOrderAndShareAFrame()
        {
            var updater = Create(new MockElement());
            var order = new List<int>();

            foreach (var i in Enumerable.Range(0, 5)) updater.OnNextUpdate(() => order.Add(i));
            await updater.RenderFrame(bounds);

            Assert.That(order, Is.EqualTo(Enumerable.Range(0, 5)));
            Assert.That(renderer.Frames, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task EachFrameIsLaidOutInTheBoundsItIsGiven()
        {
            var updater = Create(new MockElement());
            var resized = new Bounds(0, 0, 300, 400);

            await UpdateAndRender(updater, resized);

            Assert.That(renderer.LastFrame.AvailableBounds, Is.SameAs(resized));
        }

        [Test]
        public async Task NoUpdatesAreLostWhenQueuedFromManyThreads()
        {
            var updater = Create(new MockElement());
            var count = 0;

            var threads = Enumerable.Range(0, 8).Select(_ => new Thread(() =>
            {
                // Updates never overlap, so the count needs no lock.
                for (var i = 0; i < 1000; ++i) updater.OnNextUpdate(() => ++count);
            })).ToList();
            threads.ForEach(t => t.Start());
            while (threads.Any(t => t.IsAlive)) await updater.RenderFrame(bounds);
            await updater.RenderFrame(bounds);

            Assert.That(count, Is.EqualTo(8000));
        }

        [Test]
        public async Task DisposablesAreDisposedOnceTheyAreNoLongerUsed()
        {
            var kept = new Disposable();
            var dropped = new Disposable();
            var added = new Disposable();
            var updater = Create(new DisposableElement(new[] { kept, dropped }, new[] { kept, added }));

            await UpdateAndRender(updater, bounds);

            Assert.That(dropped.Disposals, Is.EqualTo(1));
            Assert.That(kept.Disposals, Is.EqualTo(0));
            Assert.That(added.Disposals, Is.EqualTo(0));
        }

        /// <summary>Keeps the text outside the component, where a change is visible straight away.</summary>
        public class TextHolder
        {
            public TextState Text { get; set; }
        }

        public class HeldTextBox : StatelessComponent<HeldTextBox>
        {
            public override IElement Render(EmptyProps props, IComponentContext context)
            {
                var holder = context.Get<TextHolder>();
                return ControlledTextBox.CreateElement(new ControlledTextBoxProps(holder.Text, text => holder.Text = text));
            }
        }

        /// <summary>Renders a text box, with one frame for each set of events.</summary>
        private async Task<TextState> TextAfter(string text, params IEvent[][] frames)
        {
            var holder = new TextHolder { Text = new TextState(new List<TextPiece> { new TextPiece(text, false) }, null) };
            var context = new TypedComponentContext().Add(holder).Add(FocusContext.Create());
            var updater = new QueuedUpdateContext(HeldTextBox.CreateElement(null), renderer, context, bounds);

            foreach (var events in frames)
            {
                foreach (var @event in events) updater.OnNextUpdate(@event);
                await updater.RenderFrame(bounds);
            }
            return holder.Text;
        }

        private static MouseButtonEvent Click(MouseButtonState state) => new MouseButtonEvent(bounds.X + 2 * MockRenderer.CharacterWidth, bounds.Y + 5, MouseButton.Primary, state);
        private static MouseButtonEvent Press => Click(MouseButtonState.Down);
        private static MouseButtonEvent Release => Click(MouseButtonState.Up);

        private static string Text(TextState state) => string.Concat(state.TextPieces.Select(p => p.Text));

        [Test]
        public async Task KeysTypedInOneFrameAreAllKept()
        {
            var text = await TextAfter("test", new IEvent[] { Press, Release }, new[] { new KeyboardEvent("x", "x", true), new KeyboardEvent("y", "y", true) });

            Assert.That(Text(text), Is.EqualTo("texyst"));
        }

        [Test]
        public async Task KeysTypedInConsecutiveFramesAreAllKept()
        {
            var text = await TextAfter("test", new IEvent[] { Press, Release }, new[] { new KeyboardEvent("x", "x", true) }, new[] { new KeyboardEvent("y", "y", true) });

            Assert.That(Text(text), Is.EqualTo("texyst"));
        }

        [Test]
        public async Task AMouseReleaseInTheFrameAfterThePressEndsTheDrag()
        {
            var text = await TextAfter("test", new[] { Press }, new[] { Release });

            Assert.That(text.SelectionStartIndex, Is.Null);
            Assert.That(text.TextPieces.Select(p => (p.Text, p.Selected)), Is.EqualTo(new[] { ("te", false), ("", true), ("st", false) }));
        }
    }
}
