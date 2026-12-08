using System.Drawing;

namespace TileOrnament
{
    // Создаёт плитку конкретной геометрической формы для Factory Method.
    public sealed class TriangleTileFactory : TileFactory
    {
        protected override Tile CreateTile(float x, float y, float side, Color color)
        {
            return new Tile
            {
                Shape = ShapeKind.Triangle,
                X = x,
                Y = y,
                Side = side,
                Color = color
            };
        }
    }
}
