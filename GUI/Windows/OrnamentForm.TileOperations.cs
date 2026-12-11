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
        // ---------- операции с плитками ----------

        void AddTile(Point p)
        {
            ShapeKind shape = (ShapeKind)cbShape.SelectedIndex;
            var t = TileFactory.ForShape(shape).Create(p.X, p.Y, float.Parse(cbSide.Text), currentColor);
            doc.Tiles.Add(t);
            selected.Clear();
            selected.Add(t);
            bool snapSucceeded = !btnSnap.Checked || SnapSelection();
            KeepOnField();
            if (!snapSucceeded || !CanPlaceSelection())
            {
                doc.Tiles.Remove(t); selected.Clear(); UpdateStatus(); canvas.Invalidate();
                MessageBox.Show(this, "В этой точке плитка выходит за границу комнаты или накладывается на соседнюю. Выберите другое место.", "Укладка плитки");
                return;
            }
            Changed();
        }

        // Сравниваем привязку к соседней плитке и к контуру комнаты.
        // Применяется ближайший вариант, который не создаёт наложений видимых частей плиток.
        bool SnapSelection()
        {
            if (selected.Count == 0) return true;

            // Приоритет у стены: если до контура близко, сначала убираем зазор у стены.
            var boundarySnap = new RoomBoundarySnapStrategy();
            PointF boundaryOffset = boundarySnap.GetOffset(selected, doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints);
            if (boundaryOffset.X != 0 || boundaryOffset.Y != 0)
            {
                MoveSelection(boundaryOffset);
                if (CanPlaceSelection()) return true;
                MoveSelection(new PointF(-boundaryOffset.X, -boundaryOffset.Y));
            }
            if (boundarySnap.IsTouchingBoundary(selected, doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints))
                return CanPlaceSelection();

            PointF tileOffset = new VertexSnapStrategy()
                .GetOffset(selected, doc.Tiles.Where(t => !selected.Contains(t)));
            if (tileOffset.X == 0 && tileOffset.Y == 0) return true;
            MoveSelection(tileOffset);
            if (CanPlaceSelection()) return true;
            MoveSelection(new PointF(-tileOffset.X, -tileOffset.Y));
            // Если точка привязки вызвала конфликт, оставляем исходное положение,
            // когда оно само по себе допустимо.
            return CanPlaceSelection();
        }

        void MoveSelection(PointF offset)
        {
            foreach (Tile t in selected) t.Move(offset.X, offset.Y);
        }

        // Не даём выделенным плиткам уйти за левый и верхний край поля
        void KeepOnField()
        {
            if (selected.Count == 0) return;
            RectangleF b = Ornament.GetBounds(selected);
            float dx = b.Left < 0 ? -b.Left : 0;
            float dy = b.Top < 0 ? -b.Top : 0;
            if (dx != 0 || dy != 0)
                foreach (Tile t in selected) t.Move(dx, dy);
        }

        void PaintSelection()
        {
            if (selected.Count == 0) return;
            foreach (Tile t in selected) t.Color = currentColor;
            Changed();
        }

        // Поворот выделения вокруг среднего из центров плиток
        void RotateSelection(float degrees)
        {
            if (selected.Count == 0) return;
            List<Tile> before = selected.Select(t => t.Clone()).ToList();
            float cx = selected.Average(t => t.X);
            float cy = selected.Average(t => t.Y);
            foreach (Tile t in selected) t.Rotate(cx, cy, degrees);
            KeepOnField();
            bool snapSucceeded = !btnSnap.Checked || SnapSelection();
            if (!snapSucceeded || !CanPlaceSelection())
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    selected[i].X = before[i].X; selected[i].Y = before[i].Y; selected[i].Angle = before[i].Angle;
                }
                MessageBox.Show(this, "Поворот выводит плитку за границу комнаты или накладывает её на соседнюю. Поворот отменён.", "Укладка плитки");
                canvas.Invalidate();
                return;
            }
            Changed();
        }

        void GroupSelection()
        {
            if (selected.Count < 2)
            {
                MessageBox.Show(this, "Выделите хотя бы две плитки (Ctrl+щелчок в режиме «Выбор»).", "Группа");
                return;
            }
            int id = doc.NextGroupId();
            foreach (Tile t in selected) t.GroupId = id;
            Changed();
        }

        void UngroupSelection()
        {
            if (selected.Count == 0) return;
            foreach (Tile t in selected) t.GroupId = 0;
            Changed();
        }

        // Копии плиток со сдвигом; группы в копиях получают новые номера
        List<Tile> CloneWithNewGroups(IEnumerable<Tile> source, float dx, float dy)
        {
            int nextGroupId = doc.NextGroupId();
            return CloneWithNewGroups(source, dx, dy, ref nextGroupId);
        }

        List<Tile> CloneWithNewGroups(IEnumerable<Tile> source, float dx, float dy, ref int nextGroupId)
        {
            var map = new Dictionary<int, int>();   // старый номер группы -> новый
            var result = new List<Tile>();
            foreach (Tile t in source)
            {
                Tile c = t.Clone();
                c.Move(dx, dy);
                if (t.GroupId != 0)
                {
                    if (!map.ContainsKey(t.GroupId)) map[t.GroupId] = nextGroupId++;
                    c.GroupId = map[t.GroupId];
                }
                result.Add(c);
            }
            return result;
        }

        // Размножение: выделенное повторяется сеткой столбцы x строки с заданным шагом
        void ReplicateSelection()
        {
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Сначала выделите плитку или группу.", "Размножить");
                return;
            }
            RectangleF b = Ornament.GetBounds(selected);
            using var dlg = new ReplicateDialog(b.Width, b.Height);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            List<Tile> original = selected.ToList();
            var copiesToAdd = new List<Tile>();
            int nextGroupId = doc.NextGroupId();
            for (int r = 0; r < dlg.Rows; r++)
                for (int c = 0; c < dlg.Cols; c++)
                {
                    if (r == 0 && c == 0) continue;   // исходная плитка уже на месте
                    copiesToAdd.AddRange(CloneWithNewGroups(original, c * dlg.StepX, r * dlg.StepY, ref nextGroupId));
                }

            if (copiesToAdd.Count == 0) return;

            // Проверяем всю сетку целиком. Так операция либо создаёт все копии,
            // либо не меняет орнамент: частично размноженные ряды не остаются.
            if (!CanPlaceTiles(copiesToAdd, doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints))
            {
                MessageBox.Show(this,
                    "Копии выходят за границу помещения или накладываются на плитки. " +
                    "Измените количество копий или шаг между ними.",
                    "Размножить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            doc.Tiles.AddRange(copiesToAdd);
            Changed();
        }

        public void DeleteSelection()
        {
            if (selected.Count == 0) return;
            doc.Tiles.RemoveAll(t => selected.Contains(t));
            selected.Clear();
            Changed();
        }

        public void SelectAll()
        {
            selected = doc.Tiles.ToList();
            UpdateStatus();
            canvas.Invalidate();
        }

        public void CopySelection()
        {
            if (selected.Count == 0) return;
            Program.TileClipboard = selected.Select(t => t.Clone()).ToList();
        }

        // Вставка из общего буфера (можно в другое окно); вставленное сдвигается на 20 пикселей и выделяется
        public void PasteClipboard()
        {
            if (Program.TileClipboard.Count == 0) return;
            List<Tile> copies = CloneWithNewGroups(Program.TileClipboard, 20, 20);
            if (!CanPlaceTiles(copies, doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints))
            {
                MessageBox.Show(this, "Скопированный фрагмент выходит за границу комнаты или накладывается на уже уложенные плитки.", "Укладка плитки");
                return;
            }
            doc.Tiles.AddRange(copies);
            selected = copies;
            bool snapSucceeded = !btnSnap.Checked || SnapSelection();
            if (!snapSucceeded || !CanPlaceSelection())
            {
                doc.Tiles.RemoveAll(t => copies.Contains(t));
                selected.Clear();
                MessageBox.Show(this, "Скопированный фрагмент не помещается рядом с выбранными плитками или границей комнаты.", "Укладка плитки");
                return;
            }
            Changed();
        }
    }
}
