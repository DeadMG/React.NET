using NUnit.Framework;
using React.Box.ComponentContext;
using React.Box.Elements;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Box.UnitTests
{
    /// <summary>
    /// Two text boxes, "aaaa" above "bbbb", with an element below them that ignores every event.
    /// Contents are written with the selection in brackets, so "aa[]aa" has the caret in the middle.
    /// </summary>
    public class TextBoxFocusTests
    {
        private static readonly Bounds bounds = new Bounds(0, 0, 1000, 1000);
        private const int FirstBox = 5;
        private const int SecondBox = MockRenderer.LineHeight + 5;
        private const int Outside = 500;

        public class TextBoxes : StatelessComponent<TextBoxFocusTests, TextBoxes>
        {
            public TextBoxes(TextBoxFocusTests props)
            {
            }

            public override IElement Render(TextBoxFocusTests props, IComponentContext context)
            {
                var children = new List<Child>
                {
                    new Child { Key = props.firstKey, Element = ControlledTextBox.CreateElement(new ControlledTextBoxProps(props.first, text => props.first = text)) },
                    new Child { Key = props.secondKey, Element = ControlledTextBox.CreateElement(new ControlledTextBoxProps(props.second, text => props.second = text)) },
                    new Child { Element = props.last }
                };
                if (props.showAdded) children.Insert(0, new Child { Key = props.addedKey, Element = ControlledTextBox.CreateElement(new ControlledTextBoxProps(props.added, text => props.added = text)) });
                return new LineElement(new LineProps(LineDirection.Vertical), children.ToArray());
            }
        }

        private readonly Guid firstKey = Guid.NewGuid();
        private readonly Guid secondKey = Guid.NewGuid();
        private readonly Guid addedKey = Guid.NewGuid();
        private TextState first;
        private TextState second;
        private TextState added;
        private bool showAdded;
        private MockElement last;
        private QueuedUpdateContext updater;

        [SetUp]
        public void SetUp()
        {
            first = Text("aaaa");
            second = Text("bbbb");
            added = Text("cccc");
            showAdded = false;
            last = new MockElement();
            updater = new QueuedUpdateContext(TextBoxes.CreateElement(this), new MockRenderer(), new TypedComponentContext().Add(FocusContext.Create()), bounds);
        }

        private static TextState Text(string text) => new TextState(new List<TextPiece> { new TextPiece(text, false) }, null);
        private static string Show(TextState text) => string.Concat(text.TextPieces.Select(p => p.Selected ? $"[{p.Text}]" : p.Text));

        private static MouseButtonEvent Press(int index, int y) => new MouseButtonEvent(index * MockRenderer.CharacterWidth, y, MouseButton.Primary, MouseButtonState.Down);
        private static MouseButtonEvent Release(int index, int y) => new MouseButtonEvent(index * MockRenderer.CharacterWidth, y, MouseButton.Primary, MouseButtonState.Up);
        private static MouseMoveEvent Move(int fromIndex, int fromY, int toIndex, int toY)
        {
            return new MouseMoveEvent { FromX = fromIndex * MockRenderer.CharacterWidth, FromY = fromY, ToX = toIndex * MockRenderer.CharacterWidth, ToY = toY };
        }
        private static KeyboardEvent Key(string value) => new KeyboardEvent(value, value, true);
        private static IEvent[] Click(int index, int y) => new IEvent[] { Press(index, y), Release(index, y) };

        private void Frame(params IEvent[] events)
        {
            foreach (var @event in events) updater.OnNextUpdate(@event);
            updater.RenderFrame(bounds).Wait();
        }

        private void AssertContents(string expectedFirst, string expectedSecond)
        {
            Assert.That((Show(first), Show(second)), Is.EqualTo((expectedFirst, expectedSecond)));
        }

        [Test]
        public void KeysAreIgnoredWhenNothingIsFocused()
        {
            first = new TextState(new List<TextPiece> { new TextPiece("aa", false), new TextPiece("", true) }, null);
            Frame(new MockEvent());

            Frame(Key("x"));

            AssertContents("aa[]", "bbbb");
        }

        [TestCase(FirstBox, "aax[]aa", "bbbb")]
        [TestCase(SecondBox, "aaaa", "bbx[]bb")]
        public void KeysGoToTheTextBoxThatWasClicked(int y, string expectedFirst, string expectedSecond)
        {
            Frame(Click(2, y));
            Frame(Key("x"));

            AssertContents(expectedFirst, expectedSecond);
        }

        [Test]
        public void ClickingAnotherTextBoxMovesTheCaretAndTheKeys()
        {
            Frame(Click(2, FirstBox));
            Frame(Key("x"));
            Frame(Click(2, SecondBox));
            AssertContents("aaxaa", "bb[]bb");

            Frame(Key("y"));
            AssertContents("aaxaa", "bby[]bb");
        }

        [Test]
        public void ClicksAndKeysInOneFrameEachSeeTheOneBefore()
        {
            Frame(Press(2, FirstBox), Release(2, FirstBox), Key("x"), Press(2, SecondBox), Release(2, SecondBox), Key("y"), Press(1, FirstBox), Release(1, FirstBox), Key("z"));

            AssertContents("az[]axaa", "bbybb");
        }

        [Test]
        public void ClickingOnNothingBlurs()
        {
            Frame(Click(2, FirstBox));
            Frame(Click(2, Outside));
            AssertContents("aaaa", "bbbb");

            Frame(Key("x"));
            AssertContents("aaaa", "bbbb");
        }

        [Test]
        public void OnlyTheElementsGainingOrLosingFocusSeeTheChange()
        {
            Frame(Click(2, FirstBox));
            Frame(Click(2, SecondBox));
            Frame(Click(2, Outside));

            Assert.That(last.States.SelectMany(s => s.Events).OfType<FocusChangeEvent>(), Is.Empty);
        }

        [Test]
        public void OnlyTheFocusedElementSeesKeys()
        {
            Frame(Key("x"));
            Frame(Click(2, FirstBox));
            Frame(Key("x"));

            Assert.That(last.States.SelectMany(s => s.Events).OfType<KeyboardEvent>(), Is.Empty);
        }

        [Test]
        public void KeysGoToTheTextBoxWithACaretWithoutAFocusContext()
        {
            updater = new QueuedUpdateContext(TextBoxes.CreateElement(this), new MockRenderer(), new TypedComponentContext(), bounds);

            Frame(Key("x"));
            AssertContents("aaaa", "bbbb");

            Frame(Click(2, SecondBox));
            Frame(Key("x"));
            AssertContents("aaaa", "bbx[]bb");
        }

        [Test]
        public void DraggingOnlySelectsInTheTextBoxItStartedIn()
        {
            Frame(Press(1, SecondBox));
            Frame(Move(1, SecondBox, 3, SecondBox));
            Frame(Move(3, SecondBox, 2, FirstBox));
            Frame(Move(2, FirstBox, 1, FirstBox));
            Frame(Release(1, FirstBox));

            AssertContents("aaaa", "b[bb]b");
        }

        [Test]
        public void DraggingOutOfATextBoxIsAlsoSeenByTheElementEntered()
        {
            last = new MockElement(100, 50);
            var move = Move(3, FirstBox, 2, 2 * MockRenderer.LineHeight + 5);

            Frame(Press(1, FirstBox));
            Frame(Move(1, FirstBox, 3, FirstBox));
            Frame(move);

            AssertContents("a[aa]a", "bbbb");
            Assert.That(last.States.SelectMany(s => s.Events), Is.EqualTo(new[] { move }));
        }

        [Test]
        public void ReleasingOverAnotherTextBoxEndsTheDrag()
        {
            Frame(Press(1, FirstBox));
            Frame(Move(1, FirstBox, 3, FirstBox));
            Frame(Move(3, FirstBox, 2, SecondBox));
            Frame(Release(2, SecondBox));
            Frame(Move(2, SecondBox, 1, FirstBox));

            AssertContents("a[aa]a", "bbbb");
        }

        [Test]
        public void FocusFollowsAKeyedTextBoxWhenAnotherIsInsertedBeforeIt()
        {
            Frame(Click(2, FirstBox));
            showAdded = true;
            Frame(Key("x"));
            Frame(Key("y"));

            AssertContents("aaxy[]aa", "bbbb");
            Assert.That(Show(added), Is.EqualTo("cccc"));
        }
    }
}
