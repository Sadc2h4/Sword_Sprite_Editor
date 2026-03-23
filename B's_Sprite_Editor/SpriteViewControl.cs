using B_s_Sprite_Editor;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

public sealed class SpriteViewControl : ScrollableControl
{
    //-----------------------------------------------------------------------------------------
    // 読込画像を拡大して格子をつけて表示
    //-----------------------------------------------------------------------------------------

    // 市松（チェッカー）背景
    private TextureBrush _checkerBrush;
    private int _checkerSize = 8; // 1マスのサイズ(ピクセル)
    private Color _chk1 = Color.FromArgb(220, 220, 220);
    private Color _chk2 = Color.FromArgb(180, 180, 180);

    // 表示する元画像（減色後を Bitmap 化したものを渡す想定）
    private Bitmap _imageSource;
    public Bitmap ImageSource
    {
        get => _imageSource;
        set
        {
            if (_imageSource == value) return;
            _imageSource = value;
            UpdateScrollArea();   // ← ここでスクロール領域を更新
            Invalidate();
        }
    }

    public bool ShowGrid { get; set; } = true;

    private int _pixelSize = 6;
    public int PixelSize
    {
        get => _pixelSize;
        set
        {
            int v = Math.Max(1, value);
            if (_pixelSize == v) return;
            _pixelSize = v;

            // チェッカーのマスも追従
            _checkerSize = Math.Max(4, _pixelSize / 2);
            RebuildCheckerBrush();
            UpdateScrollArea();
            Invalidate();
        }
    }

    // 行ハイライト
    private bool _showRowHighlight = false;
    private int _highlightRow = -1;

    public bool ShowRowHighlight
    {
        get => _showRowHighlight;
        set { if (_showRowHighlight == value) return; _showRowHighlight = value; Invalidate(); }
    }

    // 0始まりの行番号、範囲外(-1)で非表示
    public int HighlightRow
    {
        get => _highlightRow;
        set { if (_highlightRow == value) return; _highlightRow = value; Invalidate(); }
    }

    public Color RowHighlightFill { get; set; } = Color.FromArgb(60, 255, 64, 64);
    public Color RowHighlightBorder { get; set; } = Color.FromArgb(220, 220, 0, 0);

    // === ツール（ボタンで切替、左クリック統一。右クリックはスポイト想定） ===
    public enum ToolMode { Pen, Replace, Bucket }
    private ToolMode _currentTool = ToolMode.Pen;
    public ToolMode CurrentTool
    {
        get => _currentTool;
        set { _currentTool = value; Cursor = Cursors.Cross; }
    }

    public SpriteViewControl()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        MinimumSize = new Size(128, 128);
        RebuildCheckerBrush();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);

        // === 市松模様背景 ===
        if (_checkerBrush == null) RebuildCheckerBrush();
        AlignCheckerToScroll();                               // スクロール時に画面更新
        g.FillRectangle(_checkerBrush, ClientRectangle);

        // === 画像 ===
        if (ImageSource != null)
        {
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

            g.CompositingMode = CompositingMode.SourceOver;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int imgW = ImageSource.Width * PixelSize;
            int imgH = ImageSource.Height * PixelSize;
            g.DrawImage(ImageSource, new Rectangle(0, 0, imgW, imgH));

            // === グリッド ===
            if (ShowGrid)
            {
                using (var pen = new Pen(Color.FromArgb(60, Color.Black), 1))
                {
                    for (int x = 0; x <= ImageSource.Width; x++) g.DrawLine(pen, x * PixelSize, 0, x * PixelSize, imgH);
                    for (int y = 0; y <= ImageSource.Height; y++) g.DrawLine(pen, 0, y * PixelSize, imgW, y * PixelSize);
                }
            }

            // === 行ハイライト ===
            if (ShowRowHighlight && PixelSize > 0 &&
                HighlightRow >= 0 && HighlightRow < ImageSource.Height)
            {
                int y = HighlightRow * PixelSize;
                var rect = new Rectangle(0, y, imgW, PixelSize);

                using (var br = new SolidBrush(RowHighlightFill))
                    g.FillRectangle(br, rect);

                using (var penW = new Pen(Color.White, 2))
                    g.DrawRectangle(penW, Rectangle.Inflate(rect, -1, -1));
                using (var penB = new Pen(RowHighlightBorder, 2))
                    g.DrawRectangle(penB, Rectangle.Inflate(rect, -2, -2));
            }
        }
    }

    private void RebuildCheckerBrush()
    {
        _checkerBrush?.Dispose();

        var bmp = new Bitmap(_checkerSize * 2, _checkerSize * 2);
        using (var gg = Graphics.FromImage(bmp))
        using (var b1 = new SolidBrush(_chk1))
        using (var b2 = new SolidBrush(_chk2))
        {
            gg.FillRectangle(b1, 0, 0, _checkerSize, _checkerSize);
            gg.FillRectangle(b2, _checkerSize, 0, _checkerSize, _checkerSize);
            gg.FillRectangle(b2, 0, _checkerSize, _checkerSize, _checkerSize);
            gg.FillRectangle(b1, _checkerSize, _checkerSize, _checkerSize, _checkerSize);
        }

        _checkerBrush = new TextureBrush(bmp, WrapMode.Tile);
        _checkerBrush.TranslateTransform(ClientRectangle.X, ClientRectangle.Y);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebuildCheckerBrush();
        Invalidate();
    }

    //-----------------------------------------------------------------------------------------
    // 透過対応のインデックス画像を作る（コントロール内の静的ヘルパ）
    //-----------------------------------------------------------------------------------------
    public static bool TryBuildIndexedWithTransparency(
        Bitmap source, int paletteSize,
        out IndexedImage indexed, out string reason)
    {
        indexed = null;
        reason = null;

        if (source == null) { reason = "source is null"; return false; }
        if (paletteSize < 2) paletteSize = 2; // 透明分を含め最低2色

        Bitmap argb = Ensure32bppArgb(source);
        int w = argb.Width, h = argb.Height;
        var indices = new byte[w * h];

        var opaqueSamples = new System.Collections.Generic.List<Color>(w * h);

        // 透明は収集しない
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = argb.GetPixel(x, y);
                if (c.A != 0) opaqueSamples.Add(Color.FromArgb(255, c.R, c.G, c.B));
            }

        var palette = new System.Collections.Generic.List<Color>(paletteSize);
        palette.Add(Color.FromArgb(0, 0, 0, 0)); // index 0: 透明

        int targetOpaque = Math.Max(1, paletteSize - 1);
        if (opaqueSamples.Count == 0)
        {
            palette.Add(Color.White); // 全透明画像の保険
        }
        else
        {
            var unique = new System.Collections.Generic.Dictionary<int, Color>();
            foreach (var c in opaqueSamples)
            {
                int key = (c.R << 16) | (c.G << 8) | c.B;
                if (!unique.ContainsKey(key)) unique[key] = c;
                if (unique.Count >= targetOpaque) break;
            }
            foreach (var kv in unique)
            {
                if (palette.Count >= paletteSize) break;
                palette.Add(kv.Value);
            }
            while (palette.Count < paletteSize) palette.Add(palette[palette.Count - 1]);
        }

        // 透明→0、不透明→最も近い 1.. を割り当て
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int p = y * w + x;
                Color c = argb.GetPixel(x, y);
                if (c.A == 0)
                {
                    indices[p] = 0;
                }
                else
                {
                    byte bestIdx = 1;
                    int bestDist = int.MaxValue;
                    for (int i = 1; i < palette.Count; i++)
                    {
                        Color q = palette[i];
                        int dr = c.R - q.R, dg = c.G - q.G, db = c.B - q.B;
                        int d = dr * dr + dg * dg + db * db;
                        if (d < bestDist) { bestDist = d; bestIdx = (byte)i; if (bestDist == 0) break; }
                    }
                    indices[p] = bestIdx;
                }
            }

        indexed = new IndexedImage(w, h, palette.ToArray(), indices);
        return true;
    }

    public static Bitmap ToDisplayBitmap(IndexedImage idx)
    {
        var bmp = new Bitmap(idx.Width, idx.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < idx.Height; y++)
            for (int x = 0; x < idx.Width; x++)
            {
                byte k = idx.Indices[y * idx.Width + x];
                Color c = idx.Palette[k];
                bmp.SetPixel(x, y, c);
            }
        return bmp;
    }

    private static Bitmap Ensure32bppArgb(Bitmap src)
    {
        if (src.PixelFormat == PixelFormat.Format32bppArgb) return src;
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(src, 0, 0);
        }
        return dst;
    }

    //-----------------------------------------------------------------------------------------
    // 画像ピクセル座標の取得
    //-----------------------------------------------------------------------------------------
    private bool ClientToImagePixel(Point clientPt, out int ix, out int iy)
    {
        ix = iy = -1;
        if (ImageSource == null || PixelSize <= 0) return false;

        // スクロール分を補正
        int x = clientPt.X - AutoScrollPosition.X;
        int y = clientPt.Y - AutoScrollPosition.Y;

        ix = x / PixelSize;
        iy = y / PixelSize;

        return (ix >= 0 && iy >= 0 &&
                ix < ImageSource.Width && iy < ImageSource.Height);
    }

    //-----------------------------------------------------------------------------------------
    // クリック座標の通知
    //-----------------------------------------------------------------------------------------
    public sealed class PixelClickEventArgs : EventArgs
    {
        public int X { get; }
        public int Y { get; }
        public MouseButtons Button { get; }

        public PixelClickEventArgs(int x, int y, MouseButtons button)
        { X = x; Y = y; Button = button; }
    }

    // 左クリック用（編集用）
    public event EventHandler<PixelClickEventArgs> PixelClicked;
    // 右クリックのスポイト用（フォーム側の既存コード互換）
    public event EventHandler<PixelClickEventArgs> RightClickColorPicked;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!ClientToImagePixel(e.Location, out int px, out int py)) return;
        var args = new PixelClickEventArgs(px, py, e.Button);

        if (e.Button == MouseButtons.Left)
            PixelClicked?.Invoke(this, args);
        else if (e.Button == MouseButtons.Right)
            RightClickColorPicked?.Invoke(this, args); // 右はスポイトに
        Invalidate();
    }

    //-------------------------------------------------------------------------------
    // マウスホイールでズーム
    //-------------------------------------------------------------------------------
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ImageSource == null) return;

        // 拡大前の“画像座標”を保持
        var viewX = e.X - AutoScrollPosition.X;
        var viewY = e.Y - AutoScrollPosition.Y;
        double imgX = viewX / (double)PixelSize;
        double imgY = viewY / (double)PixelSize;

        // 既存のピクセルサイズ更新（例）
        int old = PixelSize;
        int delta = Math.Sign(e.Delta);          // 上:+1 下:-1
        PixelSize = Math.Max(1, Math.Min(128, PixelSize + delta)); // 好みの範囲
        if (PixelSize == old) return;

        UpdateScrollArea(); // 新しい内容サイズを反映

        // その画素が同じ画面位置に来るようスクロール
        int newViewX = (int)Math.Round(imgX * PixelSize);
        int newViewY = (int)Math.Round(imgY * PixelSize);
        var target = new Point(newViewX - e.X, newViewY - e.Y);

        // AutoScrollPosition は負符号でセットするルール
        AutoScrollPosition = new Point(
            Math.Max(0, target.X < 0 ? 0 : target.X),
            Math.Max(0, target.Y < 0 ? 0 : target.Y)
        );

        Invalidate();
    }

    //-------------------------------------------------------------------------------
    // ズームかつスクロール時の市松模様のずれを修正
    //-------------------------------------------------------------------------------
    private void AlignCheckerToScroll()
    {
        if (_checkerBrush == null) return;

        // タイル1周期（2マス分のタイルを作っている前提）
        int period = Math.Max(1, _checkerSize * 2);

        // Graphics 側は AutoScrollPosition で平行移動しているので、
        // ブラシ側はその逆方向に「周期内」で打ち消す
        int ox = (-AutoScrollPosition.X) % period; if (ox < 0) ox += period;
        int oy = (-AutoScrollPosition.Y) % period; if (oy < 0) oy += period;

        using (var m = new System.Drawing.Drawing2D.Matrix())
        {
            m.Translate(ox, oy);
            _checkerBrush.Transform = m; // 位相をセット
        }
    }

    //-------------------------------------------------------------------------------
    // ドラッグで連続描画
    //-------------------------------------------------------------------------------
    //protected override void OnMouseMove(MouseEventArgs e)
    //{
        //base.OnMouseMove(e);
        //if ((e.Button & MouseButtons.Left) != 0)
        //{
            //if (ClientToImagePixel(e.Location, out int px, out int py))
            //{
                //PixelClicked?.Invoke(this, new PixelClickEventArgs(px, py, MouseButtons.Left));
                //Invalidate(); // 画像内ヒット時だけ再描画
            //}
        //}
    //}

    //-------------------------------------------------------------------------------
    // ズームによる画像サイズ超過時のスクロールバー
    //-------------------------------------------------------------------------------
    private void UpdateScrollArea()
    {
        if (ImageSource == null)
        {
            AutoScrollMinSize = Size.Empty;
            return;
        }
        AutoScroll = true; // ← 有効化
        AutoScrollMinSize = new Size(ImageSource.Width * PixelSize,
                                     ImageSource.Height * PixelSize);
    }

    //-------------------------------------------------------------------------------
    // スクロール時の処理
    //-------------------------------------------------------------------------------
    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();          // ← これで市松の位相ズレを都度解消
    }
}
