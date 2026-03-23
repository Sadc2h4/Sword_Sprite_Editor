using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using static MedianCutQuantizer;

namespace B_s_Sprite_Editor
{
    public sealed class IndexedImage
    {
        //-----------------------------------------------------------------------------------------
        // 8bppインデックス画像を扱うカスタムコンポーネント
        //-----------------------------------------------------------------------------------------
        public int Width { get; }
        public int Height { get; }
        public Color[] Palette { get; }
        public byte[] Indices { get; }

        public static class FixedPalettes
        {

            public static readonly Color[] Nano47 = new Color[]
            {
                Color.FromArgb(0,0,0,0),     // 透明
                Color.FromArgb(241,241,241), // しろ
                Color.FromArgb(236,236,236), // クリーム
                Color.FromArgb(254,254,148), // パステルきいろ
                Color.FromArgb(236,236,0),   // きいろ
                Color.FromArgb(189,218,0),   // マスカット
                Color.FromArgb(118,200,130), // パステルみどり
                Color.FromArgb(86,182,159),  // うぐいすいろ
                Color.FromArgb(108,190,19),  // きみどり
                Color.FromArgb(79,173,66),   // ももせいじ
                Color.FromArgb(28,124,129),  // あおみどり
                Color.FromArgb(28,117,62),   // みどり
                Color.FromArgb(8,83,67),     // エバーグリーン
                Color.FromArgb(63,63,135),   // あお
                Color.FromArgb(23,74,181),   // オーシャンブルー
                Color.FromArgb(51,136,192),  // みずいろ
                Color.FromArgb(43,160,198),  // ラムネ
                Color.FromArgb(83,150,209),  // パステルあお
                Color.FromArgb(147,201,212), // スカイブルー
                Color.FromArgb(100,150,190), // あおむらさき
                Color.FromArgb(73,102,217),  // ブルーベリー
                Color.FromArgb(173,152,212), // ラベンダー
                Color.FromArgb(138,114,193), // パステルむらさき
                Color.FromArgb(162,75,156),  // ぶどういろ
                Color.FromArgb(112,78,137),  // むらさき
                Color.FromArgb(212,132,55),  // キャラメル
                Color.FromArgb(255,130,133), // さんごいろ
                Color.FromArgb(241,170,12),  // やまぶきいろ
                Color.FromArgb(237,97,82),   // オレンジ
                Color.FromArgb(128,58,69),   // クランベリー
                Color.FromArgb(160,95,44),   // ちゃいろ
                Color.FromArgb(165,48,97),   // ラズベリー
                Color.FromArgb(191,64,100),  // あか
                Color.FromArgb(255,62,81),   // しゅいろ
                Color.FromArgb(242,62,123),  // マゼンタ
                Color.FromArgb(228,72,146),  // つつじいろ
                Color.FromArgb(221,102,155), // ピンク
                Color.FromArgb(246,179,221), // さくらいろ
                Color.FromArgb(238,186,178), // ピーチ
                Color.FromArgb(228,182,144), // アプリコット
                Color.FromArgb(188,147,113), // こむぎいろ
                Color.FromArgb(81,57,49),    // こげちゃいろ
                Color.FromArgb(129,93,82),   // おうどいろ
                Color.FromArgb(177,181,181), // ライトグレイ
                Color.FromArgb(138,138,145), // はいいろ
                Color.FromArgb(77,81,86),    // ダークグレイ
                Color.FromArgb(46,47,50),    // くろ
            };
        }

        public IndexedImage(int width, int height, Color[] palette, byte[] indices)
        {
            if (palette == null) throw new ArgumentNullException(nameof(palette));
            if (indices == null) throw new ArgumentNullException(nameof(indices));
            if (indices.Length != width * height) throw new ArgumentException("indices length mismatch");

            Width = width;
            Height = height;
            Palette = palette;
            Indices = indices;
        }
        public static bool TryFromBitmap(Bitmap bmp, out IndexedImage indexed, out string reason)
        {
            indexed = null;
            reason = null;

            // 8bpp のみ対象（必要なら 1/4bpp 追加可）
            if (bmp.PixelFormat != PixelFormat.Format8bppIndexed)
            {
                reason = "この版は 8bpp (インデックスカラー) 画像専用です。";
                return false;
            }

            // パレット取得
            Color[] pal = bmp.Palette.Entries;
            var palette = new Color[Math.Min(256, pal.Length)];
            Array.Copy(pal, palette, palette.Length);

            int w = bmp.Width;
            int h = bmp.Height;
            var indices = new byte[w * h];

            var rect = new Rectangle(0, 0, w, h);
            BitmapData data = null;
            try
            {
                data = bmp.LockBits(rect, ImageLockMode.ReadOnly, bmp.PixelFormat);
                int stride = data.Stride;
                IntPtr scan0 = data.Scan0;

                // stride は幅より大きい可能性があるので 1 行ずつコピー
                var rowBuf = new byte[stride];
                for (int y = 0; y < h; y++)
                {
                    // unsafe が使えないので Marshal.Copy で 1 行ずつ読み出す
                    IntPtr rowPtr = IntPtr.Add(scan0, y * stride);
                    Marshal.Copy(rowPtr, rowBuf, 0, stride);     // 行全体をバッファへ
                                                                 // 画素ぶん（w バイト）だけ取り出して格納
                    Buffer.BlockCopy(rowBuf, 0, indices, y * w, w);
                }
            }
            finally
            {
                if (data != null) bmp.UnlockBits(data);
            }

            indexed = new IndexedImage(w, h, palette, indices);
            return true;
        }

        public static class IndexedImageExtensions
        {
            // -----------------------------------------------------------------------------------------
            // インデックスカラーのビットマップを「登録パレット順のまま」IndexedImageにする
            // -----------------------------------------------------------------------------------------
            private static bool TryFromIndexedBitmap(Bitmap src, int requestedColors,
                                             out IndexedImage idx, out string reason)
            {
                idx = null; reason = null;

                // Indexed 以外は対象外
                if ((src.PixelFormat & PixelFormat.Indexed) == 0) return false;

                var pal = src.Palette != null ? src.Palette.Entries : null;
                if (pal == null || pal.Length == 0)
                {
                    reason = "Indexed ですがパレットが取得できません。";
                    return false;
                }

                int w = src.Width, h = src.Height;
                var indices = new byte[w * h];

                if (src.PixelFormat == PixelFormat.Format8bppIndexed)
                {
                    var bd = src.LockBits(new Rectangle(0, 0, w, h),
                                          ImageLockMode.ReadOnly, PixelFormat.Format8bppIndexed);
                    try
                    {
                        int stride = bd.Stride;
                        for (int y = 0; y < h; y++)
                        {
                            Marshal.Copy(bd.Scan0 + y * stride, indices, y * w, w); // 1画素=1byteのインデックス
                        }
                    }
                    finally { src.UnlockBits(bd); }
                }
                else if (src.PixelFormat == PixelFormat.Format4bppIndexed)
                {
                    var bd = src.LockBits(new Rectangle(0, 0, w, h),
                                          ImageLockMode.ReadOnly, PixelFormat.Format4bppIndexed);
                    try
                    {
                        int stride = bd.Stride;
                        var row = new byte[stride];
                        for (int y = 0; y < h; y++)
                        {
                            Marshal.Copy(bd.Scan0 + y * stride, row, 0, stride);
                            int dst = y * w;
                            for (int x = 0; x < w; x++)
                            {
                                // 1byteに2画素。左(偶数x)が上位4bit
                                byte b = row[x >> 1];
                                indices[dst + x] = (byte)((x % 2 == 0) ? (b >> 4) : (b & 0x0F));
                            }
                        }
                    }
                    finally { src.UnlockBits(bd); }
                }
                else if (src.PixelFormat == PixelFormat.Format1bppIndexed)
                {
                    var bd = src.LockBits(new Rectangle(0, 0, w, h),
                                          ImageLockMode.ReadOnly, PixelFormat.Format1bppIndexed);
                    try
                    {
                        int stride = bd.Stride;
                        var row = new byte[stride];
                        for (int y = 0; y < h; y++)
                        {
                            Marshal.Copy(bd.Scan0 + y * stride, row, 0, stride);
                            int dst = y * w;
                            for (int x = 0; x < w; x++)
                            {
                                int bit = (row[x >> 3] >> (7 - (x & 7))) & 1;
                                indices[dst + x] = (byte)bit;
                            }
                        }
                    }
                    finally { src.UnlockBits(bd); }
                }
                else
                {
                    // まれなIndexed形式は未対応
                    reason = "未対応のIndexed PixelFormatです。";
                    return false;
                }

                // --- 「ユーザー指定色数で絞る」ニーズがある場合のみ、先頭N色に切り詰める ---
                // 既定：登録パレット順をそのまま全部使う
                var finalPalette = pal;

                if (requestedColors > 0 && requestedColors < pal.Length)
                {
                    // 順序を変えずに先頭N色を採用
                    int N = requestedColors;
                    var cut = new Color[N];
                    Array.Copy(pal, cut, N);
                    finalPalette = cut;

                    // N以上のインデックスは 0..N-1 の最近傍にリマップ
                    for (int i = 0; i < indices.Length; i++)
                    {
                        int k = indices[i];
                        if (k >= N)
                        {
                            Color s = pal[k];
                            int best = 0, bestD = int.MaxValue;
                            for (int j = 0; j < N; j++)
                            {
                                var q = finalPalette[j];
                                int dr = s.R - q.R, dg = s.G - q.G, db = s.B - q.B;
                                int d = dr * dr + dg * dg + db * db;
                                if (d < bestD) { bestD = d; best = j; }
                            }
                            indices[i] = (byte)best;
                        }
                    }
                }

                idx = new IndexedImage(w, h, finalPalette, indices);
                return true;
            }


            //-----------------------------------------------------------------------------------------
            // 8bpp Indexed ならそのまま、そうでなければ指定色数で減色して IndexedImage を生成。
            //-----------------------------------------------------------------------------------------
            public static bool TryFromAnyBitmap(Bitmap src, int paletteSize,
                                                out IndexedImage indexed, out string reason)
            {
                // fixedPalette=null → 従来どおりの挙動
                return TryFromAnyBitmap(src, paletteSize, out indexed, out reason, null);
            }

            // 固定パレットが指定されたら、それに丸め込むモード
            public static bool TryFromAnyBitmap(Bitmap src, int paletteSize,
                out IndexedImage indexed, out string reason, Color[] fixedPalette)
            {
                indexed = null;
                reason = null;

                // 固定パレットが無い場合のみ、「8bpp Indexed をそのまま使う」最適化を試す
                if (fixedPalette == null || fixedPalette.Length == 0)
                {
                    if (TryFromIndexedBitmap(src, paletteSize, out indexed, out reason))
                        return true;
                }

                try
                {
                    // 32bpp ARGB にしてから処理（GetPixel 用の安全策。すでに32bppなら Clone だけ）
                    using (var argb = src.PixelFormat == System.Drawing.Imaging.PixelFormat.Format32bppArgb
                                        ? (Bitmap)src.Clone()
                                        : src.Clone(new Rectangle(0, 0, src.Width, src.Height),
                                                    System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        if (fixedPalette != null && fixedPalette.Length > 0)
                        {
                            // ★固定パレットモード：最近傍割り当て
                            indexed = MapToFixedPalette(argb, fixedPalette);
                            return true;
                        }
                        else
                        {
                            // ★従来どおりのメディアンカット減色
                            indexed = MedianCutQuantizer.QuantizeToIndexed(argb, paletteSize);
                            return true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    reason = "量子化に失敗しました: " + ex.Message;
                    return false;
                }
            }

            // 透明は index 0、他は fixedPal の最近傍色へ
            private static IndexedImage MapToFixedPalette(Bitmap src, Color[] fixedPal)
            {
                int w = src.Width;
                int h = src.Height;

                // パレットを組み立て（先頭は透明）
                List<Color> palList = new List<Color>();
                palList.Add(Color.FromArgb(0, 0, 0, 0)); // index 0 = transparent
                for (int i = 0; i < fixedPal.Length; i++)
                    palList.Add(Color.FromArgb(255, fixedPal[i].R, fixedPal[i].G, fixedPal[i].B));
                Color[] palette = palList.ToArray();

                byte[] indices = new byte[w * h];

                using (var bmp32 = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bmp32))
                {
                    g.DrawImage(src, 0, 0, w, h);

                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            Color c = bmp32.GetPixel(x, y);

                            if (c.A == 0)
                            {
                                indices[y * w + x] = 0; // 透明
                                continue;
                            }

                            int r = c.R, g0 = c.G, b = c.B;
                            int best = 1;            // 1..palette.Length-1 を探索
                            int bestDist = int.MaxValue;

                            for (int j = 1; j < palette.Length; j++)
                            {
                                Color pc = palette[j];
                                int dr = r - pc.R;
                                int dg = g0 - pc.G;
                                int db = b - pc.B;
                                int d = dr * dr + dg * dg + db * db;
                                if (d < bestDist)
                                {
                                    bestDist = d;
                                    best = j;
                                    if (bestDist == 0) break;
                                }
                            }

                            indices[y * w + x] = (byte)best;
                        }
                    }
                }

                // IndexedImage を生成（あなたのプロジェクトの Factory/ctor に合わせて）
                return IndexedImageFactory.FromData(w, h, palette, indices);
            }


        }



    }
}
