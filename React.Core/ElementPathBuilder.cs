using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Core
{
    public class ElementPathBuilder
    {
        private readonly Stack<string> path = new Stack<string>();

        public void With(string segment, Action a)
        {
            path.Push(segment);
            try
            {
                a();
            } 
            finally
            {
                path.Pop();
            }
        }

        public T With<T>(string segment, Func<T> a)
        {
            path.Push(segment);
            try
            {
                return a();
            }
            finally
            {
                path.Pop();
            }
        }

        public ElementPath Materialise() => new ElementPath(path.ToArray());

        public bool IsPrefixOf(ElementPath target)
        {
            if (path.Count > target.Path.Length) return false;

            foreach (var (segment, index) in path.Zip(Enumerable.Range(0, path.Count)))
            {
                if (segment != target.Path[index]) return false;
            }

            return true;
        }
    }
}
