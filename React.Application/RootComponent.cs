using React.Box;
using React.Core;
using React.Redux;
using System;

namespace React.Application
{
    public class RootComponent : StatelessComponent<EmptyProps, RootComponent>
    {
        public RootComponent(EmptyProps props) : base()
        {
        }

        public override IElement Render(EmptyProps props, IComponentContext context)
        {
            var reduxContext = context.Get<IReduxComponentContext<StoreState, Func<StoreState, StoreState>>>();
            return new SolidColourElement(new SolidColourElementProps(new Colour(r: 0.0f, g: 0.0f, b: 0.0f, a: 1.0f)),
                reduxContext.State.Clicked ? new StretchElement(this.RenderContents(reduxContext.State, reduxContext.Dispatch)) : this.RenderContents(reduxContext.State, reduxContext.Dispatch));
        }

        private IElement RenderContents(StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            return new Line(new LineProps(LineDirection.Vertical),
                new TextElement(new TextElementProps("React.NET sample")),
                MenuComponent.CreateElement(null),
                new Line(new LineProps(LineDirection.Horizontal),
                    ProjectViewerComponent.CreateElement(null),
                    new Line(new LineProps(LineDirection.Horizontal),
                        new TextElement(new TextElementProps("Clicked:")),
                        new TextElement(new TextElementProps(state.Clicked.ToString()) { OnEvent = (e, s) => this.TextClicked(e, s, state, dispatch) }),
                        this.RenderRandomBox(state, dispatch),
                        this.RenderSecondRandomBox(state, dispatch))));
        }

        private IElement RenderRandomBox(StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            return ControlledTextBox.CreateElement(new ControlledTextBoxProps(state.TextBoxState, onTextStateChange: sel => dispatch(state => new StoreState { Clicked = state.Clicked, TextBoxState = sel, SecondTextBoxState = state.SecondTextBoxState })));
        }

        private IElement RenderSecondRandomBox(StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            return ControlledTextBox.CreateElement(new ControlledTextBoxProps(state.SecondTextBoxState, onTextStateChange: sel => dispatch(state => new StoreState { Clicked = state.Clicked, TextBoxState = state.TextBoxState, SecondTextBoxState = sel })));
        }

        private void TextClicked(FrameEvents events, IElementState element, StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            var clicked = new EventHandlers<bool>()
                .Add<MouseButtonEvent>((clicked, mouse) =>
                {
                    if (mouse.Button != MouseButton.Primary || mouse.State != MouseButtonState.Up) return clicked;
                    if (!element.BoundingBox.IsInBounds(mouse.X, mouse.Y)) return clicked;

                    return !clicked;
                })
                .Execute(state.Clicked, events.Events);

            if (clicked == state.Clicked) return;
            
            dispatch(state => new StoreState { Clicked = clicked, TextBoxState = state.TextBoxState, SecondTextBoxState = state.SecondTextBoxState });            
        }
    }
}
