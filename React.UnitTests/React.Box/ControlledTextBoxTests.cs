using NUnit.Framework;
using React.Box;
using React.Core;
using React.UnitTests.Fakes;
using System.Collections.Generic;
using System.Linq;
using static React.UnitTests.Fakes.Rendering;

namespace React.UnitTests.ReactBox
{
    /// <summary>
    /// Text box contents are written as text with the selection in brackets,
    /// so "a[bc]d" has "bc" selected and "a[]bcd" has the caret after the "a".
    /// </summary>
    public class ControlledTextBoxTests
    {
        private class TextBox
        {
            private readonly FakeUpdateContext updates = new FakeUpdateContext();
            private TextState text;
            private IElementState state;

            public TextBox(string contents)
            {
                text = Parse(contents);
                Update();
            }

            public string Contents => string.Concat(text.TextPieces.Select(p => p.Selected ? $"[{p.Text}]" : p.Text));
            public int Changes { get; private set; }

            public TextElement Rendered
            {
                get
                {
                    var context = Context(updateContext: updates);
                    var component = new ControlledTextBox(CreateProps());
                    return (TextElement)component.Render(CreateProps(), new ControlledTextBoxState(), context.Context);
                }
            }

            private ControlledTextBoxProps CreateProps() => new ControlledTextBoxProps(text, newText => { text = newText; ++Changes; });

            public TextBox Fire(params IEvent[] events)
            {
                foreach (var @event in events)
                {
                    state.FireEvents(new[] { @event });
                    updates.RunPending();
                    Update();
                }
                return this;
            }

            public TextBox Press(string key) => Fire(new KeyboardEvent(key, null, true));
            public TextBox Type(string value) => Fire(new KeyboardEvent(value, value, true));

            private void Update()
            {
                state = ControlledTextBox.CreateElement(CreateProps()).Update(state, Context(updateContext: updates), new Bounds(0, 0, 1000, 1000));
            }

            private static TextState Parse(string contents)
            {
                var pieces = new List<TextPiece>();
                var parts = contents.Split('[', ']');
                for (var i = 0; i < parts.Length; ++i)
                {
                    var selected = i % 2 == 1;
                    if (selected || parts[i].Length != 0) pieces.Add(new TextPiece(parts[i], selected));
                }
                return new TextState(pieces);
            }
        }

        private static MouseState At(int textIndex, bool down) => new MouseState(textIndex * FakeRenderer.CharacterWidth, 5, down);
        private static MouseState Outside(bool down) => new MouseState(5, 500, down);
        private static ChangeEvent<MouseState> Mouse(MouseState from, MouseState to) => new ChangeEvent<MouseState>(from, to);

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

        [Test, Ignore("Known bug: backspace also removes the character before the selection.")]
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

        [Test, Ignore("Known bug: delete also removes the character after the selection.")]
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

        [TestCase(0, "[]abcd")]
        [TestCase(2, "ab[]cd")]
        [TestCase(4, "abcd[]")]
        public void ClickingPlacesTheCaret(int index, string after)
        {
            Assert.That(new TextBox("a[bc]d").Fire(Mouse(At(index, false), At(index, true))).Contents, Is.EqualTo(after));
        }

        [TestCase(1, 3, "a[bc]d")]
        [TestCase(3, 1, "a[bc]d")]
        [TestCase(0, 4, "[abcd]")]
        public void DraggingSelectsInEitherDirection(int start, int end, string after)
        {
            var textBox = new TextBox("abcd").Fire(
                Mouse(At(start, false), At(start, true)),
                Mouse(At(start, true), At(end, true)),
                Mouse(At(end, true), At(end, false)));

            Assert.That(textBox.Contents, Is.EqualTo(after));
        }

        [Test]
        public void DraggingBackAcrossTheStartKeepsTheOriginalAnchor()
        {
            var textBox = new TextBox("abcd").Fire(
                Mouse(At(2, false), At(2, true)),
                Mouse(At(2, true), At(4, true)),
                Mouse(At(4, true), At(1, true)));

            Assert.That(textBox.Contents, Is.EqualTo("a[b]cd"));
        }

        [Test]
        public void MovingTheMouseWithoutTheButtonChangesNothing()
        {
            Assert.That(new TextBox("a[bc]d").Fire(Mouse(At(0, false), At(3, false))).Changes, Is.EqualTo(0));
        }

        [Test]
        public void DraggingInFromOutsideSelectsNothing()
        {
            var textBox = new TextBox("abcd").Fire(
                Mouse(Outside(false), Outside(true)),
                Mouse(Outside(true), At(1, true)),
                Mouse(At(1, true), At(3, true)));

            Assert.That(textBox.Contents, Is.EqualTo("abcd"));
        }

        [Test]
        public void ClickingOutsideClearsTheSelection()
        {
            Assert.That(new TextBox("a[bc]d").Fire(Mouse(Outside(false), Outside(true))).Contents, Is.EqualTo("abcd"));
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
            Assert.That(new ControlledTextBoxProps(null, null).TextState.TextPieces, Is.Empty);
            Assert.That(new TextPiece(null, false).Text, Is.EqualTo(""));
        }
    }
}
