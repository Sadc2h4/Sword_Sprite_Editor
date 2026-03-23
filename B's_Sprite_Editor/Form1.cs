using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static B_s_Sprite_Editor.IndexedImage;

namespace B_s_Sprite_Editor
{
    public partial class Form1 : Form
    {
        private string _lastOpenedFilePath; // 読み込んだ画像のpath

        private int displayScale = 1; // 倍率
        private Bitmap _lastSource;
        private Bitmap _displayBitmap;      // 表示用（量子化後の色で塗る32bpp）
        private IndexedImage _indexed;      // パレット＋インデックスの本体
        private bool _uiReady;

        private PrivateFontCollection _fonts = new PrivateFontCollection();
        private Font _customNumberFont;

        PrivateFontCollection customFontCollection = new PrivateFontCollection();

        private sealed class ImageState
        {
            public int Width;
            public int Height;
            public Color[] Palette;
            public byte[] Indices;
        }

        private readonly Stack<ImageState> _undo = new Stack<ImageState>();
        private readonly Stack<ImageState> _redo = new Stack<ImageState>();

        // === ツールバー用 ===
        private FlowLayoutPanel _toolBar;
        private Button _btnPen, _btnReplace, _btnBucket, _btnSave;
        private ToolTip _tip;

        // ===選択色の指定===
        private int _currentPaletteIndex = 0;              // 現在の選択色

        //-------------------------------------------------------------------------------
        //現在の操作状況の記憶用フィールド
        //-------------------------------------------------------------------------------
        private ImageState CaptureState()
        {
            return new ImageState
            {
                Width = _indexed.Width,
                Height = _indexed.Height,
                Palette = (Color[])_indexed.Palette.Clone(),
                Indices = (byte[])_indexed.Indices.Clone(),
            };
        }

        private void ApplyState(ImageState s)
        {
            if (s == null) return;

            bool needRealloc =
                _indexed == null ||
                _indexed.Width != s.Width ||
                _indexed.Height != s.Height ||
                _indexed.Palette.Length != s.Palette.Length ||
                _indexed.Indices.Length != s.Indices.Length;

            if (needRealloc)
            {
                // IndexedImage は配列をコンストラクタで受け取る型
                _indexed = new IndexedImage(
                    s.Width, s.Height,
                    new Color[s.Palette.Length],
                    new byte[s.Indices.Length]);
            }

            // 中身を丸ごと復元
            Array.Copy(s.Palette, _indexed.Palette, s.Palette.Length);
            Array.Copy(s.Indices, _indexed.Indices, s.Indices.Length);

            // 表示の作り直し & 付随UIの更新
            _displayBitmap?.Dispose();
            _displayBitmap = SpriteViewControl.ToDisplayBitmap(_indexed);
            spriteView.ImageSource = _displayBitmap;

            paletteView.Palette = _indexed.Palette;   // パレット表示も更新
            UpdatePaletteUsageCounts();               // 使用ピクセル数の再計算
            RefreshPixelRow();

            paletteView.Invalidate();
            spriteView.Invalidate();
        }

        private void PushUndo()
        {
            if (_indexed == null) return;
            _undo.Push(CaptureState());
            _redo.Clear();                 // 新規操作が入ったら Redo は無効化
            UpdatePaletteUsageCounts();    // 使用する色数の再計算
        }

        private void DoUndo()
        {
            if (_indexed == null || _undo.Count == 0) return;
            var cur = CaptureState();
            var prev = _undo.Pop();
            _redo.Push(cur);
            ApplyState(prev);
        }

        private void DoRedo()
        {
            if (_indexed == null || _redo.Count == 0) return;
            var cur = CaptureState();
            var next = _redo.Pop();
            _undo.Push(cur);
            ApplyState(next);
        }



        public Form1()
        {
            InitializeComponent();

            // 選択色を指定
            spriteView.RightClickColorPicked += SpriteView_RightClickColorPicked;

            // デフォルト値
            nudRow.Minimum = 1;
            nudRow.Value = 1;
            paletteView.IndexLabelFillRatio = 1.3f;

            // 右のスプライトの描画倍率（必要に応じて）
            spriteView.PixelSize = 3;

            panelRowHost.Height = pixelRowView.PreferredHeight + 20; // 余白ぶんはお好みで
            pixelRowView.Dock = DockStyle.Fill;
            this.AutoScroll = false;

            AdjustRowHostHeight();


            // === ツールバー ===
            _toolBar = new FlowLayoutPanel
            {
                Parent = this,
                AutoSize = true,
                WrapContents = false,
                Location = new Point(spriteView.Left, spriteView.Top - 40), // spriteView の上に配置
                Height = 32
            };
            _tip = new ToolTip();

            // 作るときのヘルパ
            Button makeBtn(Image img, string tip)
            {
                var b = new Button
                {
                    Parent = _toolBar,
                    Width = 36,
                    Height = 32,
                    Image = img,
                    Margin = new Padding(2),
                    BackColor = SystemColors.ControlLight
                };
                _tip.SetToolTip(b, tip);
                return b;
            }

            // アイコンはプロジェクト資源（Resources）を使用
            _btnSave = makeBtn(Properties.Resources.Save_icon, "表示中の画像をPNG保存");
            _btnPen = makeBtn(Properties.Resources.pen_icon, "ペン（左クリックで1ドット）");
            _btnReplace = makeBtn(Properties.Resources.magic_icon, "置換（左クリック色を全置換）");
            _btnBucket = makeBtn(Properties.Resources.bucket_icon, "バケツ塗り（連結領域）");

            // クリックでツール切替／保存
            _btnPen.Click += (_, __) => SetTool(SpriteViewControl.ToolMode.Pen);
            _btnReplace.Click += (_, __) => SetTool(SpriteViewControl.ToolMode.Replace);
            _btnBucket.Click += (_, __) => SetTool(SpriteViewControl.ToolMode.Bucket);
            _btnSave.Click += (_, __) => SaveCurrentSpriteAsPng();

            // 既定はペン
            SetTool(SpriteViewControl.ToolMode.Pen);



            // スクロールバーの出現/消失で高さを追随
            pixelRowView.ScrollbarStateChanged += (_, __) => AdjustRowHostHeight();

            // フォームやコンテナのサイズ変更でも追随
            this.Layout += (_, __) => AdjustRowHostHeight();
            panelRowHost.Layout += (_, __) => AdjustRowHostHeight();


            cbColors.SelectedIndexChanged += (_, __) =>
            {
                if (!_uiReady) return;
                int paletteSize;
                if (!int.TryParse(cbColors.SelectedItem?.ToString(), out paletteSize))
                    paletteSize = 256;
                if (_indexed == null) return; // 画像未読込なら何もしない

                // 直前の元画像を使って再量子化したい場合は読み込み時の Bitmap を _lastSource に保持しておき、同じ手順で再生成
                RequantizeAndRefresh();
                UpdatePaletteUsageCounts(); // 使用する色数の再計算
            };
            _uiReady = true;

            spriteView.PixelClicked += SpriteView_PixelClicked;

            // パレット選択が行われたら（見た目の更新だけ）
            paletteView.SelectedIndexChanged += (_, __) => paletteView.Invalidate();

            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;

            // 行ハイライトのON/OFF
            cbShowRowHighlight.CheckedChanged += (_, __) =>
            {
                spriteView.ShowRowHighlight = cbShowRowHighlight.Checked;
                spriteView.Invalidate();
            };

            cbShowPaletteNumbers.CheckedChanged += (_, __) =>
            {
                paletteView.ShowIndexLabels = cbShowPaletteNumbers.Checked;
                bool on = cbShowPaletteNumbers.Checked;

                // 表示ON/OFF
                paletteView.ShowIndexLabels = on;

                // 表示するなら「使われている色だけ」に固定
                paletteView.ShowOnlyUsedIndexLabels = true;

                // 使用カウントが未計算だと全部消えるので、ON時は念のため最新化
                if (on) UpdatePaletteUsageCounts();

                paletteView.Invalidate();
                paletteView.Invalidate();
            };

            // イベント更新
            nudRow.ValueChanged += (_, __) =>
            {
                if (_indexed == null) return;

                int row = Math.Max(0, (int)nudRow.Value - 1);
                pixelRowView.CurrentRow = row;   // ← 行を切り替えるだけ。消さない
                RefreshPixelRow();               // 表示もその行の内容に更新
            };

            // 既存：パレット番号チェックのイベント
            cbShowPaletteNumbers.CheckedChanged += (_, __) => ApplyPaletteOverlayUI();
            CountcbShowPaletteUsedCell.CheckedChanged += (_, __) => ApplyPaletteOverlayUI();

            // ★起動直後のズレを防ぐため、最後に一度だけ現在のチェック状態を反映
            ApplyPaletteOverlayUI();
        }

        private enum QuantMode { Auto, FixedNano47 }

        private QuantMode CurrentMode
        {
            get
            {
                return cbFixed47.Checked ? QuantMode.FixedNano47 : QuantMode.Auto;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            InitializeCustomFont();   // カスタムフォントを読込ませる
        }

        //-------------------------------------------------------------------------------
        //カスタムフォントを取得して表示する
        //-------------------------------------------------------------------------------
        private void InitializeCustomFont()
        {
            // ① Resources から直接 byte[] を取得（GetManifestResourceStreamは使わない）
            byte[] fontData = Properties.Resources.Shield; // ← リソース名に合わせる

            IntPtr fontPtr = Marshal.AllocCoTaskMem(fontData.Length);
            Marshal.Copy(fontData, 0, fontPtr, fontData.Length);
            _fonts.AddMemoryFont(fontPtr, fontData.Length);
            Marshal.FreeCoTaskMem(fontPtr);

            // ② Font を作って PixelRowControl に適用
            var fam = _fonts.Families[0];
            _customNumberFont = new Font(fam, 11f, FontStyle.Bold, GraphicsUnit.Point);

            pixelRowView.Font = _customNumberFont; // pixelRowViewでカスタムフォントを使用
            paletteView.Font = _customNumberFont;  // paletteViewでカスタムフォントを使用
            pixelRowView.Invalidate();
        }

        //-----------------------------------------------------------------------------------------
        // Sprite読込ボタンをクリック時の処理
        //-----------------------------------------------------------------------------------------
        private void btnLoad_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "画像ファイル|*.png;*.bmp;*.gif;*.jpg;*.jpeg";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                _lastSource?.Dispose();
                _lastSource = (Bitmap)Image.FromFile(ofd.FileName);
                _lastOpenedFilePath = ofd.FileName;
                RequantizeAndRefresh();
            }

            // 元画像表示ボックスに元画像を反映
            if (this.originalPreview != null)
            {
                this.originalPreview.Image?.Dispose();
                this.originalPreview.Image = (Bitmap)_lastSource.Clone();
            }

            pixelRowView.ClearMarks();   // 全行の赤枠を完全リセット
            pixelRowView.CurrentRow = 0; // ついでに先頭行に戻す
            RefreshPixelRow();           // 行表示更新
        }

        // 色数コンボ（自動モード時だけ有効）
        private void cbColors_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (CurrentMode == QuantMode.Auto)
                RequantizeAndRefresh();
        }

        private void cbFixed47_CheckedChanged(object sender, EventArgs e)
        {
            // 固定47色モードのときは色数コンボを無効化
            cbColors.Enabled = !cbFixed47.Checked;

            // 画像を再量子化して再描画
            RequantizeAndRefresh();
            ApplyPaletteOverlayUI();
        }

        //-----------------------------------------------------------------------------------------
        // 色数変更で再度画像を減色して反映
        //-----------------------------------------------------------------------------------------
        // モード切替（ここで色数コンボの有効/無効も切り替える）
        private void cbQuantMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool fixedMode = (CurrentMode == QuantMode.FixedNano47);
            cbColors.Enabled = !fixedMode;  // 固定47色では色数指定を無効化
            RequantizeAndRefresh();
        }

        //-----------------------------------------------------------------------------------------
        // 表示行と列数指定の値、ハイライト行情報を画面に反映する
        //-----------------------------------------------------------------------------------------
        private void RefreshPixelRow()
        {
            if (_indexed == null) return;

            int row = Math.Max(0, (int)nudRow.Value - 1);
            int w = _indexed.Width;

            var rowBuf = new byte[w];
            Array.Copy(_indexed.Indices, row * w, rowBuf, 0, w);

            pixelRowView.CurrentRow = row;
            pixelRowView.Palette = _indexed.Palette;
            pixelRowView.RowIndices = rowBuf;

            //スプライト側のハイライトを更新
            spriteView.HighlightRow = row;

            pixelRowView.Invalidate();
            AdjustRowHostHeight();
        }

        private void AdjustRowHostHeight()
        {
            // 余白（パネルの上下に少し余裕を持たせたい場合は加算）
            int margin = 4;
            int need = pixelRowView.RequiredOuterHeight + margin;

            if (panelRowHost.MinimumSize.Height != need)
                panelRowHost.MinimumSize = new Size(0, need);
            if (panelRowHost.Height != need)
                panelRowHost.Height = need;

            // 下部が Fill に隠れないよう最前面へ
            panelRowHost.BringToFront();
        }

        //-----------------------------------------------------------------------------------------
        // 減色して表示を更新
        //-----------------------------------------------------------------------------------------
        private void RequantizeAndRefresh()
        {
            if (_lastSource == null) return;

            if (_indexed != null) PushUndo(); // ← 追加（前の状態を退避）

            // 自動(減色)で使う色数（固定47色モードでは無視されます）
            int paletteSize = (cbColors.Enabled && cbColors.SelectedItem != null)
                               ? Convert.ToInt32(cbColors.SelectedItem)
                               : 16;

            // モードに応じて固定パレットを決定
            Color[] fixedPal = null;
            if (CurrentMode == QuantMode.FixedNano47)
                fixedPal = FixedPalettes.Nano47;   // ← 先に用意した 47色配列

            IndexedImage idx;
            string reason;

            // ★ 初回と同じ経路で再量子化（MedianCutQuantizer を使う）
            if (!IndexedImageExtensions.TryFromAnyBitmap(_lastSource, paletteSize, out idx, out reason, fixedPal))
            {
                MessageBox.Show(reason ?? "減色に失敗しました。", "減色", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _indexed = idx;

            // パレット表示
            paletteView.Palette = _indexed.Palette; paletteView.Invalidate();
            // 表示用 32bpp（透明維持）
            _displayBitmap?.Dispose();
            _displayBitmap = SpriteViewControl.ToDisplayBitmap(_indexed);
            spriteView.ImageSource = _displayBitmap; spriteView.Invalidate();
            // 行・列の上限
            nudRow.Maximum = Math.Max(1, _indexed.Height);

            RefreshPixelRow();
            UpdatePaletteUsageCounts();
            ApplyPaletteOverlayUI();
        }

        //-----------------------------------------------------------------------------------------
        // 旧インデックスを全画素一括置換する処理
        //-----------------------------------------------------------------------------------------
        private void SpriteView_PixelClicked(object sender, SpriteViewControl.PixelClickEventArgs e)
        {
            if (_indexed == null) return;
            if (e.Button != MouseButtons.Left) return; // 左クリックのみ編集

            int w = _indexed.Width, h = _indexed.Height;
            int p = e.Y * w + e.X;

            // 置換先はパレットビューの選択色
            int newIdx = paletteView.SelectedIndex;
            if (newIdx < 0 || newIdx >= _indexed.Palette.Length) return;

            byte oldIdx = _indexed.Indices[p];
            if (spriteView.CurrentTool == SpriteViewControl.ToolMode.Pen && oldIdx == (byte)newIdx) return;

            PushUndo(); // 操作記録

            switch (spriteView.CurrentTool)
            {
                case SpriteViewControl.ToolMode.Pen:
                    // 単点置換
                    _indexed.Indices[p] = (byte)newIdx;

                    // 表示用32bppをピンポイント更新（高速）
                    _displayBitmap.SetPixel(e.X, e.Y, _indexed.Palette[newIdx]);
                    spriteView.Invalidate(new Rectangle(e.X * spriteView.PixelSize,
                                                        e.Y * spriteView.PixelSize,
                                                        spriteView.PixelSize, spriteView.PixelSize));
                    break;

                case SpriteViewControl.ToolMode.Replace:
                    // 同色一括置換
                    for (int i = 0; i < _indexed.Indices.Length; i++)
                        if (_indexed.Indices[i] == oldIdx) _indexed.Indices[i] = (byte)newIdx;

                    // 表示用32bppは作り直し
                    _displayBitmap?.Dispose();
                    _displayBitmap = SpriteViewControl.ToDisplayBitmap(_indexed);
                    spriteView.ImageSource = _displayBitmap;
                    spriteView.Invalidate();
                    break;

                case SpriteViewControl.ToolMode.Bucket:
                    FloodFill(e.X, e.Y, oldIdx, (byte)newIdx);

                    _displayBitmap?.Dispose();
                    _displayBitmap = SpriteViewControl.ToDisplayBitmap(_indexed);
                    spriteView.ImageSource = _displayBitmap;
                    spriteView.Invalidate();
                    break;
            }

            // 行ビュー等を最新化
            RefreshPixelRow();
            UpdatePaletteUsageCounts();
        }

        //-----------------------------------------------------------------------------------------
        // バケツ塗りの処理
        //-----------------------------------------------------------------------------------------

        private void FloodFill(int sx, int sy, byte fromIdx, byte toIdx)
        {
            if (fromIdx == toIdx) return;
            int w = _indexed.Width, h = _indexed.Height;
            var data = _indexed.Indices;

            var stack = new Stack<(int x, int y)>();
            stack.Push((sx, sy));

            while (stack.Count > 0)
            {
                var (x, y) = stack.Pop();
                if ((uint)x >= (uint)w || (uint)y >= (uint)h) continue;
                int i = y * w + x;
                if (data[i] != fromIdx) continue;

                data[i] = toIdx;
                stack.Push((x + 1, y));
                stack.Push((x - 1, y));
                stack.Push((x, y + 1));
                stack.Push((x, y - 1));
            }
        }

        //-----------------------------------------------------------------------------------------
        // 現在のスプライトをPNG保存する処理
        //-----------------------------------------------------------------------------------------
        private void SaveCurrentSpriteAsPng()
        {
            if (_indexed == null) return;

            // 日付スタンプ：yyyy(年)MM(月)dd(日)mm(分)
            string stamp = DateTime.Now.ToString("yyyyMMddHHmm"); // 月はMM、分はmm

            string baseName = "sprite";
            if (!string.IsNullOrEmpty(_lastOpenedFilePath))
                baseName = Path.GetFileNameWithoutExtension(_lastOpenedFilePath);

            string suggested = $"{stamp}_{baseName}_Edited.png";

            using (var bmp = SpriteViewControl.ToDisplayBitmap(_indexed))
            using (var sfd = new SaveFileDialog
            {
                Filter = "PNG (*.png)|*.png",
                FileName = suggested
            })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    bmp.Save(sfd.FileName, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Z && !e.Shift)
            {
                DoUndo();
                e.Handled = true;
            }
            else if (e.Control && (e.KeyCode == Keys.Y || (e.Shift && e.KeyCode == Keys.Z)))
            {
                DoRedo();
                e.Handled = true;
            }
        }

        //-----------------------------------------------------------------------------------------
        // 使用回数を更新する処理
        //-----------------------------------------------------------------------------------------
        private void UpdatePaletteUsageCounts()
        {
            if (_indexed == null || _indexed.Indices == null)
            {
                paletteView.UsageCounts = null;
                paletteView.Invalidate();
                return;
            }

            // パレット長と、画像に現れたインデックスの上限の“大きい方”で配列を確保
            int nPal = _indexed.Palette?.Length ?? 0;
            int maxIdx = -1;
            var data = _indexed.Indices;
            for (int i = 0; i < data.Length; i++)
                if (data[i] > maxIdx) maxIdx = data[i];

            int n = Math.Max(nPal, maxIdx + 1);
            var counts = new int[n];

            for (int i = 0; i < data.Length; i++)
            {
                int idx = data[i];
                if ((uint)idx < (uint)n) counts[idx]++;
            }

            // ここは表示側のパレットと合わせる（47色モードなら47色）
            paletteView.UsageCounts = counts;
            paletteView.Invalidate();
        }

        //-----------------------------------------------------------------------------------------
        // チェックボックスの初期状態を明示反映
        //-----------------------------------------------------------------------------------------

        // パレット番号表示のUI状態を paletteView に反映する共通処理
        private void ApplyPaletteOverlayUI()
        {
            bool wantIndex = cbShowPaletteNumbers.Checked;
            bool wantCount = CountcbShowPaletteUsedCell.Checked; // ← デザイナで置いた新チェック

            // 片方がONならもう片方はグレーアウト
            cbShowPaletteNumbers.Enabled = !wantCount;
            CountcbShowPaletteUsedCell.Enabled = !wantIndex;

            // 表示モードを反映
            paletteView.ShowIndexLabels = wantIndex;
            paletteView.ShowUsageCountsLabels = wantCount;

            // 表示ポリシー（お好みで）
            paletteView.ShowOnlyUsedIndexLabels = true;  // インデックスNoは“使われている色だけ”
            paletteView.HideZeroUsageCounts = true;  // 使用数は 0 を隠す

            // 必要な情報を更新（どちらかを出すときは counts が必要）
            if (wantIndex || wantCount) UpdatePaletteUsageCounts();

            paletteView.Invalidate();
        }

        //-----------------------------------------------------------------------------------------
        // SpriteView の現在ツールを一括切替
        //-----------------------------------------------------------------------------------------
        private void SetTool(SpriteViewControl.ToolMode m)
        {
            spriteView.CurrentTool = m;

            // ボタンの見た目（選択中を強調）
            void style(Button b, bool selected)
            {
                b.FlatStyle = FlatStyle.Flat;                 // 全ボタンをFlat
                b.FlatAppearance.BorderSize = selected ? 2 : 1;
                b.FlatAppearance.BorderColor = selected ? Color.DodgerBlue : SystemColors.ControlDark;
                b.BackColor = selected ? Color.FromArgb(235, 243, 255) : SystemColors.Control;
            }

            style(_btnPen, m == SpriteViewControl.ToolMode.Pen);
            style(_btnReplace, m == SpriteViewControl.ToolMode.Replace);
            style(_btnBucket, m == SpriteViewControl.ToolMode.Bucket);
        }

        //-----------------------------------------------------------------------------------------
        // スポイトツール使用時のcolor選択処理
        //-----------------------------------------------------------------------------------------
        private void SpriteView_RightClickColorPicked(object sender, SpriteViewControl.PixelClickEventArgs e)
        {
            if (_indexed == null) return;

            // 画像座標 → 1次元index
            int p = e.Y * _indexed.Width + e.X;
            if (p < 0 || p >= _indexed.Indices.Length) return;

            int picked = _indexed.Indices[p];          // スポイトしたパレット番号
            _currentPaletteIndex = picked;

            // パレット表示へ反映（プロパティ名はご使用のものに合わせて）
            paletteView.SelectedIndex = picked;        // ← PaletteGridControl の選択を更新
            paletteView.Invalidate();

            // 必要なら、ペン色/置換元色などアプリ内の状態もここで更新
            // e.g. _penIndex = picked;  or  _replaceFrom = picked;
        }


    }
}
