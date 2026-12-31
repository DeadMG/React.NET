using React.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Box.ComponentContext
{
    public class TypedComponentContext : IComponentContext
    {
        private readonly Dictionary<Type, object> context = new Dictionary<Type, object>();

        public TypedComponentContext Add<T>(T obj)
        {
            context.Add(typeof(T), obj);
            return this;
        }

        public T Get<T>()
        {
            if (context.TryGetValue(typeof(T), out var t)) return (T)t;
            throw new InvalidOperationException();
        }

        public bool TryGet<T>(out T result)
        {
            bool success = context.TryGetValue(typeof(T), out var value);
            if (success) result = (T)value;
            else result = default(T);
            return success;
        }

        public IEnumerable<T> AllImplementing<T>()
        {
            return context.Values.OfType<T>();
        }
    }
}
