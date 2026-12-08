using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TileOrnament
{
    public partial class OrnamentForm : Form
    {
        // ---------- служебные методы ----------

        void SetMode(bool add)
        {
            addMode = add;
            btnAdd.Checked = add;
            btnSelect.Checked = !add;
            canvas.Cursor = add ? Cursors.Cross : Cursors.Default;
            UpdateStatus();
        }

        void UpdateTitle()
        {
            Text = title + (modified ? " *" : "");
        }

        void UpdateStatus()
        {
            lblInfo.Text = $"Помещение: {RoomShapeName(doc.RoomShape)} {doc.RoomWidth}×{doc.RoomHeight} см    Плиток: {doc.Tiles.Count}    Выделено: {selected.Count}    Режим: {(addMode ? "укладка" : "выбор")}";
        }

        string RoomShapeName(RoomShape shape)
        {
            switch (shape) { case RoomShape.Square: return "квадрат"; case RoomShape.LShape: return "Г-образное"; case RoomShape.CustomPolygon: return "свободный контур"; default: return "прямоугольное"; }
        }

        bool CanPlaceTiles(IEnumerable<Tile> moving, RoomShape roomShape, int roomWidth, int roomHeight,
            int cutWidth, int cutHeight, IEnumerable<PointF> customPoints)
        {
            List<Tile> movingTiles = moving.ToList();
            if (!RoomGeometry.IsValid(roomShape, roomWidth, roomHeight, cutWidth, cutHeight, customPoints)) return false;
            foreach (Tile tile in movingTiles)
                if (!RoomGeometry.IntersectsTile(roomShape, roomWidth, roomHeight, cutWidth, cutHeight, tile, customPoints)) return false;
            List<Tile> stationary = doc.Tiles.Where(t => !movingTiles.Contains(t)).ToList();
            return !TileGeometry.HasOverlaps(movingTiles, stationary, roomShape, roomWidth, roomHeight, cutWidth, cutHeight, customPoints);
        }

        bool CanPlaceSelection()
        {
            return CanPlaceTiles(selected, doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints);
        }

        void EditRoom()
        {
            using (var dlg = new RoomDialog(doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (!CanPlaceTiles(doc.Tiles, dlg.SelectedShape, dlg.WidthCm, dlg.HeightCm,
                        dlg.CutWidthCm, dlg.CutHeightCm, dlg.CustomPoints))
                    {
                        MessageBox.Show(this, "Новый контур некорректен или не пересекается с одной из плиток.", "Помещение");
                        return;
                    }
                    doc.RoomShape = dlg.SelectedShape; doc.RoomWidth = dlg.WidthCm; doc.RoomHeight = dlg.HeightCm;
                    doc.RoomCutWidth = dlg.CutWidthCm; doc.RoomCutHeight = dlg.CutHeightCm;
                    doc.RoomCustomPoints = dlg.CustomPoints;
                    FitCanvas(); Changed(); UpdateStatus();
                }
        }

        // Квадратик текущего цвета на кнопке «Цвет...»
        void UpdateColorButton()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(currentColor);
                g.DrawRectangle(Pens.Black, 0, 0, 15, 15);
            }
            Image old = btnColor.Image;
            btnColor.Image = bmp;
            old?.Dispose();
        }

        void ChooseColor()
        {
            using var dlg = new ColorDialog { Color = currentColor };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            currentColor = dlg.Color;
            UpdateColorButton();
        }

        // Вызывается после любого изменения орнамента
        void Changed()
        {
            modified = true;
            FitCanvas();
            UpdateTitle();
            UpdateStatus();
            canvas.Invalidate();
        }

        // Поле растёт, если плитки выходят за его край (тогда работает прокрутка)
        void FitCanvas()
        {
            int w = Math.Max(MinWidth, doc.RoomWidth + 200), h = Math.Max(MinHeight, doc.RoomHeight + 200);
            if (doc.Tiles.Count > 0)
            {
                RectangleF b = Ornament.GetBounds(doc.Tiles);
                w = Math.Max(w, (int)b.Right + 200);
                h = Math.Max(h, (int)b.Bottom + 200);
            }
            if (canvas.Width != w || canvas.Height != h) canvas.Size = new Size(w, h);
        }

        // Верхняя плитка под курсором (последняя в списке рисуется поверх остальных)
        Tile TileAt(Point p)
        {
            if (!RoomGeometry.ContainsPoint(doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, p, doc.RoomCustomPoints)) return null;
            for (int i = doc.Tiles.Count - 1; i >= 0; i--)
                if (doc.Tiles[i].Contains(p)) return doc.Tiles[i];
            return null;
        }

        // Плитка вместе со всей своей группой
        List<Tile> WithGroup(Tile t)
        {
            if (t.GroupId == 0) return new List<Tile> { t };
            return doc.Tiles.Where(x => x.GroupId == t.GroupId).ToList();
        }
    }
}
