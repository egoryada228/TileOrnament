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
        // ---------- мышь ----------

        void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Tile hit = TileAt(e.Location);
            bool ctrl = (ModifierKeys & Keys.Control) == Keys.Control;

            if (hit == null)
            {
                // щелчок по пустому месту: в режиме укладки кладём плитку, иначе снимаем выделение
                if (addMode && !ctrl) AddTile(e.Location);
                else if (!ctrl) selected.Clear();
                UpdateStatus();
                canvas.Invalidate();
                return;
            }

            List<Tile> part = WithGroup(hit);
            if (ctrl)
            {
                // Ctrl+щелчок добавляет плитку (группу) к выделению или убирает из него
                if (selected.Contains(hit)) selected.RemoveAll(t => part.Contains(t));
                else selected.AddRange(part.Where(t => !selected.Contains(t)).ToList());
            }
            else if (!selected.Contains(hit))
            {
                selected.Clear();
                selected.AddRange(part);
            }

            dragging = selected.Contains(hit);
            moved = false;
            lastMouse = e.Location;
            dragStartPositions = dragging ? selected.ToDictionary(t => t, t => new PointF(t.X, t.Y)) : null;
            UpdateStatus();
            canvas.Invalidate();
        }

        void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            lblPos.Text = $"X={e.X}  Y={e.Y}";
            if (!dragging) return;
            int dx = e.X - lastMouse.X, dy = e.Y - lastMouse.Y;
            if (dx == 0 && dy == 0) return;
            MoveSelectionWithinValidArea(dx, dy);
            lastMouse = e.Location;
            moved = true;
            canvas.Invalidate();
        }

        void MoveSelectionWithinValidArea(float dx, float dy)
        {
            if (selected.Count == 0) return;
            var start = selected.ToDictionary(t => t, t => new PointF(t.X, t.Y));

            Action<float> setOffset = fraction =>
            {
                foreach (var pair in start)
                {
                    pair.Key.X = pair.Value.X + dx * fraction;
                    pair.Key.Y = pair.Value.Y + dy * fraction;
                }
            };

            // Сначала пробуем весь шаг мыши. Если он пересекает стену или другую
            // плитку, ищем последнюю допустимую точку на этом отрезке.
            setOffset(1);
            if (CanPlaceSelection()) return;
            setOffset(0);

            float low = 0, high = 1;
            for (int i = 0; i < 14; i++)
            {
                float middle = (low + high) / 2;
                setOffset(middle);
                bool valid = CanPlaceSelection();
                setOffset(0);
                if (valid) low = middle;
                else high = middle;
            }

            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float safeFraction = distance <= 0.5f ? 0 : Math.Max(0, low - 0.5f / distance);
            setOffset(safeFraction);
        }

        void Canvas_MouseUp(object sender, MouseEventArgs e)
        {
            if (dragging && moved)
            {
                bool snapSucceeded = !btnSnap.Checked || SnapSelection();
                KeepOnField();
                if (snapSucceeded && CanPlaceSelection())
                    Changed();
                else
                {
                    foreach (var pair in dragStartPositions) { pair.Key.X = pair.Value.X; pair.Key.Y = pair.Value.Y; }
                    MessageBox.Show(this, "Перемещение создаёт выход за границу комнаты или наложение плиток. Перемещение отменено.", "Укладка плитки");
                    canvas.Invalidate();
                }
            }
            dragging = false;
        }


        // ---------- клавиатура ----------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control) return;   // сочетания с Ctrl обрабатывает меню главного окна
            switch (e.KeyCode)
            {
                case Keys.Delete:
                    DeleteSelection();
                    break;
                case Keys.R:
                    RotateSelection(e.Shift ? -15 : 15);   // R - по часовой, Shift+R - против
                    break;
                case Keys.Escape:
                    selected.Clear();
                    UpdateStatus();
                    canvas.Invalidate();
                    break;
                default:
                    return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }
}
