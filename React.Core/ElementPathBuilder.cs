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

        // A stack lists its newest segment first, but paths start from the root.
        public ElementPath Materialise() => new ElementPath(path.Reverse().ToArray());
    }
}
