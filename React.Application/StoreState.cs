using React.Box.Elements;

namespace React.Application
{
    public record StoreState
    {
        public bool Clicked { get; init; }
        public required TextState TextBoxState { get; init; }
        public required TextState SecondTextBoxState { get; init; }
    }
}
