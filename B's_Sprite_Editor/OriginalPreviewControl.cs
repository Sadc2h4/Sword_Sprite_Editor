using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace B_s_Sprite_Editor
{
    [DefaultProperty(nameof(Image))]
    [DesignerCategory("Code")]
    public class OriginalPreviewControl : Control
    {
        private Image _image;

        // ===== 公開プロパティ =====

        [Browsable(true)]
        [Category("Appearance")]
        public Image Image
        {
            get => _image;
            set { _image = value; Invalidate(); }
        }

        [Browsable(true)]
        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowCheckerboard { get; set; } = true;

        [Browsable(true)]
        [Category("Appearance")]
        [DefaultValue(8)]
        public int CheckerSize { get; set; } = 8;

        [Browsable(true)]
        [Category("Behavior")]
        [DefaultValue(true)]
        public bool SnapIntegerScale { get; set; } = true; // 拡大時は整数倍にスナップ

        public OriginalPreviewControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Gainsboro;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;

            // 背景（チェッカー）
            if (ShowCheckerboard)
                DrawChecker(g, ClientRectangle, CheckerSize, Color.FromArgb(220, 220, 220), Color.FromArgb(180, 180, 180));
            else
                using (var b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);

            if (_image != null)
            {
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.CompositingMode = CompositingMode.SourceOver;   // 透過は下地（チェッカー）と合成
                g.CompositingQuality  = CompositingQuality.HighSpeed; 

                // パディングを考慮した描画領域
                var inner = Rectangle.Inflate(ClientRectangle, -Padding.Left - Padding.Right, -Padding.Top - Padding.Bottom);
                inner.Offset(Padding.Left, Padding.Top);
                if (inner.Width <= 0 || inner.Height <= 0) return;

                // アスペクト比を保ってフィットさせる，それのマンだ
                float sx = inner.Width / (float)_image.Width;
                float sy = inner.Height / (float)_image.Height;
                float scale = Math.Min(sx, sy);

                // 拡大時のみ整数倍スナップ（縮小はそのまま：Nearest で十分くっきり）
                if (SnapIntegerScale && scale > 1f)
                    scale = (float)Math.Max(1, Math.Floor(scale));

                int dw = Math.Max(1, (int)Math.Round(_image.Width * scale));
                int dh = Math.Max(1, (int)Math.Round(_image.Height * scale));
                int dx = inner.X + (inner.Width - dw) / 2;
                int dy = inner.Y + (inner.Height - dh) / 2;

                var dest = new Rectangle(dx, dy, dw, dh);
                g.DrawImage(_image, dest, new Rectangle(0, 0, _image.Width, _image.Height), GraphicsUnit.Pixel);
            }

            // 外枠
            ControlPaint.DrawBorder(g, ClientRectangle, Color.DimGray, ButtonBorderStyle.Solid);
        }

        private static void DrawChecker(Graphics g, Rectangle rect, int size, Color c1, Color c2)
        {
            using (var b1 = new SolidBrush(c1))
            using (var b2 = new SolidBrush(c2))
            {
                for (int y = rect.Top; y < rect.Bottom; y += size)
                {
                    for (int x = rect.Left; x < rect.Right; x += size)
                    {
                        bool alt = ((x - rect.Left) / size + (y - rect.Top) / size) % 2 == 0;
                        g.FillRectangle(alt ? (Brush)b1 : (Brush)b2, new Rectangle(x, y, size, size));
                    }
                }
            }
        }

    }
}
