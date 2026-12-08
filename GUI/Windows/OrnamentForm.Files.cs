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
        // ---------- файл ----------

        public bool SaveDocument(bool saveAs)
        {
            if (saveAs || filePath == null)
            {
                using var dlg = new SaveFileDialog { Filter = MainForm.FileFilter, DefaultExt = "orn", FileName = title };
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                filePath = dlg.FileName;
                title = Path.GetFileName(filePath);
            }
            try
            {
                doc.Save(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сохранить файл:\n" + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            modified = false;
            UpdateTitle();
            return true;
        }

        void OrnamentForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!modified) return;
            DialogResult answer = MessageBox.Show(this, $"Сохранить изменения в «{title}»?", "Укладка плитки",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) e.Cancel = true;
            else if (answer == DialogResult.Yes && !SaveDocument(false)) e.Cancel = true;
        }
    }
}
