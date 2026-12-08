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
        // ---------- рисование ----------

        void Canvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Масштаб модели: 1 условный сантиметр помещения = 1 пиксель поля.
            PointF[] room = RoomGeometry.GetPoints(doc.RoomShape, doc.RoomWidth, doc.RoomHeight,
                doc.RoomCutWidth, doc.RoomCutHeight, doc.RoomCustomPoints);
            using (var roomPath = new GraphicsPath())
            {
                roomPath.AddPolygon(room);
                using (var floor = new SolidBrush(Color.WhiteSmoke)) g.FillPath(floor, roomPath);
                GraphicsState state = g.Save();
                g.SetClip(roomPath, CombineMode.Intersect);
                foreach (Tile t in doc.Tiles)
                {
                    PointF[] pts = t.GetPoints();
                    using (var brush = new SolidBrush(t.Color)) g.FillPolygon(brush, pts);
                    g.DrawPolygon(Pens.DimGray, pts);
                }
                using (var selPen = new Pen(Color.Red, 3) { DashStyle = DashStyle.Dash })
                    foreach (Tile t in selected) g.DrawPolygon(selPen, t.GetPoints());
                g.Restore(state);
                using (var wall = new Pen(Color.SlateGray, 3)) g.DrawPath(wall, roomPath);
            }
        }
    }
}
