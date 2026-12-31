using React.Core;
using System;

namespace React.Box
{
    public abstract class Element<S, E> : IElement<S>
        where E : Element<S, E>
        where S : class, IElementState
    {
        public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
        {
            return Update(existing as S, renderContext, bounds, path);
        }

        public virtual S Update(S? existing, RenderContext context, Bounds bounds, ElementPathBuilder path)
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
