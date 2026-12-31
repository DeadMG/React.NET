using System.Windows.Forms;

namespace React.Application
{
    // Replaces SharpDX's RenderForm, whose constructor loads an icon with BinaryFormatter.
    // .NET 9 removed BinaryFormatter, so RenderForm throws on startup.
    public class RenderWindow : Form
    {
        public RenderWindow(string title)
        {
            Text = title;
            ResizeRedraw = true;
            // Direct2D draws the whole window, so stop Windows Forms painting over it.
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
        }
    }
}
