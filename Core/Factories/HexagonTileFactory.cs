using System.Drawing;

namespace TileOrnament
{
    // Создаёт плитку конкретной геометрической формы для Factory Method.
    public sealed class HexagonTileFactory : TileFactory
    {
        protected override Tile CreateTile(float x, float y, float side, Color color)
        {
            return new Tile
            {
                Shape = ShapeKind.Hexagon,
                X = x,
                Y = y,
                Side = side,
                Color = color
            };
        }
    }
}
