using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TileOrnament
{
    static class Program
    {
        // Общий буфер для копирования плиток между окнами.
        public static List<Tile> TileClipboard = new List<Tile>();

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
