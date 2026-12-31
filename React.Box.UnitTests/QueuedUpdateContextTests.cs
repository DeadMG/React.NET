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

            public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds)
            {
                foreach (var disposable in disposables.Dequeue()) renderContext.Disposables.Add(disposable);
                return new MockElementState(existing, renderContext, bounds, bounds);
            }
        }

        private readonly FrameRenderer renderer = new FrameRenderer();
        private readonly MockComponentContext componentContext = new MockComponentContext();

        private QueuedUpdateContext Create(IElement root) => new QueuedUpdateContext(root, renderer, componentContext, bounds);

        [Test]
        public void RendersTheFirstFrameImmediately()
        {
            var root = new MockElement();

            var updater = Create(root);

            var frame = renderer.LastFrame;
            Assert.That(renderer.Frames, Is.EqualTo(root.States));
            Assert.That(frame.Existing, Is.Null);
            Assert.That(frame.AvailableBounds, Is.SameAs(bounds));
            Assert.That(frame.Context.Renderer, Is.SameAs(renderer));
            Assert.That(frame.Context.Context, Is.SameAs(componentContext));
            Assert.That(frame.Context.UpdateContext, Is.SameAs(updater));
        }

        [Test]
        public async Task QueuedUpdatesWaitForTheNextFrame()
        {
            var updater = Create(new MockElement());
            var first = renderer.LastFrame;
            var ran = false;

            updater.OnNextUpdate(() => ran = true);
            updater.OnNextUpdate(new MockEvent());

            Assert.That(ran, Is.False);
            Assert.That(first.Events, Is.Empty);
            Assert.That(renderer.Frames, Has.Count.EqualTo(1));

            await updater.RenderFrame(bounds);

            Assert.That(ran, Is.True);
            Assert.That(first.Events, Has.Count.EqualTo(1));
            Assert.That(renderer.Frames, Has.Count.EqualTo(2));
            Assert.That(renderer.LastFrame.Existing, Is.SameAs(first));
            Assert.That(renderer.LastFrame.Events, Is.Empty);
        }

        [Test]
        public async Task EventsInOneFrameAreFiredTogetherInOrder()
        {
            var updater = Create(new MockElement());
            var firedEvents = new List<IEvent>();
            renderer.LastFrame.OnEvent = (@event) =>
            {
                firedEvents.Add(@event);
                return null;
            };

            var events = new[] { new MockEvent(), new MockEvent(), new MockEvent() };

            foreach (var @event in events) updater.OnNextUpdate(@event);
            await updater.RenderFrame(bounds);

            Assert.That(firedEvents, Is.EqualTo(events));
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

            await updater.RenderFrame(resized);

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

            await updater.RenderFrame(bounds);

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
            var holder = new TextHolder { Text = new TextState(new List<TextPiece> { new TextPiece(text, false), new TextPiece("", true) }, null) };
            var updater = new QueuedUpdateContext(HeldTextBox.CreateElement(null), renderer, new TypedComponentContext().Add(holder), bounds);

            foreach (var events in frames)
            {
                foreach (var @event in events) updater.OnNextUpdate(@event);
                await updater.RenderFrame(bounds);
            }
            return holder.Text;
        }

        private static string Text(TextState state) => string.Concat(state.TextPieces.Select(p => p.Text));

        [Test]
        public async Task KeysTypedInOneFrameAreAllKept()
        {
            var text = await TextAfter("", new[] { new[] { new KeyboardEvent("x", "x", true), new KeyboardEvent("y", "y", true) } });

            Assert.That(Text(text), Is.EqualTo("xy"));
        }

        [Test]
        public async Task KeysTypedInConsecutiveFramesAreAllKept()
        {
            var text = await TextAfter("", new[] { new KeyboardEvent("x", "x", true) }, new[] { new KeyboardEvent("y", "y", true) });

            Assert.That(Text(text), Is.EqualTo("xy"));
        }

        [Test]
        public async Task AMouseReleaseInTheFrameAfterThePressEndsTheDrag()
        {
            var x = bounds.X + 2 * MockRenderer.CharacterWidth;
            var y = bounds.Y + 5;

            var text = await TextAfter("test",
                new[] { new MouseButtonEvent(x, y, MouseButton.Primary, MouseButtonState.Down) },
                new[] { new MouseButtonEvent(x, y, MouseButton.Primary, MouseButtonState.Up) });

            Assert.That(text.SelectionStartIndex, Is.Null);
            Assert.That(text.TextPieces.Select(p => (p.Text, p.Selected)), Is.EqualTo(new[] { ("te", false), ("", true), ("st", false) }));
        }
    }
}
