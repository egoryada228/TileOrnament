using System;
using System.Collections.Generic;
using System.Drawing;

namespace TileOrnament
{
    public sealed class VertexSnapStrategy : ITileSnapStrategy
    {
        public PointF GetOffset(IEnumerable<Tile> moving, IEnumerable<Tile> stationary)
        {
            float best = float.MaxValue, dx = 0, dy = 0;
            foreach (Tile t in moving)
                foreach (PointF p in t.GetPoints())
                    foreach (Tile other in stationary)
                        foreach (PointF q in other.GetPoints())
                        {
                            float x = q.X - p.X, y = q.Y - p.Y;
                            float d = (float)Math.Sqrt(x * x + y * y);
                            if (d < best && d <= t.Side / 2) { best = d; dx = x; dy = y; }
                        }
            return new PointF(dx, dy);
        }
    }
}
