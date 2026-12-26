

using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartAOI.Core.Imaging
{

    internal static class BmpFastReader
    {
        private static int _fastHits;
        private static int _fallbacks;

        public static int FastPathHits { get { return Volatile.Read(ref _fastHits); } }

        public static int FallbackCount { get { return Volatile.Read(ref _fallbacks); } }

        public static void ResetCounters()
        {
            Interlocked.Exchange(ref _fastHits, 0);
            Interlocked.Exchange(ref _fallbacks, 0);
        }

        public static bool TryLoadScaledCropped(string filePath, int displayW, int displayH,
            int cropW, int cropH, bool toGray, out BitmapSource result)
        {
            bool ok;
            try
            {
                ok = TryLoadCore(filePath, displayW, displayH, cropW, cropH, toGray, out result);
            }
            catch
            {

                result = null;
                ok = false;
            }

            if (ok) Interlocked.Increment(ref _fastHits);
            else Interlocked.Increment(ref _fallbacks);
            return ok;
        }

        public static bool TryLoadCroppedOrigin(string filePath, int cutW, int cutH, out BitmapSource result)
        {
            bool ok;
            try
            {
                ok = TryLoadCroppedOriginCore(filePath, cutW, cutH, out result);
            }
            catch
            {
                result = null;
                ok = false;
            }

            if (ok) Interlocked.Increment(ref _fastHits);
            else Interlocked.Increment(ref _fallbacks);
            return ok;
        }

        private static bool TryLoadCroppedOriginCore(string filePath, int cutW, int cutH, out BitmapSource result)
        {
            result = null;
            if (cutW <= 0 || cutH <= 0 || string.IsNullOrEmpty(filePath)) return false;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan))
            {
                byte[] head = new byte[54];
                if (!ReadExact(fs, head, head.Length)) return false;
                if (head[0] != 0x42 || head[1] != 0x4D) return false;

                int dataOffset = BitConverter.ToInt32(head, 10);
                if (BitConverter.ToInt32(head, 14) != 40) return false;
                int srcW = BitConverter.ToInt32(head, 18);
                int hSigned = BitConverter.ToInt32(head, 22);
                int planes = BitConverter.ToInt16(head, 26);
                int bpp = BitConverter.ToInt16(head, 28);
                int compression = BitConverter.ToInt32(head, 30);

                if (planes != 1 || compression != 0 || bpp != 8) return false;
                if (srcW <= 0 || hSigned == 0) return false;

                bool topDown = hSigned < 0;
                int srcH = topDown ? -hSigned : hSigned;
                int srcStride = (srcW + 3) / 4 * 4;

                if (cutW > srcW || cutH > srcH) return false;
                if (dataOffset < 54 + 1024) return false;
                if (fs.Length < (long)dataOffset + (long)srcStride * srcH) return false;

                fs.Position = dataOffset - 1024;
                byte[] palette = new byte[1024];
                if (!ReadExact(fs, palette, palette.Length)) return false;

                byte[] lut = new byte[256];
                for (int i = 0; i < 256; i++)
                {
                    int b = palette[i * 4], g = palette[i * 4 + 1], r = palette[i * 4 + 2];
                    if (r != g || g != b) return false;
                    lut[i] = (byte)r;
                }

                int cutX = (srcW - cutW) / 2;
                int cutY = (srcH - cutH) / 2;

                var wb = new WriteableBitmap(cutW, cutH, 96, 96, PixelFormats.Gray8, null);
                int dstStride = wb.BackBufferStride;
                byte[] dst = new byte[dstStride * cutH];
                byte[] row = new byte[cutW];

                int yStart = topDown ? 0 : cutH - 1;
                int yStop = topDown ? cutH : -1;
                int yStep = topDown ? 1 : -1;

                for (int y = yStart; y != yStop; y += yStep)
                {

                    int sy = y;
                    int imgRow = cutY + sy;
                    int fileRow = topDown ? imgRow : (srcH - 1 - imgRow);

                    fs.Position = (long)dataOffset + (long)fileRow * srcStride + cutX;
                    if (!ReadExact(fs, row, cutW)) return false;

                    int dRow = y * dstStride;
                    for (int x = 0; x < cutW; x++) dst[dRow + x] = lut[row[x]];
                }

                wb.WritePixels(new Int32Rect(0, 0, cutW, cutH), dst, dstStride, 0);
                wb.Freeze();
                result = wb;
                return true;
            }
        }

        public static bool TryLoadGrayDownsampled(string filePath, int dstW, int dstH, byte[] dst)
        {
            try
            {
                return TryLoadGrayDownsampledCore(filePath, dstW, dstH, dst);
            }
            catch
            {
                return false;
            }
        }

        private static bool ReadRgbHeader(FileStream fs, byte[] head)
        {
            return ReadExact(fs, head, head.Length) && head[0] == 0x42 && head[1] == 0x4D
                && BitConverter.ToInt32(head, 14) == 40 && BitConverter.ToInt16(head, 26) == 1
                && BitConverter.ToInt32(head, 30) == 0;
        }

        private static class Luminance
        {
            private static readonly double[] Linear = new double[256];
            private static readonly byte[] Srgb = new byte[65536];

            static Luminance()
            {
                for (int i = 0; i < Linear.Length; i++)
                {
                    double c = i / 255.0;
                    Linear[i] = c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
                }
                for (int i = 0; i < Srgb.Length; i++)
                {
                    double c = i / 65535.0;
                    Srgb[i] = (byte)(255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055) + 0.5);
                }
            }

            public static byte Gray(byte b, byte g, byte r)
                => Srgb[(int)((0.2126 * Linear[r] + 0.7152 * Linear[g] + 0.0722 * Linear[b]) * 65535 + 0.5)];
        }

        public static bool TryLoadFullGray8(string filePath, out int width, out int height, out byte[] gray)
        {
            width = height = 0;
            gray = null;
            try
            {
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
                var head = new byte[54];
                if (!ReadRgbHeader(fs, head)) return false;
                int offset = BitConverter.ToInt32(head, 10);
                int w = BitConverter.ToInt32(head, 18);
                int signedHeight = BitConverter.ToInt32(head, 22);
                int bpp = BitConverter.ToInt16(head, 28);
                if (offset < 54 || w <= 0 || signedHeight == 0 || (bpp != 8 && bpp != 24 && bpp != 32)) return false;
                int h = Math.Abs(signedHeight);
                int step = bpp / 8;
                int stride = checked(w * step + 3) & ~3;
                if (fs.Length < offset + (long)stride * h) return false;

                byte[] lut = null;
                bool identity = false;
                if (bpp == 8)
                {
                    int count = BitConverter.ToInt32(head, 46);
                    if (count == 0) count = 256;
                    if (count < 1 || count > 256 || offset < 54 + count * 4) return false;
                    var palette = new byte[count * 4];
                    if (!ReadExact(fs, palette, palette.Length)) return false;
                    lut = new byte[count];
                    identity = count == 256;
                    for (int i = 0; i < count; i++)
                    {
                        byte b = palette[4 * i], g = palette[4 * i + 1], r = palette[4 * i + 2];
                        lut[i] = b == g && g == r ? r : Luminance.Gray(b, g, r);
                        if (lut[i] != i) identity = false;
                    }
                }

                fs.Position = offset;
                var pixels = new byte[checked(w * h)];
                var row = new byte[stride];
                for (int y = 0; y < h; y++)
                {
                    if (!ReadExact(fs, row, stride)) return false;
                    int dst = (signedHeight < 0 ? y : h - 1 - y) * w;
                    if (identity)
                        Buffer.BlockCopy(row, 0, pixels, dst, w);
                    else if (lut != null)
                        for (int x = 0; x < w; x++) pixels[dst + x] = lut[row[x]];
                    else
                        for (int x = 0, p = 0; x < w; x++, p += step)
                            pixels[dst + x] = Luminance.Gray(row[p], row[p + 1], row[p + 2]);
                }
                width = w;
                height = h;
                gray = pixels;
                return true;
            }
            catch { return false; }
        }

        private static bool TryLoadGrayDownsampledCore(string filePath, int dstW, int dstH, byte[] dst)
        {
            if (dst == null || dstW <= 0 || dstH <= 0) return false;
            if (dst.Length < dstW * dstH) return false;
            if (string.IsNullOrEmpty(filePath)) return false;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan))
            {
                byte[] head = new byte[54];
                if (!ReadRgbHeader(fs, head)) return false;

                int dataOffset = BitConverter.ToInt32(head, 10);
                int srcW = BitConverter.ToInt32(head, 18);
                int hSigned = BitConverter.ToInt32(head, 22);
                if (BitConverter.ToInt16(head, 28) != 8) return false;
                if (srcW <= 0 || hSigned == 0) return false;

                bool topDown = hSigned < 0;
                int srcH = topDown ? -hSigned : hSigned;
                int srcStride = (srcW + 3) / 4 * 4;

                if (dataOffset < 54 + 1024) return false;
                if (fs.Length < (long)dataOffset + (long)srcStride * srcH) return false;

                fs.Position = dataOffset - 1024;
                byte[] palette = new byte[1024];
                if (!ReadExact(fs, palette, palette.Length)) return false;

                byte[] lut = new byte[256];
                bool identity = true;
                for (int i = 0; i < 256; i++)
                {
                    int b = palette[i * 4], g = palette[i * 4 + 1], r = palette[i * 4 + 2];
                    if (r != g || g != b) return false;
                    lut[i] = (byte)r;
                    if (lut[i] != (byte)i) identity = false;
                }

                int yStart = topDown ? 0 : dstH - 1;
                int yStop = topDown ? dstH : -1;
                int yStep = topDown ? 1 : -1;

                int nx = srcW / dstW, ny = srcH / dstH;
                if (nx >= 2 && ny >= 2 && nx * dstW == srcW && ny * dstH == srcH)
                {
                    byte[] rowA = new byte[srcW];
                    bool pair2x2 = (nx == 2 && ny == 2);
                    byte[] rowB = pair2x2 ? new byte[srcW] : null;
                    int[] acc = pair2x2 ? null : new int[dstW];

                    for (int y = yStart; y != yStop; y += yStep)
                    {
                        int dRow = y * dstW;

                        if (pair2x2)
                        {

                            int syFirst = topDown ? (y * 2) : (y * 2 + 1);
                            int sySecond = topDown ? (y * 2 + 1) : (y * 2);

                            if (!ReadBmpRow(fs, dataOffset, srcH, srcStride, topDown, syFirst, rowA)) return false;
                            if (!ReadBmpRow(fs, dataOffset, srcH, srcStride, topDown, sySecond, rowB)) return false;

                            if (identity)
                            {
                                for (int x = 0; x < dstW; x++)
                                {
                                    int sx = x * 2;
                                    dst[dRow + x] = (byte)((rowA[sx] + rowA[sx + 1] + rowB[sx] + rowB[sx + 1]) >> 2);
                                }
                            }
                            else
                            {
                                for (int x = 0; x < dstW; x++)
                                {
                                    int sx = x * 2;
                                    int s = lut[rowA[sx]] + lut[rowA[sx + 1]] + lut[rowB[sx]] + lut[rowB[sx + 1]];
                                    dst[dRow + x] = (byte)(s >> 2);
                                }
                            }
                            continue;
                        }

                        Array.Clear(acc, 0, dstW);
                        for (int k = 0; k < ny; k++)
                        {
                            int sy = topDown ? (y * ny + k) : (y * ny + (ny - 1 - k));
                            if (!ReadBmpRow(fs, dataOffset, srcH, srcStride, topDown, sy, rowA)) return false;

                            if (identity)
                            {
                                for (int x = 0; x < dstW; x++)
                                {
                                    int sx = x * nx, s = 0;
                                    for (int j = 0; j < nx; j++) s += rowA[sx + j];
                                    acc[x] += s;
                                }
                            }
                            else
                            {
                                for (int x = 0; x < dstW; x++)
                                {
                                    int sx = x * nx, s = 0;
                                    for (int j = 0; j < nx; j++) s += lut[rowA[sx + j]];
                                    acc[x] += s;
                                }
                            }
                        }

                        int n = nx * ny;
                        for (int x = 0; x < dstW; x++) dst[dRow + x] = (byte)(acc[x] / n);
                    }
                    return true;
                }

                double scaleX = (double)srcW / dstW;
                double scaleY = (double)srcH / dstH;
                if (scaleX < 1.5 || scaleY < 1.5) return false;

                int[] x0Arr = new int[dstW];
                int[] x1Arr = new int[dstW];
                for (int x = 0; x < dstW; x++)
                {
                    int x0 = Clamp((int)(x * scaleX), 0, srcW - 1);
                    int x1 = Clamp((int)((x + 1) * scaleX), x0 + 1, srcW);
                    x0Arr[x] = x0;
                    x1Arr[x] = x1;
                }

                byte[] rowGen = new byte[srcW];
                int[] accGen = new int[dstW];

                for (int y = yStart; y != yStop; y += yStep)
                {
                    int y0 = Clamp((int)(y * scaleY), 0, srcH - 1);
                    int y1 = Clamp((int)((y + 1) * scaleY), y0 + 1, srcH);

                    Array.Clear(accGen, 0, dstW);

                    int syStart = topDown ? y0 : y1 - 1;
                    int syStop = topDown ? y1 : y0 - 1;
                    int syStep = topDown ? 1 : -1;

                    for (int sy = syStart; sy != syStop; sy += syStep)
                    {
                        if (!ReadBmpRow(fs, dataOffset, srcH, srcStride, topDown, sy, rowGen)) return false;

                        if (identity)
                        {
                            for (int x = 0; x < dstW; x++)
                            {
                                int x0 = x0Arr[x], x1 = x1Arr[x], s = 0;
                                for (int sx = x0; sx < x1; sx++) s += rowGen[sx];
                                accGen[x] += s;
                            }
                        }
                        else
                        {
                            for (int x = 0; x < dstW; x++)
                            {
                                int x0 = x0Arr[x], x1 = x1Arr[x], s = 0;
                                for (int sx = x0; sx < x1; sx++) s += lut[rowGen[sx]];
                                accGen[x] += s;
                            }
                        }
                    }

                    int dRow = y * dstW;
                    int rows = y1 - y0;
                    for (int x = 0; x < dstW; x++)
                    {
                        int n = rows * (x1Arr[x] - x0Arr[x]);
                        if (n <= 0) n = 1;
                        dst[dRow + x] = (byte)(accGen[x] / n);
                    }
                }
            }

            return true;
        }

        private static bool ReadBmpRow(FileStream fs, int dataOffset, int srcH, int srcStride,
                                       bool topDown, int imgRow, byte[] buf)
        {
            if (imgRow < 0 || imgRow >= srcH) return false;
            int fileRow = topDown ? imgRow : (srcH - 1 - imgRow);
            fs.Position = (long)dataOffset + (long)fileRow * srcStride;
            return ReadExact(fs, buf, buf.Length);
        }

        private static bool TryLoadCore(string filePath, int displayW, int displayH,
            int cropW, int cropH, bool toGray, out BitmapSource result)
        {
            result = null;
            if (displayW <= 0 || displayH <= 0 || cropW <= 0 || cropH <= 0) return false;
            if (string.IsNullOrEmpty(filePath)) return false;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan))
            {

                byte[] head = new byte[54];
                if (!ReadExact(fs, head, head.Length)) return false;
                if (head[0] != 0x42 || head[1] != 0x4D) return false;

                int dataOffset = BitConverter.ToInt32(head, 10);
                if (BitConverter.ToInt32(head, 14) != 40) return false;
                int srcW = BitConverter.ToInt32(head, 18);
                int hSigned = BitConverter.ToInt32(head, 22);
                int planes = BitConverter.ToInt16(head, 26);
                int bpp = BitConverter.ToInt16(head, 28);
                int compression = BitConverter.ToInt32(head, 30);

                if (planes != 1 || compression != 0 || bpp != 8) return false;
                if (srcW <= 0 || hSigned == 0) return false;

                bool topDown = hSigned < 0;
                int srcH = topDown ? -hSigned : hSigned;
                int srcStride = (srcW + 3) / 4 * 4;

                if (dataOffset < 54 + 1024) return false;
                if (fs.Length < (long)dataOffset + (long)srcStride * srcH) return false;

                fs.Position = dataOffset - 1024;
                byte[] palette = new byte[1024];
                if (!ReadExact(fs, palette, palette.Length)) return false;

                byte[] lut = new byte[256];
                for (int i = 0; i < 256; i++)
                {
                    int b = palette[i * 4], g = palette[i * 4 + 1], r = palette[i * 4 + 2];
                    if (r != g || g != b) return false;
                    lut[i] = (byte)r;
                }

                int cutW = Clamp((int)Math.Round(srcW * (double)cropW / displayW), 1, srcW);
                int cutH = Clamp((int)Math.Round(srcH * (double)cropH / displayH), 1, srcH);
                int cutX = (srcW - cutW) / 2;
                int cutY = (srcH - cutH) / 2;

                double scaleX = (double)cutW / cropW;
                double scaleY = (double)cutH / cropH;

                if (scaleX < 1.5 || scaleY < 1.5) return false;

                var wb = new WriteableBitmap(cropW, cropH, 96, 96,
                    toGray ? PixelFormats.Gray8 : PixelFormats.Bgr24, null);
                int dstStride = wb.BackBufferStride;
                byte[] dst = new byte[dstStride * cropH];

                byte[] row = new byte[cutW];
                int[] acc = new int[cropW];

                int yStart = topDown ? 0 : cropH - 1;
                int yStop = topDown ? cropH : -1;
                int yStep = topDown ? 1 : -1;

                for (int y = yStart; y != yStop; y += yStep)
                {
                    int y0 = Clamp((int)(y * scaleY), 0, cutH - 1);
                    int y1 = Clamp((int)((y + 1) * scaleY), y0 + 1, cutH);

                    Array.Clear(acc, 0, cropW);

                    int syStart = topDown ? y0 : y1 - 1;
                    int syStop = topDown ? y1 : y0 - 1;
                    int syStep = topDown ? 1 : -1;

                    for (int sy = syStart; sy != syStop; sy += syStep)
                    {
                        int imgRow = cutY + sy;
                        int fileRow = topDown ? imgRow : (srcH - 1 - imgRow);

                        fs.Position = (long)dataOffset + (long)fileRow * srcStride + cutX;
                        if (!ReadExact(fs, row, cutW)) return false;

                        for (int x = 0; x < cropW; x++)
                        {
                            int x0 = Clamp((int)(x * scaleX), 0, cutW - 1);
                            int x1 = Clamp((int)((x + 1) * scaleX), x0 + 1, cutW);

                            int sum = 0;
                            for (int sx = x0; sx < x1; sx++) sum += lut[row[sx]];
                            acc[x] += sum;
                        }
                    }

                    int dRow = y * dstStride;
                    int rows = y1 - y0;
                    for (int x = 0; x < cropW; x++)
                    {
                        int x0 = Clamp((int)(x * scaleX), 0, cutW - 1);
                        int x1 = Clamp((int)((x + 1) * scaleX), x0 + 1, cutW);

                        int n = rows * (x1 - x0);
                        if (n <= 0) n = 1;
                        byte g = (byte)(acc[x] / n);

                        if (toGray)
                        {
                            dst[dRow + x] = g;
                        }
                        else
                        {

                            int p = dRow + x * 3;
                            dst[p] = g; dst[p + 1] = g; dst[p + 2] = g;
                        }
                    }
                }

                wb.WritePixels(new Int32Rect(0, 0, cropW, cropH), dst, dstStride, 0);
                wb.Freeze();
                result = wb;

                return true;
            }
        }

        private static bool ReadExact(FileStream fs, byte[] buf, int count)
        {
            int off = 0;
            while (off < count)
            {
                int n = fs.Read(buf, off, count - off);
                if (n <= 0) return false;
                off += n;
            }
            return true;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
