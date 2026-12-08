using System;
using System.Collections.Generic;
using System.Drawing;

namespace TileOrnament
{
    public sealed class RoomBoundarySnapStrategy : IRoomBoundarySnapStrategy
    {
        const float TouchTolerance = 0.05f;

        // Находит ближайший перенос, который совмещает вершину плитки с контуром комнаты.
        // Порог равен радиусу описанной окружности, чтобы привязка работала и у углов.
        public PointF GetOffset(IEnumerable<Tile> moving, RoomShape roomShape, float roomWidth, float roomHeight, float cutWidth, float cutHeight,
            IEnumerable<PointF> customPoints = null)
        {
            PointF[] boundary = RoomGeometry.GetPoints(roomShape, roomWidth, roomHeight, cutWidth, cutHeight, customPoints);
            float bestDistance = float.MaxValue;
            PointF bestOffset = PointF.Empty;

            foreach (Tile tile in moving)
            {
                PointF[] tilePoints = tile.GetPoints();
                for (int i = 0; i < tilePoints.Length; i++)
                {
                    PointF vertex = tilePoints[i];
                    for (int j = 0; j < boundary.Length; j++)
                    {
                        PointF a = boundary[j];
                        PointF b = boundary[(j + 1) % boundary.Length];
                        float edgeX = b.X - a.X, edgeY = b.Y - a.Y;
                        float lengthSquared = edgeX * edgeX + edgeY * edgeY;
                        if (lengthSquared == 0) continue;

                        float projection = ((vertex.X - a.X) * edgeX + (vertex.Y - a.Y) * edgeY) / lengthSquared;
                        projection = Math.Max(0, Math.Min(1, projection));
                        float nearestX = a.X + projection * edgeX;
                        float nearestY = a.Y + projection * edgeY;
                        float offsetX = nearestX - vertex.X, offsetY = nearestY - vertex.Y;
                        float distance = (float)Math.Sqrt(offsetX * offsetX + offsetY * offsetY);
                        float snapRadius = (float)(tile.Side / (2 * Math.Sin(Math.PI / tile.SidesCount)));
                        if (distance <= snapRadius && distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestOffset = new PointF(offsetX, offsetY);
                        }
                    }
                }
            }
            return bestOffset;
        }

        public bool IsTouchingBoundary(IEnumerable<Tile> moving, RoomShape roomShape, float roomWidth, float roomHeight, float cutWidth, float cutHeight,
            IEnumerable<PointF> customPoints = null)
        {
            PointF[] boundary = RoomGeometry.GetPoints(roomShape, roomWidth, roomHeight, cutWidth, cutHeight, customPoints);
            foreach (Tile tile in moving)
                foreach (PointF vertex in tile.GetPoints())
                    for (int j = 0; j < boundary.Length; j++)
                    {
                        PointF a = boundary[j], b = boundary[(j + 1) % boundary.Length];
                        float edgeX = b.X - a.X, edgeY = b.Y - a.Y;
                        float lengthSquared = edgeX * edgeX + edgeY * edgeY;
                        if (lengthSquared == 0) continue;
                        float projection = ((vertex.X - a.X) * edgeX + (vertex.Y - a.Y) * edgeY) / lengthSquared;
                        projection = Math.Max(0, Math.Min(1, projection));
                        float dx = vertex.X - (a.X + projection * edgeX);
                        float dy = vertex.Y - (a.Y + projection * edgeY);
                        if (dx * dx + dy * dy <= TouchTolerance * TouchTolerance) return true;
                    }
            return false;
        }
    }
}
