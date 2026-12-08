using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TileOrnament
{
    public static class TileGeometry
    {
        // Сравниваются видимые части плиток внутри комнаты; касание по линии не считается наложением.
        public static bool Overlaps(RoomShape shape, float width, float height, float cutWidth, float cutHeight,
            Tile first, Tile second, IEnumerable<PointF> customPoints = null)
        {
            PointF[] roomPoints = RoomGeometry.GetPoints(shape, width, height, cutWidth, cutHeight, customPoints);
            using (var firstPath = new GraphicsPath())
            using (var secondPath = new GraphicsPath())
            using (var roomPath = new GraphicsPath())
            {
                firstPath.AddPolygon(first.GetPoints());
                secondPath.AddPolygon(second.GetPoints());
                roomPath.AddPolygon(roomPoints);
                using (var intersection = new Region(firstPath))
                {
                    intersection.Intersect(secondPath);
                    intersection.Intersect(roomPath);
                    using (var matrix = new Matrix())
                        return intersection.GetRegionScans(matrix).Length > 0;
                }
            }
        }

        public static bool HasOverlaps(IEnumerable<Tile> moving, IEnumerable<Tile> stationary,
            RoomShape shape, float width, float height, float cutWidth, float cutHeight, IEnumerable<PointF> customPoints = null)
        {
            List<Tile> movingTiles = new List<Tile>(moving);
            List<Tile> stationaryTiles = new List<Tile>(stationary);
            for (int i = 0; i < movingTiles.Count; i++)
            {
                for (int j = i + 1; j < movingTiles.Count; j++)
                    if (Overlaps(shape, width, height, cutWidth, cutHeight, movingTiles[i], movingTiles[j], customPoints)) return true;
                foreach (Tile other in stationaryTiles)
                    if (Overlaps(shape, width, height, cutWidth, cutHeight, movingTiles[i], other, customPoints)) return true;
            }
            return false;
        }
    }
}
