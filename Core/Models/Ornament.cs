using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;

namespace TileOrnament
{
    public class Ornament
    {
        public const string Header = "TILES 1";   // первая строка файла
        public List<Tile> Tiles = new List<Tile>();
        public RoomShape RoomShape = RoomShape.Rectangle;
        public int RoomWidth = 500;  // условные сантиметры
        public int RoomHeight = 400;
        public int RoomCutWidth = 225;
        public int RoomCutHeight = 180;
        public List<PointF> RoomCustomPoints = new List<PointF>();

        // Свободный номер для новой группы
        public int NextGroupId()
        {
            int max = 0;
            foreach (Tile t in Tiles)
                if (t.GroupId > max) max = t.GroupId;
            return max + 1;
        }

        // Прямоугольник, в который помещаются все переданные плитки
        public static RectangleF GetBounds(IEnumerable<Tile> tiles)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (Tile t in tiles)
                foreach (PointF p in t.GetPoints())
                {
                    if (p.X < minX) minX = p.X;
                    if (p.Y < minY) minY = p.Y;
                    if (p.X > maxX) maxX = p.X;
                    if (p.Y > maxY) maxY = p.Y;
                }
            if (minX > maxX) return RectangleF.Empty;   // плиток нет
            return RectangleF.FromLTRB(minX, minY, maxX, maxY);
        }

        public void Save(string path)
        {
            var lines = new List<string> { Header };
            string customPoints = string.Join("|", RoomCustomPoints.Select(p =>
                p.X.ToString(CultureInfo.InvariantCulture) + "," + p.Y.ToString(CultureInfo.InvariantCulture)));
            lines.Add("ROOM2;" + RoomShape + ";" + RoomWidth + ";" + RoomHeight + ";" + RoomCutWidth + ";" + RoomCutHeight + ";" + customPoints);
            foreach (Tile t in Tiles) lines.Add(t.ToLine());
            File.WriteAllLines(path, lines);
        }

        public static Ornament Load(string path)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length == 0 || lines[0].Trim() != Header)
                throw new InvalidDataException("Это не файл орнамента.");
            var doc = new Ornament();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim() == "") continue;
                if (lines[i].StartsWith("ROOM2;", StringComparison.Ordinal))
                {
                    string[] room = lines[i].Split(';');
                    if (room.Length != 7) throw new FormatException("Неверные параметры контура помещения.");
                    doc.RoomShape = Enum.Parse<RoomShape>(room[1]);
                    doc.RoomWidth = int.Parse(room[2]);
                    doc.RoomHeight = int.Parse(room[3]);
                    doc.RoomCutWidth = int.Parse(room[4]);
                    doc.RoomCutHeight = int.Parse(room[5]);
                    doc.RoomCustomPoints.Clear();
                    if (!string.IsNullOrWhiteSpace(room[6]))
                        foreach (string pair in room[6].Split('|'))
                        {
                            string[] coordinates = pair.Split(',');
                            if (coordinates.Length != 2) throw new FormatException("Неверная вершина контура помещения.");
                            doc.RoomCustomPoints.Add(new PointF(
                                float.Parse(coordinates[0], CultureInfo.InvariantCulture),
                                float.Parse(coordinates[1], CultureInfo.InvariantCulture)));
                        }
                    continue;
                }
                if (lines[i].StartsWith("ROOM;", StringComparison.Ordinal))
                {
                    string[] room = lines[i].Split(';');
                    if (room.Length != 4 && room.Length != 5) throw new FormatException("Неверные параметры помещения.");
                    if (room.Length == 5)
                    {
                        doc.RoomShape = Enum.Parse<RoomShape>(room[2]);
                        doc.RoomWidth = int.Parse(room[3]);
                        doc.RoomHeight = int.Parse(room[4]);
                    }
                    else
                    {
                        doc.RoomWidth = int.Parse(room[2]);
                        doc.RoomHeight = int.Parse(room[3]);
                    }
                    continue;
                }
                doc.Tiles.Add(Tile.FromLine(lines[i].Trim()));
            }
            if (!RoomGeometry.IsValid(doc.RoomShape, doc.RoomWidth, doc.RoomHeight, doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints))
                throw new InvalidDataException("Неверные размеры или форма помещения.");
            foreach (Tile tile in doc.Tiles)
                if (!RoomGeometry.IntersectsTile(doc.RoomShape, doc.RoomWidth, doc.RoomHeight, doc.RoomCutWidth, doc.RoomCutHeight, tile, doc.RoomCustomPoints))
                    throw new InvalidDataException("Плитка находится вне помещения.");
            return doc;
        }
    }
}
