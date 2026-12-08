using System.Windows.Forms;

namespace TileOrnament
{
    public class CanvasPanel : Panel
    {
        public CanvasPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
