namespace React.Core
{
    public interface IElement
    {
        IElementState Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path);
    }

    public interface IElement<T> : IElement
        where T : class, IElementState
    {
        T Update(T? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path);
    }
}
