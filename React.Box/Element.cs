using React.Core;
using System;

namespace React.Box
{
    public abstract class Element<S, E> : IElement<S>
        where E : Element<S, E>
        where S : class, IElementState
    {
        public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds)
        {
            return Update(existing as S, renderContext, bounds);
        }

        public virtual S Update(S? existing, RenderContext context, Bounds bounds)
        {
            var result = (S)typeof(S).GetConstructor(new Type[] { typeof(S), typeof(E), typeof(RenderContext), typeof(Bounds) }).Invoke(new object[] { existing, (E)this, context, bounds });
            if (result is IDisposable)
            {
                context.Disposables.Add(result as IDisposable);
            }
            return result;
        }
    }
}
