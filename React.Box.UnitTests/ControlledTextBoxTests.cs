using NUnit.Framework;
using React.Box.ComponentContext;
using React.Box.Elements;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using System.Collections.Generic;
using System.Linq;

namespace React.Box.UnitTests
{
    /// <summary>
    /// Text box contents are written as text with the selection in brackets,
    /// so "a[bc]d" has "bc" selected and "a[]bcd" has the caret after the "a".
    /// </summary>
    public class ControlledTextBoxTests
    {
        private static readonly Bounds bounds = new Bounds(0, 0, 1000, 1000);

        public class TextBoxComponent : StatelessComponent<TextBox, TextBoxComponent>
        {
            public TextBoxComponent(TextBox props)
            {
            }

            public override IElement Render(TextBox props, IComponentContext context) => ControlledTextBox.CreateElement(props.CreateProps());
        }

        /// <summary>A focused text box, rendered by a <see cref="QueuedUpdateContext"/>.</summary>
        public class TextBox
        {
            private readonly QueuedUpdateContext updater;
            private TextState text;

            public TextBox(string contents)
            {
                // An empty text box can't be clicked, so focus it while it still has some text.
                text = Parse("focus");
                updater = new QueuedUpdateContext(TextBoxComponent.CreateElement(this), new MockRenderer(), new TypedComponentContext().Add(FocusContext.Create()), bounds);
                Fire(ControlledTextBoxTests.Press(1), Release(1));

                text = Parse(contents);
                updater.OnNextUpdate(() => { });
                updater.RenderFrame(bounds).Wait();
                Changes = 0;
            }

            public string Contents => string.Concat(text.TextPieces.Select(p => p.Selected ? $"[{p.Text}]" : p.Text));
            public int Changes { get; private set; }

            public TextElement Rendered
            {
                get
                {
                    var element = new ControlledTextBox(CreateProps()).Render(CreateProps(), new MockComponentContext());
                    return (TextElement)((EventHandlingElement<ITextElementState>)element).Child;
                }
            }

            public ControlledTextBoxProps CreateProps() => new ControlledTextBoxProps(text, newText => { text = newText; ++Changes; });

            /// <summary>Fires each event in a frame of its own.</summary>
            public TextBox Fire(params IEvent[] events)
            {
                foreach (var @event in events) FireInOneFrame(@event);
                return this;
            }

            public TextBox FireInOneFrame(params IEvent[] events)
            {
                foreach (var @event in events) updater.OnNextUpdate(@event);
                updater.RenderFrame(bounds).Wait();
                return this;
            }

            public TextBox Press(string key) => Fire(Key(key));
            public TextBox Type(string value) => Fire(Character(value));

            private static TextState Parse(string contents)
            {
                var pieces = new List<TextPiece>();
                var parts = contents.Split('[', ']');
                for (var i = 0; i < parts.Length; ++i)
                {
                    var selected = i % 2 == 1;
                    if (selected || parts[i].Length != 0) pieces.Add(new TextPiece(parts[i], selected));
                }
                return new TextState(pieces, null);
            }
        }

        private static KeyboardEvent Key(string name) => new KeyboardEvent(name, null, true);
        private static KeyboardEvent Character(string value) => new KeyboardEvent(value, value, true);

        private static MouseButtonEvent Press(int textIndex) => Button(textIndex, MouseButtonState.Down);
        private static MouseButtonEvent Release(int textIndex) => Button(textIndex, MouseButtonState.Up);
        private static MouseButtonEvent PressOutside() => new MouseButtonEvent(5, 500, MouseButton.Primary, MouseButtonState.Down);
        private static MouseButtonEvent ReleaseOutside() => new MouseButtonEvent(5, 500, MouseButton.Primary, MouseButtonState.Up);
        private static MouseMoveEvent MoveTo(int textIndex, int? from = 1) => new MouseMoveEvent { FromX = X(from ?? 1), FromY = from == null ? 500 : 5, ToX = X(textIndex), ToY = 5 };
        private static MouseMoveEvent MoveOutside(int from) => new MouseMoveEvent { FromX = X(from), FromY = 5, ToX = 5, ToY = 500 };

        private static MouseButtonEvent Button(int textIndex, MouseButtonState state, MouseButton button = MouseButton.Primary)
        {
            return new MouseButtonEvent(X(textIndex), 5, button, state);
        }

        /// <summary>Just right of the start of the text, or just left of a later position.</summary>
        private static int X(int textIndex) => textIndex == 0 ? 1 : textIndex * MockRenderer.CharacterWidth - 1;

        [TestCase("[]", "x[]")]
        [TestCase("ab[]", "abx[]")]
        [TestCase("[]ab", "x[]ab")]
        [TestCase("a[]b", "ax[]b")]
        [TestCase("a[bc]d", "ax[]d")]
        [TestCase("[abcd]", "x[]")]
        [TestCase("abcd", "abcd")]
        public void TypingReplacesTheSelection(string before, string after)
        {
            Assert.That(new TextBox(before).Type("x").Contents, Is.EqualTo(after));
        }

        [Test]
        public void TypingSeveralCharactersKeepsThemInOrder()
        {
            Assert.That(new TextBox("a[]b").Type("x").Type("y").Type("z").Contents, Is.EqualTo("axyz[]b"));
        }

        [TestCase("ab[]cd", "a[]cd")]
        [TestCase("a[]", "[]")]
        [TestCase("[]ab", "[]ab")]
        [TestCase("[]", "[]")]
        [TestCase("[abcd]", "[]")]
        [TestCase("[ab]cd", "[]cd")]
        [TestCase("abcd", "abcd")]
        public void BackspaceRemovesTheCharacterBeforeTheCaret(string before, string after)
        {
            Assert.That(new TextBox(before).Press("Backspace").Contents, Is.EqualTo(after));
        }

        [Test]
        public void BackspaceRemovesOnlyTheSelectedText()
        {
            Assert.That(new TextBox("a[bc]d").Press("Backspace").Contents, Is.EqualTo("a[]d"));
        }

        [TestCase("ab[]cd", "ab[]d")]
        [TestCase("[]a", "[]")]
        [TestCase("ab[]", "ab[]")]
        [TestCase("[]", "[]")]
        [TestCase("[abcd]", "[]")]
        [TestCase("ab[cd]", "ab[]")]
        [TestCase("abcd", "abcd")]
        public void DeleteRemovesTheCharacterAfterTheCaret(string before, string after)
        {
            Assert.That(new TextBox(before).Press("Delete").Contents, Is.EqualTo(after));
        }

        [Test]
        public void DeleteRemovesOnlyTheSelectedText()
        {
            Assert.That(new TextBox("a[bc]d").Press("Delete").Contents, Is.EqualTo("a[]d"));
        }

        [TestCase("ab[]cd", "a[]bcd")]
        [TestCase("a[]", "[]a")]
        [TestCase("[]ab", "[]ab")]
        [TestCase("[]", "[]")]
        [TestCase("a[bc]d", "a[]bcd")]
        [TestCase("[ab]", "[]ab")]
        [TestCase("a[bc]d[ef]g", "a[]bcdefg")]
        [TestCase("abcd", "abcd")]
        public void LeftMovesTheCaretOrCollapsesTheSelectionToItsStart(string before, string after)
        {
            Assert.That(new TextBox(before).Press("Left").Contents, Is.EqualTo(after));
        }

        [TestCase("ab[]cd", "abc[]d")]
        [TestCase("[]a", "a[]")]
        [TestCase("ab[]", "ab[]")]
        [TestCase("[]", "[]")]
        [TestCase("a[bc]d", "abc[]d")]
        [TestCase("[ab]", "ab[]")]
        [TestCase("abcd", "abcd")]
        public void RightMovesTheCaretOrCollapsesTheSelectionToItsEnd(string before, string after)
        {
            Assert.That(new TextBox(before).Press("Right").Contents, Is.EqualTo(after));
        }

        [Test]
        public void TheCaretCanWalkThroughTheWholeText()
        {
            var textBox = new TextBox("[]abc");

            Assert.That(textBox.Press("Right").Press("Right").Press("Right").Contents, Is.EqualTo("abc[]"));
            Assert.That(textBox.Press("Left").Press("Left").Press("Left").Contents, Is.EqualTo("[]abc"));
        }

        [Test]
        public void KeysActWhenReleasedNotWhenPressed()
        {
            var textBox = new TextBox("a[]").Fire(new KeyboardEvent("x", "x", false), new KeyboardEvent("Backspace", null, false));

            Assert.That(textBox.Contents, Is.EqualTo("a[]"));
            Assert.That(textBox.Changes, Is.EqualTo(0));
        }

        [Test]
        public void KeysWithoutTextAreIgnored()
        {
            Assert.That(new TextBox("a[]").Press("F1").Changes, Is.EqualTo(0));
        }

        [Test]
        public void KeysInOneFrameApplyInOrder()
        {
            var textBox = new TextBox("a[]b").FireInOneFrame(Character("x"), Character("y"), Key("Left"), Character("z"));

            Assert.That(textBox.Contents, Is.EqualTo("axz[]yb"));
        }

        [TestCase("a[]", "Left", "Left", "[]a")]
        [TestCase("[]a", "Right", "Right", "a[]")]
        [TestCase("a[]", "Backspace", "Left", "[]")]
        [TestCase("[]a", "Delete", "Right", "[]")]
        public void KeysInOneFrameCanReachTheEndsOfTheText(string before, string first, string second, string after)
        {
            Assert.That(new TextBox(before).FireInOneFrame(Key(first), Key(second)).Contents, Is.EqualTo(after));
        }

        [TestCase(0, "[]abcd")]
        [TestCase(2, "ab[]cd")]
        [TestCase(4, "abcd[]")]
        public void ClickingPlacesTheCaret(int index, string after)
        {
            Assert.That(new TextBox("a[bc]d").Fire(Press(index), Release(index)).Contents, Is.EqualTo(after));
        }

        [TestCase(0, "Left", "[]abcd")]
        [TestCase(4, "Right", "abcd[]")]
        public void ArrowKeysStopAtTheEndsAfterClickingThere(int index, string key, string after)
        {
            Assert.That(new TextBox("abcd").Fire(Press(index), Release(index), Key(key)).Contents, Is.EqualTo(after));
        }

        [Test]
        public void OnlyThePrimaryButtonPlacesTheCaret()
        {
            Assert.That(new TextBox("a[bc]d").Fire(Button(0, MouseButtonState.Down, MouseButton.Secondary)).Changes, Is.EqualTo(0));
        }

        [Test]
        public void AClickAndAKeyInOneFrameBothApply()
        {
            Assert.That(new TextBox("abcd[]").FireInOneFrame(Press(2), Release(2), Character("x")).Contents, Is.EqualTo("abx[]cd"));
        }

        [Test]
        public void AClickIsTestedAgainstTheTextLeftByAKeyInTheSameFrame()
        {
            Assert.That(new TextBox("abcd[]").FireInOneFrame(Key("Backspace"), Press(4)).Contents, Is.EqualTo("abc"));
        }

        [TestCase(1, 3, "a[bc]d")]
        [TestCase(3, 1, "a[bc]d")]
        [TestCase(0, 4, "[abcd]")]
        public void DraggingSelectsInEitherDirection(int start, int end, string after)
        {
            Assert.That(new TextBox("abcd").Fire(Press(start), MoveTo(end), Release(end)).Contents, Is.EqualTo(after));
            Assert.That(new TextBox("abcd").FireInOneFrame(Press(start), MoveTo(end), Release(end)).Contents, Is.EqualTo(after));
        }

        [Test]
        public void DraggingBackAcrossTheStartKeepsTheOriginalAnchor()
        {
            Assert.That(new TextBox("abcd").Fire(Press(2), MoveTo(4), MoveTo(1)).Contents, Is.EqualTo("a[b]cd"));
        }

        [Test]
        public void DraggingBackToTheStartSelectsNothing()
        {
            Assert.That(new TextBox("abcd").Fire(Press(2), MoveTo(4), MoveTo(2)).Contents, Is.EqualTo("ab[]cd"));
        }

        [Test]
        public void ReleasingOutsideTheTextEndsTheDragAndKeepsTheSelection()
        {
            Assert.That(new TextBox("abcd").Fire(Press(1), MoveTo(3), MoveOutside(from: 3), ReleaseOutside(), MoveTo(4, from: null)).Contents, Is.EqualTo("a[bc]d"));
        }

        [Test]
        public void LeavingTheTextEndsTheDragAndKeepsTheSelection()
        {
            Assert.That(new TextBox("abcd").Fire(Press(1), MoveTo(3), MoveOutside(from: 3), MoveTo(4, from: null)).Contents, Is.EqualTo("a[bc]d"));
        }

        [Test]
        public void PressingTheFocusedTextBoxAgainMovesTheCaret()
        {
            Assert.That(new TextBox("abcd").Fire(Press(1), Release(1), Press(3), Release(3)).Type("x").Contents, Is.EqualTo("abcx[]d"));
        }

        [Test]
        public void DraggingEndsWhenTheButtonIsReleased()
        {
            Assert.That(new TextBox("abcd").Fire(Press(1), MoveTo(2), Release(2), MoveTo(4)).Contents, Is.EqualTo("a[b]cd"));
        }

        [Test]
        public void RemovingTextWhileDraggingKeepsTheSelectionInsideTheText()
        {
            Assert.That(new TextBox("abcd").Fire(Press(4), Key("Backspace"), MoveTo(1)).Contents, Is.EqualTo("a[bc]"));
        }

        [Test]
        public void MovingTheMouseWithoutTheButtonChangesNothing()
        {
            Assert.That(new TextBox("a[bc]d").Fire(MoveTo(3)).Changes, Is.EqualTo(0));
        }

        [Test]
        public void DraggingInFromOutsideSelectsNothing()
        {
            Assert.That(new TextBox("abcd").Fire(PressOutside(), MoveTo(1, from: null), MoveTo(3)).Contents, Is.EqualTo("abcd"));
        }

        [Test]
        public void ClickingOutsideClearsTheSelection()
        {
            Assert.That(new TextBox("a[bc]d").Fire(PressOutside()).Contents, Is.EqualTo("abcd"));
        }

        [Test]
        public void RendersTheCaretAsAOnePixelLine()
        {
            var rendered = new TextBox("ab[]cd").Rendered;

            Assert.That(rendered.Props.Text, Is.EqualTo("abcd"));
            Assert.That(rendered.Children, Has.Length.EqualTo(1));
            var caret = rendered.Children[0];
            Assert.That((caret.Location.StartIndex, caret.Location.EndIndex), Is.EqualTo((2, 2)));
            Assert.That(((FixedWidthElement)((SolidColourElement)caret.Child).Child).Width, Is.EqualTo(1));
        }

        [Test]
        public void RendersAHighlightForEachSelection()
        {
            var rendered = new TextBox("a[bc]d[e]").Rendered;

            Assert.That(rendered.Props.Text, Is.EqualTo("abcde"));
            Assert.That(rendered.Children.Select(c => (c.Location.StartIndex, c.Location.EndIndex)), Is.EqualTo(new[] { (1, 3), (4, 5) }));
            Assert.That(rendered.Children.Select(c => ((SolidColourElement)c.Child).Child), Is.All.TypeOf<StretchElement>());
        }

        [Test]
        public void MissingTextIsTreatedAsEmpty()
        {
            Assert.That(new ControlledTextBoxProps(null, _ => { }).TextState.TextPieces, Is.Empty);
            Assert.That(new TextPiece(null, false).Text, Is.EqualTo(""));
        }
    }
}
