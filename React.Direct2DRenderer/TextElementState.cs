using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using React.Core;
using SharpDX.Mathematics.Interop;

namespace React.DirectRenderer
{
    public class TextElementState : ITextElementState
    {
        private readonly SharpDX.DirectWrite.TextFormat format;
        private readonly SharpDX.DirectWrite.TextLayout layout;
        private readonly SharpDX.Direct2D1.SolidColorBrush textBrush;
        private readonly List<IElementState> children;
        private readonly TextElementProps props;

        public TextElementState(TextElementState existing, TextElement element, RenderContext context, Bounds bounds)
        {
            props = element.Props;
            format = existing?.format ?? new SharpDX.DirectWrite.TextFormat(Renderer.AssertRendererType(context.Renderer).fontFactory, "Times New Roman", 18);
            layout = new SharpDX.DirectWrite.TextLayout(Renderer.AssertRendererType(context.Renderer).fontFactory, element.Props.Text, format, bounds.Width, bounds.Height);
            textBrush = existing?.textBrush ?? new SharpDX.Direct2D1.SolidColorBrush(Renderer.AssertRendererType(context.Renderer).d2dTarget, new RawColor4(1, 1, 1, 1));
            BoundingBox = new Bounds(x: bounds.X, y: bounds.Y, width: (int)Math.Ceiling(layout.Metrics.WidthIncludingTrailingWhitespace), height: (int)Math.Ceiling(layout.Metrics.Height));

            context.Disposables.Add(format);
            context.Disposables.Add(layout);
            context.Disposables.Add(textBrush);

            var childStates = new List<IElementState>();
            foreach(var child in element.Children)
            {
                var locations = layout.HitTestTextRange(child.Location.StartIndex, child.Location.EndIndex - child.Location.StartIndex, BoundingBox.X, BoundingBox.Y);
                foreach(var location in locations)
                {
                    childStates.Add(child.Child.Update(null, context, new Bounds(x: LocationToPixel(location.Left, true), y: LocationToPixel(location.Top, true), width: LocationToPixel(location.Width, false), height: LocationToPixel(location.Height, false))));
                }
            }
            children = childStates;
        }

        private int LocationToPixel(float location, bool floor)
        {
            var offset = Math.Abs(Math.Round(location) - location);
            if (offset < 0.1) return (int)Math.Round(location); // User probably can't perceive this anyway.
            return floor ? (int)Math.Floor(location) : (int)Math.Ceiling(location);
        }

        public Bounds BoundingBox { get; }
        
        public void Render(IRenderer r)
        {
            Renderer.AssertRendererType(r).d2dTarget.DrawTextLayout(new RawVector2(BoundingBox.X, BoundingBox.Y), layout, textBrush, SharpDX.Direct2D1.DrawTextOptions.Clip);
            foreach (var child in children)
                child.Render(r);
        }

        public void FireEvents(FrameEvents events)
        {
            if (props.OnEvent == null) return;
            props.OnEvent(events, this);
        }

        public int? GetTextIndex(int x, int y)
        {
            RawBool isTrailing;
            RawBool isInside;
            var metrics = layout.HitTestPoint(x - BoundingBox.X, y - BoundingBox.Y, out isTrailing, out isInside);
            if (!isInside) return null;
            return isTrailing ? metrics.TextPosition + 1 : metrics.TextPosition;
        }
    }
}
