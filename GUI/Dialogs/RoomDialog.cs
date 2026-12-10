using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace TileOrnament
{
    public class RoomDialog : Form
    {
        ComboBox shape;
        NumericUpDown width, height, cutWidth, cutHeight;
        TextBox customPoints;
        Label customPointsLabel;
        bool updatingCustomPoints, customPointsEdited;
        public RoomShape SelectedShape { get { return (RoomShape)shape.SelectedIndex; } }
        public int WidthCm { get { return (int)width.Value; } }
        public int HeightCm { get { return (int)height.Value; } }
        public int CutWidthCm { get { return (int)cutWidth.Value; } }
        public int CutHeightCm { get { return (int)cutHeight.Value; } }
        public List<PointF> CustomPoints { get { return ParseCustomPoints(); } }

        public RoomDialog(RoomShape roomShape, int roomWidth, int roomHeight, int roomCutWidth, int roomCutHeight,
            IEnumerable<PointF> roomCustomPoints)
        {
            Text = "Помещение"; FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(460, 330);
            MaximizeBox = MinimizeBox = false;
            shape = new ComboBox { Left = 155, Top = 12, Width = 285, DropDownStyle = ComboBoxStyle.DropDownList };
            shape.Items.AddRange(new object[] { "Прямоугольник", "Квадрат", "Г-образная", "Свободный контур" }); shape.SelectedIndex = (int)roomShape;
            width = MakeNumber(155, 100, 2000, roomWidth, 48); height = MakeNumber(155, 100, 2000, roomHeight, 78);
            cutWidth = MakeNumber(155, 50, Math.Max(50, roomWidth - 50), Math.Max(50, Math.Min(roomWidth - 50, roomCutWidth)), 108);
            cutHeight = MakeNumber(155, 50, Math.Max(50, roomHeight - 50), Math.Max(50, Math.Min(roomHeight - 50, roomCutHeight)), 138);
            Controls.Add(new Label { Text = "Форма помещения:", Left = 10, Top = 15, AutoSize = true }); Controls.Add(shape);
            Controls.Add(new Label { Text = "Ширина (см):", Left = 10, Top = 51, AutoSize = true }); Controls.Add(width);
            Controls.Add(new Label { Text = "Высота (см):", Left = 10, Top = 81, AutoSize = true }); Controls.Add(height);
            Controls.Add(new Label { Text = "Ширина выреза L (см):", Left = 10, Top = 111, AutoSize = true }); Controls.Add(cutWidth);
            Controls.Add(new Label { Text = "Высота выреза L (см):", Left = 10, Top = 141, AutoSize = true }); Controls.Add(cutHeight);
            customPointsLabel = new Label { Text = "Вершины свободного контура: x,y; x,y; ...", Left = 10, Top = 175, AutoSize = true };
            Controls.Add(customPointsLabel);
            customPoints = new TextBox { Left = 10, Top = 198, Width = 430, Height = 70, Multiline = true, ScrollBars = ScrollBars.Vertical };
            List<PointF> vertices = roomCustomPoints?.ToList() ?? new List<PointF>();
            customPointsEdited = roomShape == RoomShape.CustomPolygon && vertices.Count >= 3;
            updatingCustomPoints = true;
            customPoints.Text = FormatPoints(vertices.Count >= 3 ? vertices : RectanglePoints(roomWidth, roomHeight));
            updatingCustomPoints = false;
            customPoints.TextChanged += (s, e) => { if (!updatingCustomPoints) customPointsEdited = true; };
            Controls.Add(customPoints);
            shape.SelectedIndexChanged += (s, e) => UpdateControls();
            width.ValueChanged += (s, e) => { if (SelectedShape == RoomShape.Square) height.Value = width.Value; UpdateCutRanges(); UpdateDefaultPoints(); };
            height.ValueChanged += (s, e) => { UpdateCutRanges(); UpdateDefaultPoints(); };
            var ok = new Button { Text = "OK", Left = 270, Top = 290 };
            ok.Click += (s, e) =>
            {
                List<PointF> verticesNow;
                try { verticesNow = CustomPoints; }
                catch (Exception ex) { MessageBox.Show(this, "Проверьте формат вершин: " + ex.Message, "Контур помещения"); return; }
                if (!RoomGeometry.IsValid(SelectedShape, WidthCm, HeightCm, CutWidthCm, CutHeightCm, verticesNow))
                {
                    MessageBox.Show(this, "Проверьте размеры: свободный контур должен иметь ширину и высоту не менее 100 см, площадь не менее 5000 см², от 3 до 20 вершин внутри помещения и не иметь самопересечений.", "Контур помещения");
                    return;
                }
                DialogResult = DialogResult.OK;
            };
            var cancel = new Button { Text = "Отмена", Left = 355, Top = 290, DialogResult = DialogResult.Cancel };
            Controls.Add(ok); Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
            UpdateControls();
        }

        void UpdateControls()
        {
            height.Enabled = SelectedShape != RoomShape.Square;
            cutWidth.Enabled = cutHeight.Enabled = SelectedShape == RoomShape.LShape;
            customPoints.Enabled = customPoints.Visible = customPointsLabel.Visible = SelectedShape == RoomShape.CustomPolygon;
            if (SelectedShape == RoomShape.Square) height.Value = width.Value;
            UpdateCutRanges();
            UpdateDefaultPoints();
        }

        void UpdateCutRanges()
        {
            cutWidth.Maximum = Math.Max(cutWidth.Minimum, (decimal)WidthCm - 50);
            cutHeight.Maximum = Math.Max(cutHeight.Minimum, (decimal)HeightCm - 50);
            if (cutWidth.Value > cutWidth.Maximum) cutWidth.Value = cutWidth.Maximum;
            if (cutHeight.Value > cutHeight.Maximum) cutHeight.Value = cutHeight.Maximum;
        }

        void UpdateDefaultPoints()
        {
            if (customPointsEdited) return;
            updatingCustomPoints = true;
            customPoints.Text = FormatPoints(RectanglePoints(WidthCm, HeightCm));
            updatingCustomPoints = false;
        }

        static List<PointF> RectanglePoints(int w, int h)
        {
            return new List<PointF> { new PointF(0, 0), new PointF(w, 0), new PointF(w, h), new PointF(0, h) };
        }

        static string FormatPoints(IEnumerable<PointF> points)
        {
            return string.Join("; ", points.Select(p => p.X.ToString(CultureInfo.InvariantCulture) + "," + p.Y.ToString(CultureInfo.InvariantCulture)));
        }

        List<PointF> ParseCustomPoints()
        {
            var result = new List<PointF>();
            foreach (string pair in customPoints.Text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] coordinates = pair.Split(',');
                if (coordinates.Length != 2) throw new FormatException("используйте пары x,y, разделённые точкой с запятой");
                result.Add(new PointF(float.Parse(coordinates[0].Trim(), CultureInfo.InvariantCulture),
                    float.Parse(coordinates[1].Trim(), CultureInfo.InvariantCulture)));
            }
            return result;
        }

        NumericUpDown MakeNumber(int left, int min, int max, int value, int top)
        {
            return new NumericUpDown { Left = left, Top = top, Width = 160, Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)) };
        }
    }
}
