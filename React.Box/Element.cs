using React.Core;
using System;

namespace React.Box
{
    public abstract class Element<S, E> : IElement<S>
        where E : Element<S, E>
        where S : class, IElementState
    {
        public IElementState Update(IElementState existing, ElementPathBuilder path, RenderContext renderContext, Bounds bounds)
        {
            return Update(existing as S, path, renderContext, bounds);
        }

        public virtual S Update(S? existing, ElementPathBuilder path, RenderContext context, Bounds bounds)
        {
            var result = (S)typeof(S).GetConstructor(new Type[] { typeof(S), typeof(E), typeof(RenderContext), typeof(Bounds), typeof(ElementPathBuilder) }).Invoke(new object[] { existing, (E)this, context, bounds, path });
            if (result is IDisposable)
            {
                context.Disposables.Add(result as IDisposable);
            }
            return result;
        }
    }
}
