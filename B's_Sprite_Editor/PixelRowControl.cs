using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection.Emit;
using System.Windows.Forms;

//-----------------------------------------------------------------------------------------
// 読横一列のパレット番号を描くパーツ（スクロール連動もするようにする）
//-----------------------------------------------------------------------------------------
public sealed class PixelRowControl : UserControl
{
    public Color[] Palette { get; set; } = Array.Empty<Color>();

    private byte[] _rowIndices = Array.Empty<byte>();

    private TextureBrush _checkerBrush;
    private int _checkerCell = 6; // マス目の大きさ（CellSize/4〜6あたりが見やすい）
    private Color _chk1 = Color.FromArgb(220, 220, 220);
    private Color _chk2 = Color.FromArgb(180, 180, 180);

    // C# 7.3 では target-typed new が使えないので、型を明示
    private readonly Dictionary<int, HashSet<int>> _markedByRow = new Dictionary<int, HashSet<int>>();
    private int _currentRow = 0;
    private bool _dragging = false;
    private bool _dragAdd = true;
    private int _lastHitCol = -1;
    public int CurrentRow
    {
        get { return _currentRow; }
        set
        {
            if (_currentRow == value) return;
            _currentRow = value;
            Invalidate();
        }
    }

    // 色の数字label表示切り替え
    private int _labelHeight = 18;
    private bool _showLabelRow = false;
    public bool ShowLabelRow
    {
        get => _showLabelRow;
        set { if (_showLabelRow == value) return; _showLabelRow = value; Invalidate(); }
    }
    // 実際に使う高さはこのゲッターから参照
    private int LabelHeight => _showLabelRow ? _labelHeight : 0;

    // 数字用：カスタムフォント（未設定なら this.Font を使う）
    private Font _numberFont;
    public Font NumberFont
    {
        get => _numberFont;
        set { _numberFont = value; Invalidate(); }
    }

    // RowIndices 変更時にも状態が変わる可能性があるので通知
    public byte[] RowIndices
    {
        get => _rowIndices;
        set
        {
            _rowIndices = value ?? Array.Empty<byte>();
            UpdateContentSize();
            Invalidate();
            // レイアウト計算の前に一度状態通知しておく（parent が高さ調整しやすい）
            ScrollbarStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // セル幅（横サイズ）
    private int _cellWidth = 24;
    public int CellWidth
    {
        get => _cellWidth;
        set { _cellWidth = Math.Max(8, value); UpdateContentSize(); Invalidate(); }
    }

    // 上段の色帯の高さ
    private int _colorBandHeight = 24;
    public int ColorBandHeight
    {
        get => _colorBandHeight;
        set { _colorBandHeight = Math.Max(8, value); EnforceFixedHeight(); UpdateContentSize(); Invalidate(); }
    }

    // 背景を塗るか（falseで色なし）
    public bool FillLabelBackground { get; set; } = false;
    public Color LabelBackColor { get; set; } = Color.FromArgb(235, 190, 40);

    private int FixedHeight => RulerHeight + _colorBandHeight + _labelHeight + 4;
    public int PreferredHeight => FixedHeight;


    // ルーラー（目盛り）表示用
    private int _rulerHeight = 20;             // ルーラー帯の高さ(px)
    public bool ShowRuler { get; set; } = true;

    // 目盛りの刻み（列インデックスは1始まりで表示）
    public int MinorTickEvery { get; set; } = 1;   // 短い目盛り（例: 5, 15, 25, ...）
    public int MajorTickEvery { get; set; } = 4;  // 長い目盛り＋数字（例: 10, 20, 30, ...）

    private int RulerHeight => ShowRuler ? _rulerHeight : 0;

    public PixelRowControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);

        DoubleBuffered = true;
        AutoScroll = true;

        Height = FixedHeight;
        MinimumSize = new Size(0, FixedHeight);

        SizeChanged += (_, __) => EnforceFixedHeight();
        FontChanged += (_, __) => Invalidate();
    }

    private void EnforceFixedHeight()
    {
        // スクロールバーが出る場合は、その高さぶんも“最小高さ”に含める
        int hBar = (HorizontalScroll != null && HorizontalScroll.Visible)
                    ? SystemInformation.HorizontalScrollBarHeight : 0;
        int minH = FixedHeight + hBar;
        if (MinimumSize.Height != minH)
            MinimumSize = new Size(MinimumSize.Width, minH);
        // Height をいじらない（Dock=Fill に任せる）
    }

private void UpdateContentSize()
    {
        int contentW = Math.Max(1, (_rowIndices?.Length ?? 0) * _cellWidth);
        AutoScrollMinSize = new Size(contentW, FixedHeight);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);
        if (_rowIndices == null || _rowIndices.Length == 0) return;

        g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

        int rulerH = RulerHeight;
        int colorH = _colorBandHeight;
        int labelH = LabelHeight;
        
        int yRuler = 0; // ルーラー帯のY
        int yColor = yRuler + (rulerH > 0 ? rulerH : 0) + 1;
        int yLabel = yColor + colorH;

        int total = _rowIndices.Length;
        int start = Math.Max(0, -AutoScrollPosition.X / _cellWidth);
        int visible = (ClientSize.Width / _cellWidth) + 2;
        int end = Math.Min(total, start + visible);

        // === ルーラー帯の処理 ===
        if (rulerH > 0)
        {
            // 帯の背景（薄いグレー推奨）
            using (var br = new SolidBrush(Color.FromArgb(245, 245, 245)))
                g.FillRectangle(br, new Rectangle(start * _cellWidth + 1, yRuler, (end - start) * _cellWidth, rulerH));

            // 下線
            using (var penLine = new Pen(Color.FromArgb(200, 200, 200)))
                g.DrawLine(penLine, start * _cellWidth + 1, yRuler + rulerH - 1, end * _cellWidth, yRuler + rulerH - 1);

            // 目盛り＆数字
            for (int i = start; i < end; i++)
            {
                int col1 = i + 1; // 1始まりで「何個目」を表示
                bool isMajor = (MajorTickEvery > 0) && (col1 % MajorTickEvery == 0);
                bool isMinor = (MinorTickEvery > 0) && (col1 % MinorTickEvery == 0);

                if (!isMajor && !isMinor) continue;

                int xCenter = i * _cellWidth + (_cellWidth / 2) + 1;
                int tickTop = yRuler + (isMajor ? 2 : rulerH / 2);
                int tickBottom = yRuler + rulerH - 2;

                using (var penTick = new Pen(Color.FromArgb(120, 120, 120)))
                    g.DrawLine(penTick, xCenter, tickTop, xCenter, tickBottom);

                // 10の倍数は列番号を描く
                if (isMajor)
                {
                    string s = col1.ToString();
                    var font = _numberFont ?? this.Font;
                    // 数字は小さめかつ濃いめで
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
                    using (var brText = new SolidBrush(Color.FromArgb(60, 60, 60)))
                    {
                        var rect = new Rectangle(i * _cellWidth + 1, yRuler + 1, _cellWidth - 2, rulerH - 2);
                        g.DrawString(s, font, brText, rect, sf);
                    }
                }
            }
        }

        for (int i = start; i < end; i++)
        {
            int x = i * _cellWidth + 1;
            int palIdx = _rowIndices[i];
            var color = palIdx < Palette.Length ? Palette[palIdx] : Color.Black;

            var colorRect = new Rectangle(x, yColor, _cellWidth - 3, colorH - 2);

            // 透過色ならチェッカー、そうでなければ単色
            if (color.A == 0)
            {
                if (_checkerBrush == null) RebuildCheckerBrush();

                // 既に AutoScrollPosition を TranslateTransform 済みなので、さらにセル左上に合わせて平行移動
                var old = g.Transform;
                try
                {
                    using (var m = old.Clone())
                    {
                        // セル左上にタイルの原点を合わせる
                        m.Translate(colorRect.X, colorRect.Y);
                        g.Transform = m;
                        g.FillRectangle(_checkerBrush, new Rectangle(0, 0, colorRect.Width, colorRect.Height));
                    }
                }
                finally
                {
                    g.Transform = old;
                }
            }
            else
            {
                using (var br = new SolidBrush(color))
                    g.FillRectangle(br, colorRect);
            }

            // マーク済みなら青枠＋少し太く
            bool isMarked = IsMarked(_currentRow, i);
            using (var pen = new Pen(isMarked ? Color.FromArgb(237, 28, 36) : Color.FromArgb(180, 180, 180),
                                     isMarked ? 2f : 1f))
            {
                g.DrawRectangle(pen, colorRect);
            }


            var labelRect = new Rectangle(x, yLabel, _cellWidth - 3, labelH - 2);

            if (ShowLabelRow)
            {
                if (FillLabelBackground)
                {
                    using (var br2 = new SolidBrush(LabelBackColor))
                        g.FillRectangle(br2, labelRect);
                }
                g.DrawRectangle(Pens.DimGray, labelRect);

            }

            // --- 数字描画（パレット番号）ここから ---
            Rectangle numRect = colorRect;

            // 文字色と縁取り色
            var font = _numberFont ?? this.Font;
            Color fillColor, outlineColor;

            // 透過セル：チェッカーの上は黒文字+白縁取りが読みやすい
            if (color.A == 0)
            {
                fillColor = Color.Black;
                outlineColor = Color.White;
            }
            else
            {
                // 背景の輝度で切り替え（暗→白文字/明→黒文字）。縁取りは反転色
                int yiq = ((color.R * 299) + (color.G * 587) + (color.B * 114)) / 1000;
                bool bgIsBright = yiq >= 160;
                fillColor = bgIsBright ? Color.Black : Color.White;
                outlineColor = bgIsBright ? Color.White : Color.Black;
            }

            // 縁取り幅はセルサイズに合わせて軽くスケーリング
            float outlineW = Math.Max(1f, Math.Min(numRect.Width, numRect.Height) / 16f);

            // 描画（例: 「10」などの数字）
            DrawOutlinedString(g, palIdx.ToString(), font, numRect, fillColor, outlineColor, outlineW);
                        
        }
    }

    public int RequiredOuterHeight
    {
        get
        {
            int fixedH = FixedHeight;
            int hBar = HorizontalScroll != null && HorizontalScroll.Visible
                        ? SystemInformation.HorizontalScrollBarHeight : 0;
            return fixedH + hBar;
        }
    }

    // スクロールバーの出現/消失を通知（フォーム側が高さを合わせる）
    public event EventHandler ScrollbarStateChanged;

    private bool _lastHScrollVisible;

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        bool vis = HorizontalScroll != null && HorizontalScroll.Visible;
        if (vis != _lastHScrollVisible)
        {
            _lastHScrollVisible = vis;
            ScrollbarStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    //-----------------------------------------------------------------------------------------
    // 透過色模様作成
    //-----------------------------------------------------------------------------------------
    private void RebuildCheckerBrush()
    {
        _checkerBrush?.Dispose();
        int s = Math.Max(2, _checkerCell);
        var bmp = new Bitmap(s * 2, s * 2);
        using (var g = Graphics.FromImage(bmp))
        using (var b1 = new SolidBrush(_chk1))
        using (var b2 = new SolidBrush(_chk2))
        {
            g.FillRectangle(b1, 0, 0, s, s);
            g.FillRectangle(b2, s, 0, s, s);
            g.FillRectangle(b2, 0, s, s, s);
            g.FillRectangle(b1, s, s, s, s);
        }
        _checkerBrush = new TextureBrush(bmp, System.Drawing.Drawing2D.WrapMode.Tile);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebuildCheckerBrush();
    }

    //-----------------------------------------------------------------------------------------
    // 色の上に縁取り文字を描く処理
    //-----------------------------------------------------------------------------------------
    private static void DrawOutlinedString(Graphics g, string text, Font font,
                                       Rectangle bounds, Color fill, Color outline, float outlineWidth = 2.0f)
    {
        using (var path = new GraphicsPath())
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            // GDI+ で文字をパス化してから縁取り→塗り
            float emSize = g.DpiY * font.SizeInPoints / 72f; // points → device
            path.AddString(text, font.FontFamily, (int)font.Style, emSize, bounds, sf);

            var savedSmoothing = g.SmoothingMode;
            var savedText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (var pen = new Pen(outline, outlineWidth) { LineJoin = LineJoin.Round })
                g.DrawPath(pen, path);
            using (var br = new SolidBrush(fill))
                g.FillPath(br, path);

            g.SmoothingMode = savedSmoothing;
            g.TextRenderingHint = savedText;
        }
    }

    //-----------------------------------------------------------------------------------------
    // 枠クリック時のユーティリティメソッド
    //-----------------------------------------------------------------------------------------
    private HashSet<int> GetMarkSet(int row)
    {
        HashSet<int> set;
        if (!_markedByRow.TryGetValue(row, out set))
        {
            set = new HashSet<int>();
            _markedByRow[row] = set;
        }
        return set;
    }

    public void ClearMarks(int? row = null)
    {
        if (row.HasValue)
            _markedByRow.Remove(row.Value);
        else
            _markedByRow.Clear();

        Invalidate();
    }

    public bool IsMarked(int row, int col)
    {
        HashSet<int> set;
        if (_markedByRow.TryGetValue(row, out set))
            return set.Contains(col);
        return false;
    }

    //-----------------------------------------------------------------------------------------
    // マウスクリック時のイベント処理
    //-----------------------------------------------------------------------------------------
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_rowIndices == null || _rowIndices.Length == 0) return;

        int localX = e.X - AutoScrollPosition.X;
        int x = localX - 1;
        if (x < 0) return;
        int col = x / _cellWidth;
        if (col < 0 || col >= _rowIndices.Length) return;

        var set = GetMarkSet(_currentRow);

        if (e.Button == MouseButtons.Left)
        {
            bool wasAdded = set.Add(col);
            if (!wasAdded) set.Remove(col);

            _dragging = true;
            _dragAdd = wasAdded;      // 最初の操作に合わせて、ドラッグ中は同じ動作を続ける
            _lastHitCol = col;
            Capture = true;
        }
        else if (e.Button == MouseButtons.Right)
        {
            set.Remove(col);
        }

        int invX = col * _cellWidth + 1 + AutoScrollPosition.X;
        Invalidate(new Rectangle(invX, 0, _cellWidth, Height));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging) return;

        int localX = e.X - AutoScrollPosition.X;
        int x = localX - 1;
        if (x < 0) return;
        int col = x / _cellWidth;
        if (col == _lastHitCol) return;
        if (col < 0 || col >= _rowIndices.Length) return;

        var set = GetMarkSet(_currentRow);

        if (_dragAdd) set.Add(col);
        else set.Remove(col);

        _lastHitCol = col;

        int invX = col * _cellWidth + 1 + AutoScrollPosition.X;
        Invalidate(new Rectangle(invX, 0, _cellWidth, Height));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _dragging = false;
            _lastHitCol = -1;
            Capture = false;
        }
    }



}

