using React.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace React.Box.ComponentContext
{
    public class TypedComponentContext : IComponentContext
    {
        private readonly Dictionary<Type, object> context = new Dictionary<Type, object>();

        public TypedComponentContext Add<T>(T obj) where T : notnull
        {
            context.Add(typeof(T), obj);
            return this;
        }

        public T Get<T>() where T : notnull
        {
            if (context.TryGetValue(typeof(T), out var t)) return (T)t;
            throw new InvalidOperationException();
        }

        public bool TryGet<T>([MaybeNullWhen(false)] out T result) where T : notnull
        {
            if (context.TryGetValue(typeof(T), out var value))
            {
                result = (T)value;
                return true;
            }

            result = default;
            return false;
        }

        public IEnumerable<T> AllImplementing<T>()
        {
            return context.Values.OfType<T>();
        }
    }
}
