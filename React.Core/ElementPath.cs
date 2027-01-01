using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Core
{
    /// <summary>Where an element is in the tree, from the root down. Paths with the same segments are equal.</summary>
    public class ElementPath : IEquatable<ElementPath>
    {
        private readonly string[] path;

        public ElementPath(string[] path)
        {
            this.path = path;
        }

        public IReadOnlyList<string> Path => path;

        public bool EndsWith(string segment)
        {
            return path.Length != 0 && path[path.Length - 1] == segment;
        }

        /// <summary>Whether the target is this element, or is somewhere below it.</summary>
        public bool IsPrefixOf(ElementPath? target)
        {
            if (target == null) return false;
            return path.Length <= target.path.Length && path.AsSpan().SequenceEqual(target.path.AsSpan(0, path.Length));
        }

        public bool Equals(ElementPath? other) => other is not null && path.SequenceEqual(other.path);
        public override bool Equals(object? obj) => Equals(obj as ElementPath);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var segment in path) hash.Add(segment);
            return hash.ToHashCode();
        }

        public static bool operator ==(ElementPath? left, ElementPath? right) => left is null ? right is null : left.Equals(right);
        public static bool operator !=(ElementPath? left, ElementPath? right) => !(left == right);

        public override string ToString() => String.Join("/", path);
    }
}
