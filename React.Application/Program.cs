using React.Box;
using React.Core;
using React.DirectRenderer;
using React.Redux;
using Redux.Box;
using SharpDX.Windows;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Windows.Forms;

namespace React.Application
{
    class Program
    {
        static void Main(string[] args)
        {
            using (var renderForm = new RenderWindow("React.NET sample"))
            {
                renderForm.ClientSize = new System.Drawing.Size(1280, 720);
                var bounds = new Bounds(x: 0, y: 0, width: renderForm.ClientSize.Width, height: renderForm.ClientSize.Height);
                var first = true;
                var eventSource = new RawInputEventSource(() => {
                    if (first)
                    {
                        first = false;
                        return renderForm.PointToClient(Cursor.Position);
                    }
                    if (renderForm.Focused) return renderForm.PointToClient(Cursor.Position);
                    return null;
                });
                
                using (var renderer = new Renderer(renderForm.Handle, bounds))
                {
                    var store = new Store<StoreState, StoreState>(
                        new StoreState { Clicked = false, TextBoxState = new TextState(new List<TextPiece> { new TextPiece("test", false) }, null) },
                        (state, action) => action);

                    var rootElement = new ReduxProviderElement<StoreState, StoreState>(store, RootComponent.CreateElement(null));
                    var backgroundUpdater = new QueuedUpdateContext(rootElement, renderer, null, bounds);
                    store.StateChanged += (existing, newState) => backgroundUpdater.OnNextUpdate(new StoreUpdateEvent<StoreState> { Previous = existing, Updated = newState });
                    eventSource.Mouse += backgroundUpdater.OnNextUpdate;
                    eventSource.Keyboard += backgroundUpdater.OnNextUpdate;
                    eventSource.MouseMove += backgroundUpdater.OnNextUpdate;
                    renderForm.Resize += (sender, _args) =>
                    {
                        //var newbounds = new Bounds(x: 0, y: 0, width: renderForm.ClientSize.Width, height: renderForm.ClientSize.Height);
                        //var resizeEvent = new ChangeEvent<ResizeState>(new ResizeState(bounds.Width, bounds.Height), new ResizeState(newbounds.Width, newbounds.Height));
                        //bounds = newbounds;
                        //backgroundUpdater.OnNextUpdate(resizeEvent);
                    };

                    RenderLoop.Run(renderForm, () =>
                    {
                        // TODO: Get rid of WinForms.
                        backgroundUpdater.RenderFrame().Wait();
                    });
                }
            }
        }
    }
}
