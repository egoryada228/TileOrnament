using System;
using System.Drawing;
using System.Windows.Forms;

namespace TileOrnament
{
    public class ReplicateDialog : Form
    {
        NumericUpDown numCols, numRows, numStepX, numStepY;

        public int Cols { get { return (int)numCols.Value; } }
        public int Rows { get { return (int)numRows.Value; } }
        public float StepX { get { return (float)numStepX.Value; } }
        public float StepY { get { return (float)numStepY.Value; } }

        // по умолчанию шаг равен ширине и высоте выделенного фрагмента
        public ReplicateDialog(float stepX, float stepY)
        {
            Text = "Размножить выделенное";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(300, 175);

            numCols = AddRow("Столбцов (вместе с исходным):", 0, 1, 100, 3, 0);
            numRows = AddRow("Строк (вместе с исходным):", 1, 1, 100, 1, 0);
            numStepX = AddRow("Шаг по X, пикселей:", 2, 1, 2000, (decimal)Math.Round(stepX, 1), 1);
            numStepY = AddRow("Шаг по Y, пикселей:", 3, 1, 2000, (decimal)Math.Round(stepY, 1), 1);

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(120, 135), Width = 80 };
            var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Location = new Point(208, 135), Width = 80 };
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        NumericUpDown AddRow(string text, int row, decimal min, decimal max, decimal value, int decimals)
        {
            Controls.Add(new Label { Text = text, Location = new Point(12, 15 + row * 30), AutoSize = true });
            var n = new NumericUpDown
            {
                Location = new Point(210, 12 + row * 30),
                Width = 78,
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals
            };
            n.Value = Math.Max(min, Math.Min(max, value));
            Controls.Add(n);
            return n;
        }
    }
}
