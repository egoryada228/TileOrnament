using System.Collections.Generic;
using System.Drawing;

namespace TileOrnament
{
    public interface IRoomBoundarySnapStrategy
    {
        PointF GetOffset(IEnumerable<Tile> moving, RoomShape roomShape, float roomWidth, float roomHeight, float cutWidth, float cutHeight, IEnumerable<PointF> customPoints = null);
        bool IsTouchingBoundary(IEnumerable<Tile> moving, RoomShape roomShape, float roomWidth, float roomHeight, float cutWidth, float cutHeight, IEnumerable<PointF> customPoints = null);
    }
}
