using React.Core;
using System;

namespace React.Box
{
    public abstract class Element<S, E> : IElement<S>
        where E : Element<S, E>
        where S : class, IElementState
    {
        public virtual S Update(IElementState? existing, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            var constructor = typeof(S).GetConstructor(new Type[] { typeof(S), typeof(E), typeof(RenderContext), typeof(Bounds), typeof(ElementPathBuilder) });
            if (constructor == null) throw new InvalidOperationException($"{typeof(S)} has no public constructor that takes its existing state, its element, a render context, bounds and a path.");

            var result = (S)constructor.Invoke(new object?[] { existing as S, (E)this, context, bounds, path });
            if (result is IDisposable disposable)
            {
                context.Disposables.Add(disposable);
            }
            return result;
        }
    }
}
