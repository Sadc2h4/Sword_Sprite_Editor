using B_s_Sprite_Editor;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

public static class MedianCutQuantizer
{
    //-----------------------------------------------------------------------------------------
    // 読横一列のパレット番号を描くパーツ（スクロール連動もするようにする）
    //-----------------------------------------------------------------------------------------
    private struct Color32 { public byte R, G, B; public int Count; }

    private sealed class ColorBox
    {
        public int Rmin = 255, Rmax = 0, Gmin = 255, Gmax = 0, Bmin = 255, Bmax = 0;
        public List<Color32> Colors = new List<Color32>();
        public int PixelCount;

        public void Add(Color32 c)
        {
            Colors.Add(c);
            if (c.R < Rmin) Rmin = c.R; if (c.R > Rmax) Rmax = c.R;
            if (c.G < Gmin) Gmin = c.G; if (c.G > Gmax) Gmax = c.G;
            if (c.B < Bmin) Bmin = c.B; if (c.B > Bmax) Bmax = c.B;
            PixelCount += c.Count;
        }
        public int RangeR() => Rmax - Rmin;
        public int RangeG() => Gmax - Gmin;
        public int RangeB() => Bmax - Bmin;
    }

    //-----------------------------------------------------------------------------------------
    // フルカラー画像を指定色数（<=256）に減色し IndexedImage を返す（unsafe不使用）
    // 8bpp Indexedならそのまま読み取る
    //-----------------------------------------------------------------------------------------
    public static IndexedImage QuantizeToIndexed(Bitmap src, int paletteSize)
    {
        if (src.PixelFormat == PixelFormat.Format8bppIndexed)
        {
            if (IndexedImage.TryFromBitmap(src, out var idx0, out _))
                return idx0;
        }

        int w = src.Width, h = src.Height;
        var rect = new Rectangle(0, 0, w, h);
        bool hasTransparent = false;

        // ---- 32bppに正規化して「byte配列」に吸い出す（1回目：色頻度集計）
        var dict = new Dictionary<int, Color32>(1 << 15);

        using (var normalized = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(normalized))
        {
            g.DrawImage(src, 0, 0, w, h);

            var data = normalized.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int bytes = stride * h;
                var buf = new byte[bytes];                
                Marshal.Copy(data.Scan0, buf, 0, bytes);

                for (int y = 0; y < h; y++)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int off = rowOff + x * 4;
                        byte b = buf[off + 0];
                        byte gch = buf[off + 1];
                        byte r = buf[off + 2];
                        byte a = buf[off + 3];

                        // ★ 透明検出
                        bool isTrans = (a == 0);
                        if (isTrans)
                        {
                            hasTransparent = true;
                            continue;                   // 減色用ヒストグラムには入れない
                        }

                        int key = (r << 16) | (gch << 8) | b;

                        if (!dict.TryGetValue(key, out var c))
                            c = new Color32 { R = r, G = gch, B = b, Count = 1 };
                        else
                            c.Count++;
                        dict[key] = c;
                    }
                }
            }
            finally { normalized.UnlockBits(data); }
        }

        // 透明(A=0)をパレット0番に割り当てる前提で、不透明のターゲット色数を計算
        paletteSize = Math.Max(1, Math.Min(256, paletteSize));
        int opaqueTarget = hasTransparent ? Math.Max(1, paletteSize - 1)
                                  : paletteSize;

        // ---- メディアンカットでパレット生成
        var root = new ColorBox();
        foreach (var kv in dict) root.Add(kv.Value);

        var boxes = new List<ColorBox> { root };
        while (boxes.Count < opaqueTarget)
        {
            int splitIndex = -1, bestRange = -1;
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i];
                if (b.Colors.Count < 2) continue;
                int range = Math.Max(b.RangeR(), Math.Max(b.RangeG(), b.RangeB()));
                if (range > bestRange) { bestRange = range; splitIndex = i; }
            }
            if (splitIndex < 0) break;

            var box = boxes[splitIndex];
            int axis = 0;
            if (box.RangeG() >= box.RangeR() && box.RangeG() >= box.RangeB()) axis = 1;
            else if (box.RangeB() >= box.RangeR() && box.RangeB() >= box.RangeG()) axis = 2;

            box.Colors.Sort((a, b) => axis == 0 ? a.R.CompareTo(b.R) :
                                       axis == 1 ? a.G.CompareTo(b.G) :
                                                   a.B.CompareTo(b.B));

            int half = box.PixelCount / 2, acc = 0, cut = 1;
            for (int i = 0; i < box.Colors.Count; i++)
            {
                acc += box.Colors[i].Count;
                if (acc >= half) { cut = Math.Max(1, i); break; }
            }

            var left = new ColorBox(); var right = new ColorBox();
            for (int i = 0; i < box.Colors.Count; i++)
                (i < cut ? left : right).Add(box.Colors[i]);

            boxes.RemoveAt(splitIndex);
            boxes.Add(left); boxes.Add(right);
        }

        var opaquePalette = new Color[Math.Min(opaqueTarget, boxes.Count)];
        for (int i = 0; i < opaquePalette.Length; i++)
        {
            long rSum = 0, gSum = 0, bSum = 0, cnt = 0;
            foreach (var c in boxes[i].Colors)
            {
                rSum += (long)c.R * c.Count;
                gSum += (long)c.G * c.Count;
                bSum += (long)c.B * c.Count;
                cnt += c.Count;
            }
            if (cnt == 0) cnt = 1;
            opaquePalette[i] = Color.FromArgb((int)(rSum / cnt), (int)(gSum / cnt), (int)(bSum / cnt));
        }

        // 不透明パレットは既に opaquePalette[] に入っている前提
        int total = hasTransparent ? 1 + opaquePalette.Length
                                   : opaquePalette.Length;

        var palette = new Color[total];
        if (hasTransparent)
        {
            palette[0] = Color.FromArgb(0, 0, 0, 0); // 0番は透明
            for (int i = 0; i < opaquePalette.Length; i++)
                palette[i + 1] = Color.FromArgb(255, opaquePalette[i].R, opaquePalette[i].G, opaquePalette[i].B);
        }
        else
        {
            for (int i = 0; i < opaquePalette.Length; i++)
                palette[i] = Color.FromArgb(255, opaquePalette[i].R, opaquePalette[i].G, opaquePalette[i].B);
        }

        // ---- もう一度 byte配列として全画素を読み、最も近い色へマッピング
        var indices = new byte[w * h];

        var pr = new int[palette.Length];
        var pg = new int[palette.Length];
        var pb = new int[palette.Length];
        for (int i = 0; i < palette.Length; i++)
        {
            pr[i] = palette[i].R; pg[i] = palette[i].G; pb[i] = palette[i].B;
        }

        using (var normalized2 = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g2 = Graphics.FromImage(normalized2))
        {
            g2.DrawImage(src, 0, 0, w, h);

            var data2 = normalized2.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data2.Stride;
                int bytes = stride * h;
                var buf = new byte[bytes];
                Marshal.Copy(data2.Scan0, buf, 0, bytes);

                for (int y = 0; y < h; y++)
                {
                    int rowOff = y * stride;
                    int dst = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        int off = rowOff + x * 4;
                        int b = buf[off + 0];
                        int gch = buf[off + 1];
                        int r = buf[off + 2];
                        int a = buf[off + 3];

                        if (hasTransparent && a == 0)
                        {
                            indices[dst + x] = 0; // 透明がある時のみ0を使う
                            continue;
                        }
                        
                        // 探索範囲：透明あり→1..、透明なし→0..
                        int start = hasTransparent ? 1 : 0;
                        int bestIdx = start, bestDist = int.MaxValue;
                        for (int i = start; i < palette.Length; i++)
                        {
                            int dr = r - pr[i], dg = gch - pg[i], db = b - pb[i];
                            int d = dr * dr + dg * dg + db * db;
                            if (d < bestDist) { bestDist = d; bestIdx = i; }
                        }
                        indices[dst + x] = (byte)bestIdx;
                    }
                }
            }
            finally { normalized2.UnlockBits(data2); }
        }

        // ---- IndexedImage を生成（専用のファクトリがなければ反射 or 追加メソッド）
        return IndexedImageFactory.FromData(w, h, palette, indices);
    }
    internal static class IndexedImageFactory
    {
        public static IndexedImage FromData(int w, int h, Color[] palette, byte[] indices)
        {
            // private ctor を呼びたいので、同一アセンブリ内なら internal コンストラクタに変更でもOK
            var ctor = typeof(IndexedImage).GetConstructor(
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
                null, new[] { typeof(int), typeof(int), typeof(Color[]), typeof(byte[]) }, null);
            return new IndexedImage(w, h, palette.ToArray(), indices);
        }
    }
}
