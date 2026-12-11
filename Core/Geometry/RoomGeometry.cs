using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace TileOrnament
{
    public static class RoomGeometry
    {
        public static PointF[] GetPoints(RoomShape shape, float width, float height, float cutWidth, float cutHeight,
            IEnumerable<PointF> customPoints = null)
        {
            if (shape == RoomShape.Square) width = height = Math.Min(width, height);
            if (shape == RoomShape.LShape)
            {
                return new[] { new PointF(0, 0), new PointF(width, 0), new PointF(width, height),
                    new PointF(cutWidth, height), new PointF(cutWidth, cutHeight), new PointF(0, cutHeight) };
            }
            if (shape == RoomShape.CustomPolygon && customPoints != null)
                return customPoints.ToArray();
            return new[] { new PointF(0, 0), new PointF(width, 0), new PointF(width, height), new PointF(0, height) };
        }

        public static bool IsValid(RoomShape shape, int width, int height, int cutWidth, int cutHeight,
            IEnumerable<PointF> customPoints = null)
        {
            if (width < 100 || height < 100 || width > 2000 || height > 2000) return false;
            if (shape == RoomShape.LShape &&
                (cutWidth < 50 || cutHeight < 50 || cutWidth > width - 50 || cutHeight > height - 50)) return false;
            if (!Enum.IsDefined(typeof(RoomShape), shape)) return false;
            if (shape != RoomShape.CustomPolygon) return true;

            List<PointF> points = customPoints?.ToList();
            if (points == null || points.Count < 3 || points.Count > 20) return false;
            foreach (PointF point in points)
                if (float.IsNaN(point.X) || float.IsNaN(point.Y) || float.IsInfinity(point.X) || float.IsInfinity(point.Y) ||
                    point.X < 0 || point.Y < 0 || point.X > width || point.Y > height) return false;

            float minX = points.Min(point => point.X), maxX = points.Max(point => point.X);
            float minY = points.Min(point => point.Y), maxY = points.Max(point => point.Y);
            // Свободный контур должен иметь минимальные размеры, как и обычное помещение.
            if (maxX - minX < 100 || maxY - minY < 100) return false;

            double area = 0;
            for (int i = 0; i < points.Count; i++)
            {
                PointF a = points[i], b = points[(i + 1) % points.Count];
                if (DistanceSquared(a, b) < 0.0001) return false;
                area += a.X * b.Y - b.X * a.Y;
            }
            // area — удвоенная площадь по формуле Гаусса. Минимум 5000 см².
            if (Math.Abs(area) < 10000) return false;

            // Не разрешаем самопересекающийся контур: иначе обрезка плиток будет неоднозначной.
            for (int i = 0; i < points.Count; i++)
            {
                PointF a1 = points[i], a2 = points[(i + 1) % points.Count];
                for (int j = i + 1; j < points.Count; j++)
                {
                    // Соседние стороны законно встречаются в общей вершине.
                    if (j == i || j == (i + 1) % points.Count || i == (j + 1) % points.Count) continue;
                    PointF b1 = points[j], b2 = points[(j + 1) % points.Count];
                    if (SegmentsIntersect(a1, a2, b1, b2)) return false;
                }
            }
            return true;
        }

        static float DistanceSquared(PointF a, PointF b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        static bool SegmentsIntersect(PointF a, PointF b, PointF c, PointF d)
        {
            const float epsilon = 0.0001f;
            float abC = Cross(a, b, c), abD = Cross(a, b, d);
            float cdA = Cross(c, d, a), cdB = Cross(c, d, b);
            if (((abC > epsilon && abD < -epsilon) || (abC < -epsilon && abD > epsilon)) &&
                ((cdA > epsilon && cdB < -epsilon) || (cdA < -epsilon && cdB > epsilon))) return true;
            return Math.Abs(abC) <= epsilon && OnSegment(a, b, c) ||
                Math.Abs(abD) <= epsilon && OnSegment(a, b, d) ||
                Math.Abs(cdA) <= epsilon && OnSegment(c, d, a) ||
                Math.Abs(cdB) <= epsilon && OnSegment(c, d, b);
        }

        static float Cross(PointF a, PointF b, PointF p)
        {
            return (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
        }

        static bool OnSegment(PointF a, PointF b, PointF p)
        {
            const float epsilon = 0.0001f;
            return p.X >= Math.Min(a.X, b.X) - epsilon && p.X <= Math.Max(a.X, b.X) + epsilon &&
                p.Y >= Math.Min(a.Y, b.Y) - epsilon && p.Y <= Math.Max(a.Y, b.Y) + epsilon;
        }

        public static bool IntersectsTile(RoomShape shape, float width, float height, float cutWidth, float cutHeight,
            Tile tile, IEnumerable<PointF> customPoints = null)
        {
            PointF[] roomPoints = GetPoints(shape, width, height, cutWidth, cutHeight, customPoints);
            using (var roomPath = new GraphicsPath())
            using (var tilePath = new GraphicsPath())
            {
                roomPath.AddPolygon(roomPoints);
                tilePath.AddPolygon(tile.GetPoints());
                using (var visiblePart = new Region(tilePath))
                {
                    visiblePart.Intersect(roomPath);
                    using (var matrix = new Matrix())
                        return visiblePart.GetRegionScans(matrix).Length > 0;
                }
            }
        }

        public static bool ContainsPoint(RoomShape shape, float width, float height, float cutWidth, float cutHeight,
            PointF point, IEnumerable<PointF> customPoints = null)
        {
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(GetPoints(shape, width, height, cutWidth, cutHeight, customPoints));
                return path.IsVisible(point);
            }
        }
    }
}
