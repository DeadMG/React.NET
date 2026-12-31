using React.Box.Elements;
using React.Core;
using System.Collections.Generic;
using System.Linq;

namespace React.Box
{
    public static class BoundsExtensions
    {
        public static bool IsInBounds(this Bounds area, int x, int y)
        {
            return area.X < x && (area.X + area.Width) > x && area.Y < y && (area.Y + area.Height) > y;
        }

        public static Bounds Remaining(this Bounds original, LineDirection direction, Bounds occupied)
        {
            if (direction == LineDirection.Horizontal)
            {
                return new Bounds(x: original.X + occupied.Width, y: original.Y, width: original.Width - occupied.Width, height: original.Height);
            }
            return new Bounds(x: original.X, y: original.Y + occupied.Height, width: original.Width, height: original.Height - occupied.Height);
        }

        public static Bounds Sum(this Bounds original, LineDirection direction, IEnumerable<Bounds> occupied)
        {
            if (direction == LineDirection.Horizontal)
            {
                return new Bounds(x: original.X, y: original.Y, width: occupied.Aggregate(0, (lhs, rhs) => lhs + rhs.Width), height: occupied.Select(item => item.Height).DefaultIfEmpty(0).Max());
            }
            return new Bounds(x: original.X, y: original.Y, width: occupied.Select(item => item.Width).DefaultIfEmpty(0).Max(), height: occupied.Aggregate(0, (lhs, rhs) => lhs + rhs.Height));
        }
    }
}
