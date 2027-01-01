using React.Core;
using System;

namespace React.Box
{
    public abstract class Element<S, E> : IElement<S>
        where E : Element<S, E>
        where S : class, IElementState
    {
        public IElementState Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
        {
            return Update(existing as S, renderContext, bounds, path);
        }

        public virtual S Update(S? existing, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            var constructor = typeof(S).GetConstructor(new Type[] { typeof(S), typeof(E), typeof(RenderContext), typeof(Bounds), typeof(ElementPathBuilder) });
            if (constructor == null) throw new InvalidOperationException($"{typeof(S)} has no public constructor that takes its existing state, its element, a render context, bounds and a path.");

            var result = (S)constructor.Invoke(new object?[] { existing, (E)this, context, bounds, path });
            if (result is IDisposable disposable)
            {
                context.Disposables.Add(disposable);
            }
            return result;
        }
    }
}
