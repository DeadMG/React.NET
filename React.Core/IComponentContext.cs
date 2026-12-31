using System.Collections.Generic;

namespace React.Core
{
    public interface IComponentContext
    {
        T Get<T>();
        bool TryGet<T>(out T result);

        IEnumerable<T> AllImplementing<T>();
    }
}
