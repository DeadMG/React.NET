using React.Box;
using React.Box.Elements;
using React.Box.EventResults;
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
            return new LineElement(new LineProps(LineDirection.Vertical),
                new TextElement(new TextElementProps("React.NET sample")),
                MenuComponent.CreateElement(new EmptyProps()),
                new LineElement(new LineProps(LineDirection.Horizontal),
                    ProjectViewerComponent.CreateElement(new EmptyProps()),
                    new LineElement(new LineProps(LineDirection.Horizontal),
                        new TextElement(new TextElementProps("Clicked:")),
                        HandleEvents.With((e, s) => this.TextClicked(e, s, state, dispatch),
                            new TextElement(new TextElementProps(state.Clicked.ToString()))),
                        this.RenderRandomBox(state, dispatch),
                        this.RenderSecondRandomBox(state, dispatch))));
        }

        private IElement RenderRandomBox(StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            return ControlledTextBox.CreateElement(new ControlledTextBoxProps(state.TextBoxState, onTextStateChange: sel => dispatch(state => state with { TextBoxState = sel })));
        }

        private IElement RenderSecondRandomBox(StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            return ControlledTextBox.CreateElement(new ControlledTextBoxProps(state.SecondTextBoxState, onTextStateChange: sel => dispatch(state => state with { SecondTextBoxState = sel })));
        }

        private IEventResult? TextClicked(IEvent @event, IElementState element, StoreState state, Action<Func<StoreState, StoreState>> dispatch)
        {
            if (@event is not MouseButtonEvent mouse) return null;

            if (mouse.Button != MouseButton.Primary || mouse.State != MouseButtonState.Up) return null;
            if (!element.BoundingBox.IsInBounds(mouse.X, mouse.Y)) return null;

            dispatch(state => state with { Clicked = !state.Clicked });
            return new Handled();
        }
    }
}
