using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace React.Core
{
    public interface IComponentContext
    {
        T Get<T>() where T : notnull;
        bool TryGet<T>([MaybeNullWhen(false)] out T result) where T : notnull;

        IEnumerable<T> AllImplementing<T>();
    }
}
