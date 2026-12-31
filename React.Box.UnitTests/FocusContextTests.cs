using NUnit.Framework;
using React.Box.ComponentContext;
using React.Box.EventResults;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using System;
using System.Linq;

namespace React.Box.UnitTests
{
    public class FocusContextTests
    {
        private readonly Guid first = Guid.NewGuid();
        private readonly Guid second = Guid.NewGuid();
        private IFocusContext focus;
        private MockUpdateContext updates;

        [SetUp]
        public void SetUp()
        {
            focus = FocusContext.Create();
            updates = new MockUpdateContext();
        }

        private static MouseButtonEvent Mouse(MouseButtonState state, MouseButton button = MouseButton.Primary) => new MouseButtonEvent(1, 2, button, state);

        private void Process(IEvent @event, IEventResult result) => ((IEventResultHandler)focus).ProcessEventResult(updates, @event, result);
        private void Press(IEventResult result) => Process(Mouse(MouseButtonState.Down), result);
        private void Focus(Guid id) => Press(new FocusChanged { To = id });

        private (Guid?, Guid?)[] Changes => updates.Events.Cast<FocusChangeEvent>().Select(e => (e.From, e.To)).ToArray();

        [Test]
        public void NothingIsFocusedAtFirst()
        {
            Assert.That(focus.IsFocused(first), Is.False);
        }

        [Test]
        public void APressFocusesWhoeverClaimsIt()
        {
            Focus(first);

            Assert.That(focus.IsFocused(first), Is.True);
            Assert.That(focus.IsFocused(second), Is.False);
            Assert.That(Changes, Is.EqualTo(new (Guid?, Guid?)[] { (null, first) }));
        }

        [Test]
        public void FocusMovesToTheLatestClaim()
        {
            Focus(first);
            Focus(second);

            Assert.That(focus.IsFocused(first), Is.False);
            Assert.That(focus.IsFocused(second), Is.True);
            Assert.That(Changes, Is.EqualTo(new (Guid?, Guid?)[] { (null, first), (first, second) }));
        }

        [Test]
        public void PressingTheFocusedElementAgainChangesNothing()
        {
            Focus(first);
            Focus(first);

            Assert.That(focus.IsFocused(first), Is.True);
            Assert.That(Changes, Has.Length.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APressNobodyClaimsBlurs(bool handled)
        {
            Focus(first);
            Press(handled ? new Handled() : null);

            Assert.That(focus.IsFocused(first), Is.False);
            Assert.That(Changes, Is.EqualTo(new (Guid?, Guid?)[] { (null, first), (first, null) }));
        }

        [Test]
        public void APressNobodyClaimsChangesNothingWhenNothingIsFocused()
        {
            Press(null);

            Assert.That(Changes, Is.Empty);
        }

        private static readonly IEvent[] otherEvents =
        {
            Mouse(MouseButtonState.Up),
            Mouse(MouseButtonState.Down, MouseButton.Secondary),
            new MouseMoveEvent { X = 1, Y = 2 },
            new KeyboardEvent("x", "x", true),
            new MockEvent()
        };

        [TestCaseSource(nameof(otherEvents))]
        public void OnlyAPrimaryPressMovesFocus(IEvent @event)
        {
            Focus(first);
            Process(@event, null);
            Process(@event, new FocusChanged { To = second });

            Assert.That(focus.IsFocused(first), Is.True);
            Assert.That(Changes, Has.Length.EqualTo(1));
        }
    }
}
