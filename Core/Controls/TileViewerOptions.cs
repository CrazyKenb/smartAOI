

using System.Windows.Media;

namespace SmartAOI.Core.Controls
{

    public static class TileViewerOptions
    {

        public const double MaxScale = 8.0;

        public const double MinScale = 1.0 / 8.0;

        public const bool ZoomOutBeyondFit = true;

        public const double WheelZoomStep = 1.15;

        public const double MinScreenPxPerMm = 1.25;

        public const double DefaultSourcePxPerMm = 209.2;

        public static double MinScaleFor(double tilePixelsPerMm)
        {
            return tilePixelsPerMm > 0 ? MinScreenPxPerMm / tilePixelsPerMm : MinScale;
        }

        public static double MaxScaleFor(double tilePixelsPerMm, double sourcePxPerMm)
        {
            if (tilePixelsPerMm <= 0) return System.Math.Max(MaxScale, 16.0);
            double src = sourcePxPerMm > 0 ? sourcePxPerMm : DefaultSourcePxPerMm;
            return System.Math.Max(16.0, (src / tilePixelsPerMm) * 5.0);
        }

        public static readonly int[] TileSampleDivisors = { 2, 3, 4, 6, 8 };

        public const double MinSourceScaleRatio = 1.5;

        public static double PixelsPerMmFor(double sourcePxPerMm, int divisor)
        {
            double src = sourcePxPerMm > 0 ? sourcePxPerMm : DefaultSourcePxPerMm;
            return divisor > 0 ? src / divisor : src;
        }

        public static double DivisorFor(double sourcePxPerMm, double pixelsPerMm)
        {
            double src = sourcePxPerMm > 0 ? sourcePxPerMm : DefaultSourcePxPerMm;
            return pixelsPerMm > 0 ? src / pixelsPerMm : 0;
        }

        public static bool IsFastPathDivisor(int divisor)
        {
            return divisor >= MinSourceScaleRatio;
        }

        public static long EstimateTileBytes(int cropW, int cropH, int cellCount)
        {
            if (cropW <= 0 || cropH <= 0 || cellCount <= 0) return 0;
            return (long)cropW * cropH * cellCount;
        }

        public static readonly Color BackgroundColor = Color.FromRgb(0x00, 0x00, 0x00);

        public static readonly Color PlaceholderColor = Color.FromRgb(0x80, 0x80, 0x80);

        public static readonly Color TileBorderColor = Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF);

        public const bool ShowEmptyPlaceholder = true;

        public const bool ShowTileBorder = false;

        public const double TileBleedPixels = 1.0;

        public const double DragThreshold = 5.0;

        public const double MinFontScreenPx = 6.0;

    }
}
