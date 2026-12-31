using React.Box.ComponentContext;
using React.Box.EventResults;
using React.Box.Events;
using React.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Box.Elements
{
    public class TextPiece
    {
        public TextPiece(string text, bool selected)
        {
            this.Text = text ?? "";
            this.Selected = selected;
        }

        public string Text { get; }
        public bool Selected { get; }
    }

    public class TextState
    {
        public TextState(List<TextPiece> pieces, int? selectionStartIndex)
        {
            this.TextPieces = pieces ?? new List<TextPiece>();
            this.SelectionStartIndex = selectionStartIndex;
        }

        public int? SelectionStartIndex { get; }
        public List<TextPiece> TextPieces { get; }
    }

    public class ControlledTextBoxProps
    {
        public ControlledTextBoxProps(TextState textState, Action<TextState> onTextStateChange)
        {
            this.TextState = textState ?? new TextState(null, null);
            this.OnTextStateChange = onTextStateChange;
        }

        public TextState TextState { get; }
        public Action<TextState> OnTextStateChange { get; }
    }

    public class ControlledTextBox : StatelessComponent<ControlledTextBoxProps, ControlledTextBox>
    {
        private readonly Guid Id = Guid.NewGuid();

        public ControlledTextBox(ControlledTextBoxProps props)
        {
        }

        public override IElement Render(ControlledTextBoxProps props, IComponentContext context)
        {
            return HandleEvents.With(Id, (e, s, path) => this.OnEvent(e, context.Get<IFocusContext>(), s, path, props),
                new TextElement(new TextElementProps(Text(props.TextState)),
                    Selections(props.TextState).Select(p => RenderSelection(p)).ToArray()));
        }

        private IEventResult? OnEvent(IEvent @event, IFocusContext focusHandler, ITextElementState elementState, ElementPath path, ControlledTextBoxProps props)
        {
            if (@event is MouseButtonEvent mouseButton)
            {
                bool focused = mouseButton.Button == MouseButton.Primary && mouseButton.State == MouseButtonState.Down;

                var next = this.OnTextMouse(props.TextState, mouseButton, elementState);
                if (next != props.TextState)
                {
                    props.OnTextStateChange(next);
                    if (focused) return new FocusChanged { To = path };
                    return new Handled();
                }
                else
                {
                    if (focused) return new FocusChanged { To = path };
                    return null;
                }
            }

            if (@event is KeyboardEvent keyboard)
            {
                if (!focusHandler.IsFocused(Id)) return null;

                var next = this.OnKeyboardEvent(props.TextState, keyboard);
                if (next != props.TextState)
                {
                    props.OnTextStateChange(next);
                    return new Handled();
                }
            }

            if (@event is MouseMoveEvent mouseMove)
            {
                if (!focusHandler.IsFocused(Id)) return null;

                var next = this.OnMouseMove(props.TextState, mouseMove, elementState);
                if (next != props.TextState)
                {
                    props.OnTextStateChange(next);
                    return new Handled();
                }
            }

            if (@event is FocusChangeEvent focusChange)
            {
                // If we are focused, we already did whatever we need at that time.
                // If we are blurred, need to lose the selection.
                if (focusChange.From?.EndsWith(Id.ToString()) == true)
                {
                    props.OnTextStateChange(new TextState(new List<TextPiece> { new TextPiece(Text(props.TextState), false) }, null));
                }

                return null;
            }

            return null;
        }

        private string Text(TextState state)
        {
            return String.Join("", state.TextPieces.Select(p => p.Text));
        }

        private IEnumerable<TextSelection> Selections(TextState state)
        {
            var index = 0;
            foreach (var piece in state.TextPieces)
            {
                if (!piece.Selected)
                {
                    index += piece.Text.Length;
                    continue;
                }
                yield return new TextSelection(index, index + piece.Text.Length);
                index += piece.Text.Length;
            }
        }

        private IEnumerable<TextPiece> ReplaceSelection(string value, List<TextPiece> pieces)
        {
            foreach(var piece in pieces)
            {
                if (piece.Selected)
                {
                    yield return new TextPiece(value, false);
                    yield return new TextPiece("", true);
                }
                else
                {
                    yield return piece;
                }
            }
        }

        private IEnumerable<TextPiece> RemoveAdjacentCharacters(bool forward, IEnumerable<TextPiece> pieces)
        {
            var piecesArr = pieces.ToArray();
            for(int i = 0; i < piecesArr.Length; ++i)
            {
                var piece = piecesArr[i];
                var nextIndex = forward ? i + 1 : i - 1;
                if (nextIndex >= 0 && nextIndex < piecesArr.Length && piecesArr[nextIndex].Selected)
                {
                    var newText = forward ? piece.Text.Substring(0, piece.Text.Length - 1) : piece.Text.Substring(1);
                    yield return new TextPiece(newText, false);
                }
                else
                {
                    yield return piecesArr[i];
                }
            }
        }

        private IEnumerable<TextPiece> RemoveSelectionOrAdjacentCharacters(bool forward, List<TextPiece> pieces)
        {
            var replaced = RemoveRedundantPieces(ReplaceSelection("", pieces)).ToList();
            var hasSelectedText = pieces.Any(p => p.Selected && p.Text.Length != 0);
            return hasSelectedText ? replaced : RemoveAdjacentCharacters(forward, replaced);
        }

        private IEnumerable<TextPiece> RemoveRedundantPieces(IEnumerable<TextPiece> pieces)
        {
            return pieces.Where(p => p.Selected || p.Text.Length != 0);
        }

        private IEnumerable<TextPiece> CollapseToFirstSelection(List<TextPiece> pieces)
        {
            var targetPiece = pieces.First(p => p.Selected);

            // We cut all selections, then insert as appropriate. If there are no selections
            // to be inserted, add one at the start (this is the only case where this can happen).
            if (!pieces.Any(piece => piece == targetPiece && piece.Text.Length != 0) &&
                !pieces.Any(piece => pieces.IndexOf(piece) == pieces.IndexOf(targetPiece) - 1 && targetPiece.Text.Length == 0))
            {
                yield return new TextPiece("", true);
            }

            foreach (var piece in pieces)
            {
                if (piece == targetPiece && piece.Text.Length != 0)
                {
                    // Collapse to the start of the selection
                    yield return new TextPiece("", true);
                    yield return new TextPiece(piece.Text, false);
                    continue;
                }

                if (pieces.IndexOf(piece) == pieces.IndexOf(targetPiece) - 1 && targetPiece.Text.Length == 0)
                {
                    yield return new TextPiece(piece.Text.Substring(0, piece.Text.Length - 1), false);
                    yield return new TextPiece("", true);
                    yield return new TextPiece(piece.Text.Substring(piece.Text.Length - 1), false);
                    continue;
                }

                if (piece.Selected)
                {
                    // Cut any extra selections
                    yield return new TextPiece(piece.Text, false);
                    continue;
                }

                yield return piece;
            }
        }

        private IEnumerable<TextPiece> CollapseToLastSelection(List<TextPiece> pieces)
        {
            var targetPiece = pieces.First(p => p.Selected);

            foreach (var piece in pieces)
            {
                if (piece == targetPiece && piece.Text.Length != 0)
                {
                    // Collapse to the end of the selection
                    yield return new TextPiece(piece.Text, false);
                    yield return new TextPiece("", true);
                    continue;
                }

                if (pieces.IndexOf(piece) == pieces.IndexOf(targetPiece) + 1 && targetPiece.Text.Length == 0)
                {
                    yield return new TextPiece(piece.Text.Substring(0, 1), false);
                    yield return new TextPiece("", true);
                    yield return new TextPiece(piece.Text.Substring(1), false);
                    continue;
                }

                if (piece.Selected)
                {
                    // Cut any extra selections
                    yield return new TextPiece(piece.Text, false);
                    continue;
                }

                yield return piece;
            }

            // We cut all selections, then insert as appropriate. If there are no selections
            // to be inserted, add one at the start (this is the only case where this can happen).
            if (!pieces.Any(piece => piece == targetPiece && piece.Text.Length != 0) &&
                !pieces.Any(piece => pieces.IndexOf(piece) == pieces.IndexOf(targetPiece) + 1 && targetPiece.Text.Length == 0))
            {
                yield return new TextPiece("", true);
            }
        }

        private TextState OnKeyboardEvent(TextState existing, KeyboardEvent update)
        {
            if (!update.WasUp) return existing;

            // Control characters
            var simplified = RemoveRedundantPieces(existing.TextPieces).ToList();
            if (update.KeyName.ToLower() == "backspace")
            {
                return new TextState(RemoveSelectionOrAdjacentCharacters(true, simplified).ToList(), existing.SelectionStartIndex);
            }

            if (update.KeyName.ToLower() == "delete")
            {
                return new TextState(RemoveSelectionOrAdjacentCharacters(false, simplified).ToList(), existing.SelectionStartIndex);
            }

            if (update.KeyName.ToLower() == "left")
            {
                if (!existing.TextPieces.Any(p => p.Selected)) return existing;
                var replaced = CollapseToFirstSelection(simplified).ToList();
                return new TextState(replaced, existing.SelectionStartIndex);
            }

            if (update.KeyName.ToLower() == "right")
            {
                if (!existing.TextPieces.Any(p => p.Selected)) return existing;
                var replaced = CollapseToLastSelection(simplified).ToList();
                return new TextState(replaced, existing.SelectionStartIndex);
            }

            if (update.TextValue == null) return existing;

            return new TextState(ReplaceSelection(update.TextValue, existing.TextPieces).ToList(), existing.SelectionStartIndex);
        }

        private TextState OnMouseMove(TextState existing, MouseMoveEvent moveEvent, ITextElementState elementState)
        {
            // If we WERE in bounds, but now we're not, that's a drag end.
            if (!elementState.BoundingBox.IsInBounds(moveEvent.ToX, moveEvent.ToY))
            {
                if (moveEvent.FromX.HasValue)
                {
                    if (elementState.BoundingBox.IsInBounds(moveEvent.FromX.Value, moveEvent.FromY.Value))
                    {
                        if (existing.SelectionStartIndex.HasValue)
                        {
                            return new TextState(existing.TextPieces, null);
                        }
                    }
                }
            }

            var newTextIndex = elementState.GetTextIndex(moveEvent.ToX, moveEvent.ToY);
            if (!newTextIndex.HasValue || !existing.SelectionStartIndex.HasValue) return existing;

            var selectionStartIndex = Clamp(Math.Min(existing.SelectionStartIndex.Value, newTextIndex.Value), existing);
            var selectionEndIndex = Clamp(Math.Max(existing.SelectionStartIndex.Value, newTextIndex.Value), existing);
            return new TextState(new List<TextPiece>
                {
                    new TextPiece(Text(existing).Substring(0, selectionStartIndex), false),
                    new TextPiece(Text(existing).Substring(selectionStartIndex, selectionEndIndex - selectionStartIndex), true),
                    new TextPiece(Text(existing).Substring(selectionEndIndex), false)
                }, existing.SelectionStartIndex);
        }

        private TextState OnTextMouse(TextState existing, MouseButtonEvent clickEvent, ITextElementState elementState)
        {
            if (clickEvent.Button != MouseButton.Primary) return existing;

            var newTextIndex = Clamp(elementState.GetTextIndex(clickEvent.X, clickEvent.Y), existing);

            if (clickEvent.State == MouseButtonState.Down)
            {
                if (newTextIndex == null)
                {
                    // User clicked outside.
                    return new TextState(new List<TextPiece> { new TextPiece(Text(existing), false) }, null);
                }

                // User clicked inside. Set caret and start dragging there.
                return new TextState(new List<TextPiece> {
                    new TextPiece(Text(existing).Substring(0, newTextIndex.Value), false),
                    new TextPiece("", true),
                    new TextPiece(Text(existing).Substring(newTextIndex.Value), false)
                }, newTextIndex.Value);
            }

            // Materialise the caret wherever it is now.
            if (existing.SelectionStartIndex.HasValue)
            {
                return new TextState(existing.TextPieces, null);
            }

            return existing;
        }

        private int Clamp(int location, TextState state)
        {
            return Math.Clamp(location, 0, Text(state).Length);
        }

        private int? Clamp(int? location, TextState state)
        {
            if (location == null) return null;
            return Clamp(location.Value, state);
        }

        private TextuallyPositionedChild RenderSelection(TextSelection selection)
        {
            if (selection.StartIndex != selection.EndIndex) return RenderTextRangeSelection(selection);
            return RenderCaret(selection);
        }

        private TextuallyPositionedChild RenderCaret(TextSelection selection)
        {
            var caretColour = new Colour(r: 1.0f, g: 1.0f, b: 1.0f, a: 1.0f);
            return new TextuallyPositionedChild(selection, new SolidColourElement(new SolidColourElementProps(caretColour), new FixedWidthElement(1)));
        }

        private TextuallyPositionedChild RenderTextRangeSelection(TextSelection selection)
        {
            var selectionHighlightColour = new Colour(r: 0.0f, g: 0.75f, b: 1.0f, a: 0.5f);
            return new TextuallyPositionedChild(selection, new SolidColourElement(new SolidColourElementProps(selectionHighlightColour), new StretchElement(null)));
        }
    }
}
