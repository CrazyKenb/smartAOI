
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using SmartAOI.Core.Localization;
namespace SmartAOI.Core.Imaging
{

    public static class TileBitmapFactory
    {

        public const byte PlaceholderGray = 128;

        public static Action<string> LogWarning { get; set; }

        private static void Warn(string message)
        {
            var handler = LogWarning;
            if (handler != null)
            {
                try { handler(message); } catch { }
            }
        }

        public static BitmapSource LoadScaledCropped(
            string filePath, int displayW, int displayH, int cropW, int cropH,
            bool toGray = true, bool fallbackToPlaceholder = true)
        {
            try
            {
                if (displayW <= 0 || displayH <= 0 || cropW <= 0 || cropH <= 0)
                    throw new ArgumentException(Loc.T("S.Err.InvalidSize"));

                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                    throw new FileNotFoundException(Loc.T("S.Err.ImageNotExist") + filePath);

                BitmapSource fast;
                if (BmpFastReader.TryLoadScaledCropped(filePath, displayW, displayH, cropW, cropH, toGray, out fast))
                    return fast;

                BitmapSource src = DecodeNormalized(filePath, toGray);
                if (src == null) throw new InvalidOperationException(Loc.T("S.Err.DecodeFailed") + filePath);

                int cutW = Clamp((int)Math.Round(src.PixelWidth * (double)cropW / displayW), 1, src.PixelWidth);
                int cutH = Clamp((int)Math.Round(src.PixelHeight * (double)cropH / displayH), 1, src.PixelHeight);
                int cutX = (src.PixelWidth - cutW) / 2;
                int cutY = (src.PixelHeight - cutH) / 2;

                return Resample(src, cutX, cutY, cutW, cutH, cropW, cropH, toGray);
            }
            catch (Exception ex)
            {
                Warn(Loc.T("S.Err.ReadFailed") + filePath + ": " + ex.Message);
                if (!fallbackToPlaceholder) return null;
                return CreatePlaceholder(cropW, cropH, PlaceholderGray, toGray);
            }
        }

        public static BitmapSource CreatePlaceholder(int width, int height, byte gray = PlaceholderGray, bool toGray = true)
        {
            if (width <= 0 || height <= 0) return null;

            int bpp = toGray ? 1 : 3;
            var wb = new WriteableBitmap(width, height, 96, 96,
                toGray ? PixelFormats.Gray8 : PixelFormats.Bgr24, null);

            int stride = wb.BackBufferStride;
            byte[] buf = new byte[stride * height];
            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int p = row + x * bpp;
                    buf[p] = gray;
                    if (bpp == 3) { buf[p + 1] = gray; buf[p + 2] = gray; }
                }
            }

            wb.WritePixels(new Int32Rect(0, 0, width, height), buf, stride, 0);
            wb.Freeze();
            return wb;
        }

        public static BitmapSource Clone(BitmapSource src)
        {
            if (src == null) return null;

            var converted = new FormatConvertedBitmap();
            converted.BeginInit();
            converted.Source = src;
            converted.DestinationFormat = src.Format;
            converted.EndInit();
            converted.Freeze();
            return converted;
        }

        private static BitmapSource DecodeNormalized(string filePath, bool toGray)
        {
            string full = Path.GetFullPath(filePath);
            var decoder = BitmapDecoder.Create(
                new Uri(full, UriKind.Absolute),
                BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            if (decoder.Frames.Count == 0) return null;
            BitmapSource frame = decoder.Frames[0];

            PixelFormat want = toGray ? PixelFormats.Gray8 : PixelFormats.Bgr24;
            if (frame.Format != want)
            {
                var conv = new FormatConvertedBitmap(frame, want, null, 0);
                conv.Freeze();
                frame = conv;
            }
            else if (!frame.IsFrozen)
            {
                frame.Freeze();
            }

            return frame;
        }

        private static BitmapSource Resample(
            BitmapSource src, int cutX, int cutY, int cutW, int cutH,
            int dstW, int dstH, bool gray)
        {
            int srcBpp = gray ? 1 : 3;
            int srcStride = ((src.PixelWidth * src.Format.BitsPerPixel) + 7) / 8;
            byte[] srcBuf = new byte[srcStride * src.PixelHeight];
            src.CopyPixels(srcBuf, srcStride, 0);

            var wb = new WriteableBitmap(dstW, dstH, 96, 96,
                gray ? PixelFormats.Gray8 : PixelFormats.Bgr24, null);
            int dstStride = wb.BackBufferStride;
            byte[] dstBuf = new byte[dstStride * dstH];

            double scaleX = (double)cutW / dstW;
            double scaleY = (double)cutH / dstH;
            bool box = (scaleX >= 1.5 || scaleY >= 1.5);

            for (int y = 0; y < dstH; y++)
            {
                int dstRow = y * dstStride;

                if (box)
                {
                    int y0 = Clamp((int)(y * scaleY), 0, cutH - 1);
                    int y1 = Clamp((int)((y + 1) * scaleY), y0 + 1, cutH);
                    y0 += cutY;
                    y1 += cutY;

                    for (int x = 0; x < dstW; x++)
                    {
                        int x0 = Clamp((int)(x * scaleX), 0, cutW - 1);
                        int x1 = Clamp((int)((x + 1) * scaleX), x0 + 1, cutW);
                        x0 += cutX;
                        x1 += cutX;

                        long s0 = 0, s1 = 0, s2 = 0, n = 0;
                        for (int sy = y0; sy < y1; sy++)
                        {
                            int sr = sy * srcStride;
                            for (int sx = x0; sx < x1; sx++)
                            {
                                int p = sr + sx * srcBpp;
                                if (gray)
                                {
                                    s0 += srcBuf[p];
                                }
                                else
                                {
                                    s0 += srcBuf[p];
                                    s1 += srcBuf[p + 1];
                                    s2 += srcBuf[p + 2];
                                }
                                n++;
                            }
                        }
                        if (n == 0) n = 1;

                        int dp = dstRow + x * srcBpp;
                        dstBuf[dp] = (byte)(s0 / n);
                        if (!gray)
                        {
                            dstBuf[dp + 1] = (byte)(s1 / n);
                            dstBuf[dp + 2] = (byte)(s2 / n);
                        }
                    }
                }
                else
                {
                    double sry = (y + 0.5) * scaleY - 0.5;
                    sry = ClampD(sry, 0, cutH - 1);
                    int iy0 = (int)sry;
                    int iy1 = iy0 + 1 < cutH ? iy0 + 1 : iy0;
                    double fy = sry - iy0;
                    int rowA = (cutY + iy0) * srcStride;
                    int rowB = (cutY + iy1) * srcStride;

                    for (int x = 0; x < dstW; x++)
                    {
                        double srx = (x + 0.5) * scaleX - 0.5;
                        srx = ClampD(srx, 0, cutW - 1);
                        int ix0 = (int)srx;
                        int ix1 = ix0 + 1 < cutW ? ix0 + 1 : ix0;
                        double fx = srx - ix0;

                        int pA0 = rowA + (cutX + ix0) * srcBpp;
                        int pA1 = rowA + (cutX + ix1) * srcBpp;
                        int pB0 = rowB + (cutX + ix0) * srcBpp;
                        int pB1 = rowB + (cutX + ix1) * srcBpp;

                        int dp = dstRow + x * srcBpp;

                        if (gray)
                        {
                            double v = Lerp(
                                Lerp(srcBuf[pA0], srcBuf[pA1], fx),
                                Lerp(srcBuf[pB0], srcBuf[pB1], fx), fy);
                            dstBuf[dp] = (byte)Clamp((int)Math.Round(v), 0, 255);
                        }
                        else
                        {
                            for (int ch = 0; ch < 3; ch++)
                            {
                                double v = Lerp(
                                    Lerp(srcBuf[pA0 + ch], srcBuf[pA1 + ch], fx),
                                    Lerp(srcBuf[pB0 + ch], srcBuf[pB1 + ch], fx), fy);
                                dstBuf[dp + ch] = (byte)Clamp((int)Math.Round(v), 0, 255);
                            }
                        }
                    }
                }
            }

            wb.WritePixels(new Int32Rect(0, 0, dstW, dstH), dstBuf, dstStride, 0);
            wb.Freeze();
            return wb;
        }

        private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static double ClampD(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

    }
}
