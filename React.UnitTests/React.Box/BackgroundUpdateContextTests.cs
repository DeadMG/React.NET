using NUnit.Framework;
using React.Box;
using React.Core;
using React.UnitTests.Fakes;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace React.UnitTests.ReactBox
{
    public class BackgroundUpdateContextTests
    {
        private static readonly TimeSpan timeout = TimeSpan.FromSeconds(10);
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        private class FrameRenderer : FakeRenderer
        {
            private readonly BlockingCollection<IElementState> frames = new BlockingCollection<IElementState>();

            public override void RenderFrame(IElementState root) => frames.Add(root);

            public FakeElementState NextFrame()
            {
                Assert.That(frames.TryTake(out var frame, timeout), Is.True, "No frame was rendered in time.");
                return (FakeElementState)frame;
            }

            public void AssertNoFrame()
            {
                Assert.That(frames.TryTake(out _, TimeSpan.FromMilliseconds(200)), Is.False, "An unexpected frame was rendered.");
            }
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
                return new FakeElementState(existing, renderContext, bounds, bounds);
            }
        }

        private readonly FrameRenderer renderer = new FrameRenderer();
        private readonly FakeComponentContext componentContext = new FakeComponentContext();

        private BackgroundUpdateContext Create(IElement root) => new BackgroundUpdateContext(root, renderer, componentContext, bounds);

        [Test]
        public void RendersTheFirstFrameImmediately()
        {
            var root = new FakeElement();

            var updater = Create(root);

            var frame = renderer.NextFrame();
            Assert.That(root.States, Is.EqualTo(new[] { frame }));
            Assert.That(frame.Existing, Is.Null);
            Assert.That(frame.AvailableBounds, Is.SameAs(bounds));
            Assert.That(frame.Context.Renderer, Is.SameAs(renderer));
            Assert.That(frame.Context.Context, Is.SameAs(componentContext));
            Assert.That(frame.Context.UpdateContext, Is.SameAs(updater));
        }

        [Test]
        public void AnActionRunsAndThenANewFrameIsRendered()
        {
            var updater = Create(new FakeElement());
            var first = renderer.NextFrame();

            var ran = false;
            updater.OnNextUpdate(() => ran = true);

            var second = renderer.NextFrame();
            Assert.That(ran, Is.True);
            Assert.That(second.Existing, Is.SameAs(first));
        }

        [Test]
        public void AnEventGoesToTheCurrentStateBeforeTheNextFrame()
        {
            var updater = Create(new FakeElement());
            var first = renderer.NextFrame();
            var @event = new FakeEvent();

            updater.OnNextUpdate(@event);

            var second = renderer.NextFrame();
            Assert.That(first.Events, Is.EqualTo(new[] { @event }));
            Assert.That(second.Events, Is.Empty);
        }

        [Test]
        public void UpdatesQueuedTogetherRunInOrderAndShareAFrame()
        {
            var updater = Create(new FakeElement());
            var first = renderer.NextFrame();
            var order = new List<int>();

            updater.OnNextUpdate(() =>
            {
                // Queued while an update is running, so these are picked up as one batch.
                foreach (var i in Enumerable.Range(0, 5)) updater.OnNextUpdate(() => order.Add(i));
            });

            var second = renderer.NextFrame();
            Assert.That(order, Is.EqualTo(Enumerable.Range(0, 5)));
            Assert.That(second.Existing, Is.SameAs(first));
        }

        [Test]
        public void NoUpdatesAreLostWhenQueuedFromManyThreads()
        {
            var updater = Create(new FakeElement());
            var count = 0;
            using var finished = new ManualResetEventSlim();

            var threads = Enumerable.Range(0, 8).Select(_ => new Thread(() =>
            {
                // Updates never overlap, so the count needs no lock.
                for (var i = 0; i < 1000; ++i) updater.OnNextUpdate(() => { if (++count == 8000) finished.Set(); });
            })).ToList();
            threads.ForEach(t => t.Start());

            Assert.That(finished.Wait(timeout), Is.True);
        }

        [Test]
        public void DisposablesAreDisposedOnceTheyAreNoLongerUsed()
        {
            var kept = new Disposable();
            var dropped = new Disposable();
            var added = new Disposable();
            var updater = Create(new DisposableElement(new[] { kept, dropped }, new[] { kept, added }));
            renderer.NextFrame();

            updater.OnNextUpdate(() => { });
            renderer.NextFrame();

            Assert.That(dropped.Disposals, Is.EqualTo(1));
            Assert.That(kept.Disposals, Is.EqualTo(0));
            Assert.That(added.Disposals, Is.EqualTo(0));
        }

        [Test]
        public void EnsureRenderedOneFrameOnlyRendersOnce()
        {
            var updater = Create(new FakeElement());
            renderer.NextFrame();

            updater.EnsureRenderedOneFrame();
            renderer.NextFrame();

            updater.EnsureRenderedOneFrame();
            renderer.AssertNoFrame();
        }

        [Test, Ignore("Known bug: events in one batch all see the props of the last frame, so only the last key is kept.")]
        public void KeysTypedBetweenFramesAreAllKept()
        {
            var text = new TextState(new List<TextPiece> { new TextPiece("", true) });
            var root = new TextBoxRoot(() => text, newText => text = newText);
            var updater = Create(root);
            renderer.NextFrame();

            updater.OnNextUpdate(() =>
            {
                updater.OnNextUpdate(new KeyboardEvent("x", "x", true));
                updater.OnNextUpdate(new KeyboardEvent("y", "y", true));
            });
            renderer.NextFrame();

            Assert.That(string.Concat(text.TextPieces.Select(p => p.Text)), Is.EqualTo("xy"));
        }

        private class TextBoxRoot : IElement
        {
            private readonly Func<TextState> getText;
            private readonly Action<TextState> setText;
            private IElementState textBox;

            public TextBoxRoot(Func<TextState> getText, Action<TextState> setText)
            {
                this.getText = getText;
                this.setText = setText;
            }

            public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds)
            {
                textBox = ControlledTextBox.CreateElement(new ControlledTextBoxProps(getText(), setText)).Update(textBox, renderContext, bounds);
                return new FakeElementState(existing, renderContext, bounds, bounds) { OnEvent = e => textBox.FireEvents(new[] { e }) };
            }
        }
    }
}
