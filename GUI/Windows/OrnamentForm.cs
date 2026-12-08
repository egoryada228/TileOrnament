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
        const int MinWidth = 3000, MinHeight = 2000;   // минимальный размер поля

        Ornament doc;
        string filePath;          // null, пока орнамент ни разу не сохраняли
        string title;
        bool modified;
        bool addMode = true;      // true - укладка, false - выбор
        Color currentColor = Color.SteelBlue;
        List<Tile> selected = new List<Tile>();

        // перетаскивание мышью
        bool dragging, moved;
        Point lastMouse;
        Dictionary<Tile, PointF> dragStartPositions;

        CanvasPanel canvas;
        ToolStripButton btnAdd, btnSelect, btnColor, btnSnap;
        ToolStripComboBox cbShape, cbSide;
        ToolStripStatusLabel lblInfo, lblPos;

        public OrnamentForm(Ornament doc, string filePath, string title)
        {
            this.doc = doc;
            this.filePath = filePath;
            this.title = title;
            Size = new Size(900, 600);
            KeyPreview = true;   // окно первым получает нажатия клавиш

            // поле лежит внутри панели с прокруткой: если поле больше окна, появляются полосы прокрутки
            canvas = new CanvasPanel
            {
                Location = new Point(0, 0),
                Size = new Size(MinWidth, MinHeight),
                BackColor = Color.White,
                Cursor = Cursors.Cross
            };
            canvas.Paint += Canvas_Paint;
            canvas.MouseDown += Canvas_MouseDown;
            canvas.MouseMove += Canvas_MouseMove;
            canvas.MouseUp += Canvas_MouseUp;
            var scrollHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Gray };
            scrollHost.Controls.Add(canvas);

            // панель инструментов (кнопки переносятся на вторую строку, если не помещаются)
            var tools = new ToolStrip { LayoutStyle = ToolStripLayoutStyle.Flow };
            btnAdd = new ToolStripButton("Укладка", null, (s, e) => SetMode(true)) { Checked = true };
            btnSelect = new ToolStripButton("Выбор", null, (s, e) => SetMode(false));
            cbShape = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cbShape.Items.AddRange(new object[] { "Квадрат", "Треугольник", "Шестиугольник", "Восьмиугольник" });
            cbShape.SelectedIndex = 0;
            cbSide = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 60 };
            cbSide.Items.AddRange(new object[] { "20", "30", "40", "50", "60", "80" });
            cbSide.SelectedIndex = 2;
            btnColor = new ToolStripButton("Цвет...", null, (s, e) => ChooseColor());
            btnSnap = new ToolStripButton("Привязка") { CheckOnClick = true, Checked = true };

            tools.Items.AddRange(new ToolStripItem[]
            {
                btnAdd, btnSelect, new ToolStripSeparator(),
                new ToolStripLabel("Форма:"), cbShape,
                new ToolStripLabel("Сторона:"), cbSide,
                new ToolStripButton("Помещение...", null, (s, e) => EditRoom()),
                btnColor, btnSnap, new ToolStripSeparator(),
                new ToolStripButton("Покрасить", null, (s, e) => PaintSelection()),
                new ToolStripButton("Повернуть", null, (s, e) => RotateSelection(15)),
                new ToolStripButton("Сгруппировать", null, (s, e) => GroupSelection()),
                new ToolStripButton("Разгруппировать", null, (s, e) => UngroupSelection()),
                new ToolStripButton("Размножить...", null, (s, e) => ReplicateSelection()),
                new ToolStripButton("Удалить", null, (s, e) => DeleteSelection())
            });
            UpdateColorButton();

            // строка состояния
            var statusBar = new StatusStrip();
            lblInfo = new ToolStripStatusLabel();
            lblPos = new ToolStripStatusLabel();
            statusBar.Items.Add(lblInfo);
            statusBar.Items.Add(lblPos);

            Controls.Add(scrollHost);
            Controls.Add(tools);
            Controls.Add(statusBar);
            scrollHost.BringToFront();   // поле занимает место, оставшееся после панелей

            FormClosing += OrnamentForm_FormClosing;
            FitCanvas();
            UpdateTitle();
            UpdateStatus();
        }
    }
}
