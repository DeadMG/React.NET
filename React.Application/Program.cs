using React.Box;
using React.Core;
using React.DirectRenderer;
using React.Redux;
using Redux.Box;
using SharpDX.Windows;
using System;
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
                    var store = new Store<StoreState, Func<StoreState, StoreState>>(
                        new StoreState 
                        { 
                            Clicked = false, 
                            TextBoxState = new TextState(new List<TextPiece> { new TextPiece("test", false) }, null),
                            SecondTextBoxState = new TextState(new List<TextPiece> { new TextPiece("second", false) }, null)
                        },
                        (state, action) => action(state));

                    var rootElement = new ReduxProviderElement<StoreState, Func<StoreState, StoreState>>(store, RootComponent.CreateElement(null));
                    var backgroundUpdater = new QueuedUpdateContext(rootElement, renderer, null, bounds);
                    store.StateChanged += (existing, newState) => backgroundUpdater.OnNextUpdate(new StoreUpdateEvent<StoreState> { Previous = existing, Updated = newState });
                    eventSource.Mouse += backgroundUpdater.OnNextUpdate;
                    eventSource.Keyboard += backgroundUpdater.OnNextUpdate;
                    eventSource.MouseMove += backgroundUpdater.OnNextUpdate;
                    renderForm.Resize += (sender, _args) =>
                    {
                        bounds = new Bounds(x: 0, y: 0, width: renderForm.ClientSize.Width, height: renderForm.ClientSize.Height);
                    };

                    RenderLoop.Run(renderForm, () =>
                    {
                        // TODO: Get rid of WinForms.
                        backgroundUpdater.RenderFrame(bounds).Wait();
                    });
                }
            }
        }
    }
}
