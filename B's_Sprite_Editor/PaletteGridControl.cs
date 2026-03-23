using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection.Emit;
//-----------------------------------------------------------------------------------------
// 16×16＝256色のパレット表示するパーツ
//-----------------------------------------------------------------------------------------
public sealed class PaletteGridControl : Control
{
    // ===== 公開プロパティ =====
    public Color[] Palette { get; set; } = Array.Empty<Color>();

    [DefaultValue(true)]
    public bool ShowGrid { get; set; } = true;

    [DefaultValue(16)]
    public int Columns { get; set; } = 16;

    [DefaultValue(4)]
    public int Rows { get; set; } = 4;

    [DefaultValue(0)]
    public int Offset { get; set; } = 0;

    [DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }
    public event EventHandler SelectedIndexChanged;

    // ピクセル数カウント
    [DefaultValue(false)]
    public bool ShowUsageCountsLabels { get; set; } = false;   // 使用ピクセル数を表示

    [DefaultValue(true)]
    public bool HideZeroUsageCounts { get; set; } = true;      // 0 個は非表示にする


    // 透明色セルをチェッカー表示するか
    public bool ShowTransparentAsChecker { get; set; } = true;

    // チェッカーのマス目ピクセル
    public int TransparentCheckerSize { get; set; } = 6;

    // チェッカーの色（薄/濃）
    public Color TransparentCheckerLight { get; set; } = Color.FromArgb(220, 220, 220);
    public Color TransparentCheckerDark { get; set; } = Color.FromArgb(180, 180, 180);

    /// <summary>セルを正方形で描く（既定 true）</summary>
    [DefaultValue(true)]
    public bool SquareCells { get; set; } = true;

    /// <summary>正方形セルに合わせて高さを自動調整（既定 false：高さは外側で自由に決められます）</summary>
    [DefaultValue(false)]
    public bool AutoAdjustHeight { get; set; } = false;

    /// <summary>セルの最小一辺(px)</summary>
    [DefaultValue(8)]
    public int MinCellSize { get; set; } = 8;

    /// <summary>グリッド線の色</summary>
    public Color GridColor { get; set; } = Color.DimGray;

    private int _selectedIndex = -1;
    private int VisibleCount => Math.Max(0, Columns) * Math.Max(0, Rows);

    public PaletteGridControl()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        // 16×4 想定の最小サイズ（任意）
        MinimumSize = new Size(256, 64);
        BackColor = SystemColors.Control;
    }

    // ===== インデックス番号ラベル表示 =====
    public bool ShowIndexLabels { get; set; } = false;   // ← チェックでON/OFF
    public bool IndexLabelUseContrastBox { get; set; } = true; // 背景に小さな箱を描く
    public int IndexLabelPadding { get; set; } = 2;           // 箱の内側余白
    public Font IndexLabelFont { get; set; }                   // nullなら this.Font を使用

    // 数字の自動フィットの“詰め具合”と余白
    [DefaultValue(0.92f)]
    public float IndexLabelFillRatio { get; set; } = 0.1f;  // 0.60〜1.00 推奨（小さいほど強く縮小）

    [DefaultValue(1f)]
    public float IndexLabelExtraPaddingPx { get; set; } = 0.5f; // 文字の周囲に確保する余白(px)

    // パレット番号は使われている色だけに表示するかの判定
    public bool ShowOnlyUsedIndexLabels { get; set; } = false;
    [System.ComponentModel.Browsable(false)]
    public int[] UsageCounts { get; set; }


    // ===== 入力 =====
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Columns <= 0 || Rows <= 0) return;

        var (cw, ch, ox, oy) = GetLayout();
        if (cw <= 0 || ch <= 0) return;

        int localC = (e.X - ox) / cw;
        int localR = (e.Y - oy) / ch;
        if (localC < 0 || localC >= Columns || localR < 0 || localR >= Rows) return;

        int local = localR * Columns + localC;
        if (local < 0 || local >= VisibleCount) return;

        int idx = Offset + local;
        if (Palette == null || idx < 0 || idx >= Palette.Length) return;

        SelectedIndex = idx;
    }

    // ===== 描画 =====
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);

        if (Columns <= 0 || Rows <= 0) return;
        var (cw, ch, ox, oy) = GetLayout();
        if (cw <= 0 || ch <= 0) return;

        int gridW = cw * Columns;
        int gridH = ch * Rows;

        // セル塗り
        for (int i = 0; i < VisibleCount; i++)
        {
            int r = i / Columns;
            int c = i % Columns;
            int paletteIndex = Offset + i;

            var rect = new Rectangle(ox + c * cw, oy + r * ch, cw, ch);

            Color color = Color.FromArgb(32, 32, 32); // 空きセル色
            if (Palette != null && paletteIndex >= 0 && paletteIndex < Palette.Length)
                color = Palette[paletteIndex];

            // --- 透明色だけチェッカーに、その他は単色 ---
            if (ShowTransparentAsChecker && color.A == 0)
            {
                // すでにクラス内に実装済みのヘルパーを使用
                FillChecker(g, rect, TransparentCheckerSize, TransparentCheckerLight, TransparentCheckerDark);
            }
            else
            {
                using (var br = new SolidBrush(color))
                    g.FillRectangle(br, rect);
            }

            // ===== ここから番号描画（セルごと） =====
            if (ShowUsageCountsLabels || ShowIndexLabels)
            {
                // パレット範囲外のマスには何も描かない
                if (Palette == null || paletteIndex < 0 || paletteIndex >= Palette.Length)
                    goto SkipLabel;

                // 使用回数（counts が無ければ 0）
                int cnt = 0;
                if (UsageCounts != null && paletteIndex >= 0 && paletteIndex < UsageCounts.Length)
                    cnt = UsageCounts[paletteIndex];

                string label = null;

                if (ShowUsageCountsLabels)
                {
                    // 使用ピクセル数：0 を隠すならスキップ
                    if (HideZeroUsageCounts && cnt == 0) goto SkipLabel;
                    label = cnt.ToString();
                }
                else if (ShowIndexLabels)
                {
                    // インデックス番号：未使用の色は隠すならスキップ
                    if (ShowOnlyUsedIndexLabels && cnt <= 0) goto SkipLabel;
                    label = paletteIndex.ToString();
                }

                if (label != null)
                {
                    var numRect = Rectangle.Inflate(rect, -2, -2);

                    // 文字色と縁取り色（背景が明るければ黒文字、暗ければ白文字）
                    double lum = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
                    Color fillColor = (lum > 0.55) ? Color.Black : Color.White;
                    Color outlineColor = (lum > 0.55) ? Color.White : Color.Black;
                    float outlineW = Math.Max(1f, Math.Min(numRect.Width, numRect.Height) / 22f);

                    var font = IndexLabelFont ?? this.Font;
                    DrawOutlinedStringFit(g, label, font, numRect, fillColor, outlineColor, outlineW);
                }

            SkipLabel:;
            }

        }

        // グリッド線（□に見えないよう、縦横の経線だけ一度引く）
        if (ShowGrid)
        {
            using (var pen = new Pen(GridColor, 1))
            {
                // 縦線
                for (int c = 0; c <= Columns; c++)
                {
                    int x = ox + c * cw;
                    g.DrawLine(pen, x, oy, x, oy + gridH);
                }
                // 横線
                for (int r = 0; r <= Rows; r++)
                {
                    int y = oy + r * ch;
                    g.DrawLine(pen, ox, y, ox + gridW, y);
                }
            }
        }

        // 選択枠
        if (SelectedIndex >= Offset && SelectedIndex < Offset + VisibleCount)
        {
            int selLocal = SelectedIndex - Offset;
            int sr = selLocal / Columns;
            int sc = selLocal % Columns;

            var selRect = new Rectangle(ox + sc * cw, oy + sr * ch, cw, ch);
            // 内側 2px 白 + 外側 黒
            using (var penW = new Pen(Color.White, 2))
            {
                var inner = Rectangle.Inflate(selRect, -2, -2);
                g.DrawRectangle(penW, inner);
            }
            g.DrawRectangle(Pens.Black, Rectangle.Inflate(selRect, -1, -1));
        }

    }

    // ===== リサイズ =====
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (AutoAdjustHeight)
        {
            // 横幅に合わせてセル一辺を決め、高さを Rows×セル一辺 に自動調整
            int cw = Math.Max(MinCellSize, ClientSize.Width / Math.Max(1, Columns));
            int targetClientH = cw * Rows;
            int nonClient = Height - ClientSize.Height;
            int wanted = targetClientH + nonClient;
            if (wanted > 0 && Height != wanted) Height = wanted;
        }
        Invalidate();
    }

    // ===== レイアウト計算（セルサイズとオフセット） =====
    // 戻り値: (cellW, cellH, offsetX, offsetY)
    private (int cw, int ch, int ox, int oy) GetLayout()
    {
        if (Columns <= 0 || Rows <= 0) return (0, 0, 0, 0);

        // 目標セル一辺
        int cw = Math.Max(MinCellSize, ClientSize.Width / Columns);
        int ch;

        if (SquareCells)
        {
            if (AutoAdjustHeight)
            {
                ch = cw; // 高さは OnResize 側で合わせる
            }
            else
            {
                // 高さ固定の場合は、縦幅からも候補を出して小さい方を採用
                int chCandidate = Math.Max(MinCellSize, ClientSize.Height / Rows);
                cw = ch = Math.Min(cw, chCandidate);
            }
        }
        else
        {
            ch = Math.Max(MinCellSize, ClientSize.Height / Rows);
        }

        // 中央寄せオフセット
        int gridW = cw * Columns;
        int gridH = ch * Rows;
        int ox = (ClientSize.Width - gridW) / 2;
        int oy = (ClientSize.Height - gridH) / 2;
        if (ox < 0) ox = 0;
        if (oy < 0) oy = 0;

        return (cw, ch, ox, oy);
    }

    //-----------------------------------------------------------------------------------------
    // custom文字表示の処理
    //-----------------------------------------------------------------------------------------
    private void DrawOutlinedStringFit(Graphics g, string text, Font font,
        Rectangle target, Color fill, Color outline, float outlineWidth = 2f)
    {
        using (var path = new GraphicsPath())
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            // まず通常サイズでパス化
            float em = g.DpiY * font.SizeInPoints / 72f;
            path.AddString(text, font.FontFamily, (int)font.Style, em, new PointF(0, 0), sf);

            // パスの外接矩形
            var bounds = path.GetBounds();

            // フィット用にターゲットを少し縮めておく（縁取りや呼吸スペース分）
            RectangleF trg = RectangleF.Inflate(target,
                -IndexLabelExtraPaddingPx, -IndexLabelExtraPaddingPx);

            // target に収めるためのスケール係数（占有率 = IndexLabelFillRatio）
            float sx = (float)trg.Width / Math.Max(1f, bounds.Width);
            float sy = (float)trg.Height / Math.Max(1f, bounds.Height);
            float s = Math.Min(1f, IndexLabelFillRatio * Math.Min(sx, sy));

            // 左上を原点へ → 縮小 → 中央配置
            var m = new Matrix();
            m.Translate(-bounds.X, -bounds.Y);
            m.Scale(s, s);
            path.Transform(m);

            var after = path.GetBounds();
            float dx = trg.X + (trg.Width - after.Width) / 2f - after.X;
            float dy = trg.Y + (trg.Height - after.Height) / 2f - after.Y;
            m.Reset();
            m.Translate(dx, dy);
            path.Transform(m);

            // 描画
            var saveS = g.SmoothingMode;
            var saveT = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // 縁取り幅もスケールに追随
            float ow = Math.Max(1f, outlineWidth * s);
            using (var pen = new Pen(outline, ow) { LineJoin = LineJoin.Round })
                g.DrawPath(pen, path);
            using (var br = new SolidBrush(fill))
                g.FillPath(br, path);

            g.SmoothingMode = saveS;
            g.TextRenderingHint = saveT;
        }
    }

    //-----------------------------------------------------------------------------------------
    // 透過色を読み込んだ場合は市松模様を表示
    //-----------------------------------------------------------------------------------------
    private void FillChecker(Graphics g, Rectangle rect, int size, Color c1, Color c2)
    {
        using (var b1 = new SolidBrush(c1))
        using (var b2 = new SolidBrush(c2))
        {
            for (int y = rect.Top; y < rect.Bottom; y += size)
            {
                for (int x = rect.Left; x < rect.Right; x += size)
                {
                    bool alt = ((x - rect.Left) / size + (y - rect.Top) / size) % 2 == 0;
                    g.FillRectangle(alt ? b1 : b2,
                        new Rectangle(x, y, Math.Min(size, rect.Right - x), Math.Min(size, rect.Bottom - y)));
                }
            }
        }
    }

}
