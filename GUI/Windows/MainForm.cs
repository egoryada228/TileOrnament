using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TileOrnament
{
    public class MainForm : Form
    {
        public const string FileFilter = "Орнамент (*.orn)|*.orn|Все файлы (*.*)|*.*";
        int windowCounter = 0;

        public MainForm()
        {
            Text = "Укладка плитки";
            Size = new Size(1200, 800);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            IsMdiContainer = true;

            var menu = new MenuStrip();

            var fileMenu = new ToolStripMenuItem("Файл");
            fileMenu.DropDownItems.Add(MakeItem("Новый", Keys.Control | Keys.N, (s, e) => NewWindow()));
            fileMenu.DropDownItems.Add(MakeItem("Открыть...", Keys.Control | Keys.O, (s, e) => OpenFile()));
            fileMenu.DropDownItems.Add(MakeItem("Сохранить", Keys.Control | Keys.S, (s, e) => Active()?.SaveDocument(false)));
            fileMenu.DropDownItems.Add(MakeItem("Сохранить как...", Keys.None, (s, e) => Active()?.SaveDocument(true)));
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(MakeItem("Выход", Keys.None, (s, e) => Close()));

            var editMenu = new ToolStripMenuItem("Правка");
            editMenu.DropDownItems.Add(MakeItem("Копировать", Keys.Control | Keys.C, (s, e) => Active()?.CopySelection()));
            editMenu.DropDownItems.Add(MakeItem("Вставить", Keys.Control | Keys.V, (s, e) => Active()?.PasteClipboard()));
            editMenu.DropDownItems.Add(MakeItem("Выделить всё", Keys.Control | Keys.A, (s, e) => Active()?.SelectAll()));
            var deleteItem = MakeItem("Удалить", Keys.None, (s, e) => Active()?.DeleteSelection());
            deleteItem.ShortcutKeyDisplayString = "Del";   // саму клавишу Del обрабатывает окно орнамента
            editMenu.DropDownItems.Add(deleteItem);

            var windowMenu = new ToolStripMenuItem("Окно");
            windowMenu.DropDownItems.Add(MakeItem("Каскадом", Keys.None, (s, e) => LayoutMdi(MdiLayout.Cascade)));
            windowMenu.DropDownItems.Add(MakeItem("Рядом", Keys.None, (s, e) => LayoutMdi(MdiLayout.TileVertical)));
            menu.MdiWindowListItem = windowMenu;   // сюда автоматически добавляется список открытых окон

            menu.Items.Add(fileMenu);
            menu.Items.Add(editMenu);
            menu.Items.Add(windowMenu);
            MainMenuStrip = menu;
            Controls.Add(menu);

            // при запуске сразу открываем пустой орнамент
            Load += (s, e) => NewWindow();
        }

        ToolStripMenuItem MakeItem(string text, Keys keys, EventHandler click)
        {
            var item = new ToolStripMenuItem(text, null, click);
            if (keys != Keys.None) item.ShortcutKeys = keys;
            return item;
        }

        // Активное окно с орнаментом (или null, если окон нет)
        OrnamentForm Active()
        {
            return ActiveMdiChild as OrnamentForm;
        }

        void NewWindow()
        {
            windowCounter++;
            ShowChild(new OrnamentForm(new Ornament(), null, "Орнамент " + windowCounter));
        }

        void OpenFile()
        {
            using var dlg = new OpenFileDialog { Filter = FileFilter };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                Ornament doc = Ornament.Load(dlg.FileName);
                ShowChild(new OrnamentForm(doc, dlg.FileName, Path.GetFileName(dlg.FileName)));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть файл:\n" + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ShowChild(OrnamentForm f)
        {
            f.MdiParent = this;
            f.Show();
        }
    }
}
