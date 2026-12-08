using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace TileOrnament
{
    public class Tile
    {
        public ShapeKind Shape;
        public float X, Y;                      // центр плитки на поле, пиксели
        public float Side = 40;                 // длина стороны, пиксели
        public float Angle;                     // угол поворота, градусы
        public Color Color = Color.SteelBlue;
        public int GroupId;                     // номер группы, 0 - плитка не в группе

        // Число сторон многоугольника
        public int SidesCount
        {
            get
            {
                switch (Shape)
                {
                    case ShapeKind.Triangle: return 3;
                    case ShapeKind.Square: return 4;
                    case ShapeKind.Hexagon: return 6;
                    default: return 8;
                }
            }
        }

        // Вершины многоугольника с учётом положения и поворота.
        // У всех форм одинаковая длина стороны, поэтому они стыкуются друг с другом.
        public PointF[] GetPoints()
        {
            int n = SidesCount;
            // радиус описанной окружности правильного n-угольника со стороной Side
            double r = Side / (2 * Math.Sin(Math.PI / n));
            // начальный угол: треугольник вершиной вверх, у остальных фигур верхняя сторона горизонтальна
            double start = -90 + (n % 2 == 0 ? 180.0 / n : 0) + Angle;
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                double a = (start + 360.0 * i / n) * Math.PI / 180;
                pts[i] = new PointF((float)(X + r * Math.Cos(a)), (float)(Y + r * Math.Sin(a)));
            }
            return pts;
        }

        // Попадает ли точка внутрь плитки
        public bool Contains(PointF p)
        {
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(GetPoints());
                return path.IsVisible(p);
            }
        }

        public void Move(float dx, float dy)
        {
            X += dx;
            Y += dy;
        }

        // Поворот плитки вокруг точки (cx, cy): поворачивается и центр, и сама плитка
        public void Rotate(float cx, float cy, float degrees)
        {
            double a = degrees * Math.PI / 180;
            double dx = X - cx, dy = Y - cy;
            X = (float)(cx + dx * Math.Cos(a) - dy * Math.Sin(a));
            Y = (float)(cy + dx * Math.Sin(a) + dy * Math.Cos(a));
            Angle = (Angle + degrees) % 360;
            if (Angle < 0) Angle += 360;
        }

        public Tile Clone()
        {
            return (Tile)MemberwiseClone();
        }

        // Строка для файла: Форма;X;Y;Сторона;Угол;Цвет ARGB;Группа
        public string ToLine()
        {
            return string.Join(";", Shape.ToString(), F(X), F(Y), F(Side), F(Angle),
                Color.ToArgb().ToString(), GroupId.ToString());
        }

        // Округление до сотых; + 0.0 убирает "-0" при записи
        static string F(float v)
        {
            return (Math.Round(v, 2) + 0.0).ToString(CultureInfo.InvariantCulture);
        }

        public static Tile FromLine(string line)
        {
            string[] p = line.Split(';');
            if (p.Length != 7) throw new FormatException("Неверная строка в файле: " + line);
            var c = CultureInfo.InvariantCulture;
            return new Tile
            {
                Shape = Enum.Parse<ShapeKind>(p[0]),
                X = float.Parse(p[1], c),
                Y = float.Parse(p[2], c),
                Side = float.Parse(p[3], c),
                Angle = float.Parse(p[4], c),
                Color = Color.FromArgb(int.Parse(p[5])),
                GroupId = int.Parse(p[6])
            };
        }
    }
}
