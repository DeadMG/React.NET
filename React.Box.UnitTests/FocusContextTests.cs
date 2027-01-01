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
        private readonly ElementPath first = Path(Guid.NewGuid());
        private readonly ElementPath second = Path(Guid.NewGuid());
        private IFocusContext focus;
        private MockUpdateContext updates;

        [SetUp]
        public void SetUp()
        {
            focus = FocusContext.Create();
            updates = new MockUpdateContext();
        }

        private static MouseButtonEvent Mouse(MouseButtonState state, MouseButton button = MouseButton.Primary) => new MouseButtonEvent(1, 2, button, state);

        private static ElementPath Path(Guid id) => new ElementPath(new[] { "0", id.ToString() });

        private void Process(IEvent @event, IEventResult result) => ((IEventResultHandler)focus).ProcessEventResult(updates, @event, result);
        private void Press(IEventResult result) => Process(Mouse(MouseButtonState.Down), result);
        private void Focus(ElementPath id) => Press(new FocusChanged { To = id });

        private (ElementPath, ElementPath)[] Changes => updates.Events.Cast<FocusChangeEvent>().Select(e => (e.From, e.To)).ToArray();

        [Test]
        public void NothingIsFocusedAtFirst()
        {
            Assert.That(focus.Focused, Is.Null);
        }

        [Test]
        public void APressFocusesWhoeverClaimsIt()
        {
            Focus(first);

            Assert.That(focus.IsFocused(first), Is.True);
            Assert.That(focus.IsFocused(second), Is.False);
            Assert.That(Changes, Is.EqualTo(new (ElementPath, ElementPath)[] { (null, Path(first)) }));
        }

        [Test]
        public void FocusMovesToTheLatestClaim()
        {
            Focus(first);
            Focus(second);

            Assert.That(focus.IsFocused(first), Is.False);
            Assert.That(focus.IsFocused(second), Is.True);
            Assert.That(Changes, Is.EqualTo(new (ElementPath, ElementPath)[] { (null, Path(first)), (Path(first), Path(second)) }));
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
            Assert.That(Changes, Is.EqualTo(new (ElementPath, ElementPath)[] { (null, Path(first)), (Path(first), null) }));
        }

        [Test]
        public void APressNobodyClaimsChangesNothingWhenNothingIsFocused()
        {
            Press(null);

            Assert.That(Changes, Is.Empty);
        }

        [Test]
        public void KeysAreForWhateverIsFocused()
        {
            var key = new KeyboardEvent("x", "y", true);
            KeyboardEvent Target() => (KeyboardEvent)((IEventTargetter)focus).Target(key);

            Assert.That(Target().Target, Is.Null);

            Focus(first);
            Assert.That(Target().Target, Is.EqualTo(Path(first)));
            Assert.That((Target().KeyName, Target().TextValue, Target().WasUp), Is.EqualTo(("x", "y", true)));

            Press(null);
            Assert.That(Target().Target, Is.Null);
        }

        [Test]
        public void OtherEventsAreLeftAlone()
        {
            var @event = Mouse(MouseButtonState.Down);

            Assert.That(((IEventTargetter)focus).Target(@event), Is.SameAs(@event));
        }

        private static readonly IEvent[] otherEvents =
        {
            Mouse(MouseButtonState.Up),
            Mouse(MouseButtonState.Down, MouseButton.Secondary),
            new MouseMoveEvent { FromX = 0, FromY = 0, ToX = 1, ToY = 2 },
            new KeyboardEvent("x", "x", true),
            new MockEvent()
        };

        [TestCaseSource(nameof(otherEvents))]
        public void OnlyAPrimaryPressMovesFocus(IEvent @event)
        {
            Focus(first);
            Process(@event, null);
            Process(@event, new FocusChanged { To = Path(second) });

            Assert.That(focus.IsFocused(first), Is.True);
            Assert.That(Changes, Has.Length.EqualTo(1));
        }
    }
}
