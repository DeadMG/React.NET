namespace React.Core
{
    public interface IRenderer
    {
        ITextElementState UpdateTextElementState(ITextElementState? existing, TextElement element, RenderContext context, Bounds bounds, ElementPathBuilder path);
        IElementState UpdateSolidColourElementState(IElementState? existing, SolidColourElement element, RenderContext context, Bounds bounds, ElementPathBuilder path);
        IElementState UpdateImageElementState(IElementState? existing, ImageElement element, RenderContext context, Bounds bounds, ElementPathBuilder path);

        void RenderFrame(IElementState root);
    }
}
