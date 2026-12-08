using System.Drawing;

namespace TileOrnament
{
    public abstract class TileFactory
    {
        // Factory Method: подкласс определяет, объект какой формы создать.
        protected abstract Tile CreateTile(float x, float y, float side, Color color);

        public Tile Create(float x, float y, float side, Color color)
        {
            return CreateTile(x, y, side, color);
        }

        public static TileFactory ForShape(ShapeKind shape)
        {
            switch (shape)
            {
                case ShapeKind.Square: return new SquareTileFactory();
                case ShapeKind.Triangle: return new TriangleTileFactory();
                case ShapeKind.Hexagon: return new HexagonTileFactory();
                default: return new OctagonTileFactory();
            }
        }
    }
}
