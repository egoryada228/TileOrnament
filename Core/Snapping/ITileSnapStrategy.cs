using System.Collections.Generic;
using System.Drawing;

namespace TileOrnament
{
    public interface ITileSnapStrategy
    {
        PointF GetOffset(IEnumerable<Tile> moving, IEnumerable<Tile> stationary);
    }
}
