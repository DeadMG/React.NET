namespace React.Core
{
    /// <summary>
    /// Describes part of the tree, which is kept between updates as a <typeparamref name="T"/>.
    /// Where the type of state doesn't matter, use the alias IElement, which Directory.Build.props defines as IElement&lt;IElementState&gt;.
    /// </summary>
    public interface IElement<out T>
        where T : class, IElementState
    {
        /// <param name="existing">The state that was in this place in the tree before, which may belong to a different kind of element.</param>
        T Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path);
    }
}
