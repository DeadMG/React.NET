using React.Box;

namespace React.Application
{
    public record StoreState
    {
        public bool Clicked { get; init; }
        public TextState TextBoxState { get; init; }
        public TextState SecondTextBoxState { get; init; }
    }
}
