using React.Core;
using System;

namespace React.Box.Elements
{
    public class Child
    {
        public required IElement? Element { get; init; }
        public Guid? Key { get; init; } = null;
    }
}
