

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SmartAOI.Core.Controls
{

    public class OverlayDrawContext
    {
        private readonly DrawingContext _dc;

        private const double MinFontScreenPx = TileViewerOptions.MinFontScreenPx;

        public double Scale { get; private set; }

        private Color _color = Colors.Red;
        private bool _fill;
        private double _lineWidth = 1.0;
        private double[] _lineStyle;
        private string _fontFamily = "Consolas";
        private double _fontSizePt = 14.0;

        internal OverlayDrawContext(DrawingContext dc, double scale)
        {
            _dc = dc;
            Scale = (scale <= 1e-9) ? 1.0 : scale;
        }

        public void SetColor(string color)
        {
            _color = ParseColor(color);
        }

        public void SetDraw(string mode)
        {
            _fill = !string.IsNullOrEmpty(mode) &&
                    mode.Equals("fill", StringComparison.OrdinalIgnoreCase);
        }

        public void SetLineWidth(double width)
        {
            _lineWidth = width <= 0 ? 1.0 : width;
        }

        public void SetLineStyle(double[] pattern)
        {
            _lineStyle = (pattern == null || pattern.Length == 0) ? null : pattern;
        }

        public void SetFont(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return;

            int idx = spec.LastIndexOf('-');
            if (idx > 0 && idx < spec.Length - 1)
            {
                _fontFamily = spec.Substring(0, idx);

                double size;
                if (double.TryParse(spec.Substring(idx + 1), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out size) && size > 0)
                {
                    _fontSizePt = size;
                }
            }
            else
            {
                _fontFamily = spec;
            }
        }

        public void DispCircle(double row, double col, double radius)
        {
            if (radius <= 0) return;

            var geo = new EllipseGeometry(new Point(col, row), radius, radius);
            geo.Freeze();
            DrawGeometry(geo);
        }

        public void DispRectangle1(double row1, double col1, double row2, double col2)
        {
            var rect = new Rect(
                new Point(Math.Min(col1, col2), Math.Min(row1, row2)),
                new Point(Math.Max(col1, col2), Math.Max(row1, row2)));

            if (rect.Width <= 0 || rect.Height <= 0) return;

            if (_fill) _dc.DrawRectangle(GetBrush(_color), null, rect);
            else _dc.DrawRectangle(null, CreatePen(), rect);
        }

        public void DispRectangle2(double row, double col, double phi, double halfW, double halfH)
        {
            if (halfW <= 0 || halfH <= 0) return;

            double cos = Math.Cos(phi), sin = Math.Sin(phi);

            double dx1 = cos * halfW, dy1 = sin * halfW;
            double dx2 = -sin * halfH, dy2 = cos * halfH;

            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(col - dx1 - dx2, row - dy1 - dy2), _fill, true);
                ctx.LineTo(new Point(col + dx1 - dx2, row + dy1 - dy2), true, false);
                ctx.LineTo(new Point(col + dx1 + dx2, row + dy1 + dy2), true, false);
                ctx.LineTo(new Point(col - dx1 + dx2, row - dy1 + dy2), true, false);
            }
            geo.Freeze();

            DrawGeometry(geo);
        }

        public void DispLine(double row1, double col1, double row2, double col2)
        {
            _dc.DrawLine(CreatePen(), new Point(col1, row1), new Point(col2, row2));
        }

        public void DispCross(double row, double col, double size, double angleRad)
        {
            double cos = Math.Cos(angleRad), sin = Math.Sin(angleRad);
            double dx = cos * size, dy = sin * size;

            var pen = CreatePen();
            _dc.DrawLine(pen, new Point(col - dx, row - dy), new Point(col + dx, row + dy));
            _dc.DrawLine(pen, new Point(col - dy, row + dx), new Point(col + dy, row - dx));
        }

        public void DispPoint(double row, double col)
        {
            DispCross(row, col, 3.0 / Scale, 0);
        }

        public void DispTriangle(double r1, double c1, double r2, double c2, double r3, double c3)
        {
            var geo = new StreamGeometry();
            using (var sgc = geo.Open())
            {
                sgc.BeginFigure(new Point(c1, r1), isFilled: true, isClosed: true);
                sgc.LineTo(new Point(c2, r2), isStroked: true, isSmoothJoin: false);
                sgc.LineTo(new Point(c3, r3), isStroked: true, isSmoothJoin: false);
            }
            geo.Freeze();
            DrawGeometry(geo);
        }

        public void DispRootBottomTriangle(double row1, double col1, double row2, double col2)
        {
            double rTop = Math.Min(row1, row2), rBot = Math.Max(row1, row2);
            double cLeft = Math.Min(col1, col2), cRight = Math.Max(col1, col2);
            double w = cRight - cLeft;
            double h = rBot - rTop;
            if (w <= 0.5 || h <= 0.5) return;

            double midC = (cLeft + cRight) / 2.0;
            double halfBase = Math.Min(w * 0.13, h * 0.18);
            double triH = Math.Min(halfBase * 0.85, h * 0.22);

            DispLine(rBot, midC - halfBase, rBot - triH, midC);
            DispLine(rBot - triH, midC, rBot, midC + halfBase);
        }

        private void DrawGeometry(Geometry geo)
        {
            if (_fill) _dc.DrawGeometry(GetBrush(_color), null, geo);
            else _dc.DrawGeometry(null, CreatePen(), geo);
        }

        public void DispText(double row, double col, string text)
        {
            DispText(row, col, text, null, null);
        }

        public void DispText(double row, double col, string text, string color)
        {
            DispText(row, col, text, color, null);
        }

        public void DispText(double row, double col, string text, string color, string bgColor)
        {
            if (string.IsNullOrEmpty(text)) return;

            Color c = string.IsNullOrEmpty(color) ? _color : ParseColor(color);

            var ft = CreateText(text, GetBrush(c));
            Point origin = new Point(col, row);

            if (!string.IsNullOrEmpty(bgColor))
            {

                var box = new Rect(origin, new Size(ft.Width, ft.Height));
                _dc.DrawRectangle(GetBrush(ParseColor(bgColor)), null, box);
            }

            _dc.DrawText(ft, origin);
        }

        public Size MeasureText(string text)
        {
            if (string.IsNullOrEmpty(text)) return new Size();

            FormattedText ft = CreateText(text, Brushes.Transparent);
            return new Size(ft.Width, ft.Height);
        }

        private FormattedText CreateText(string text, Brush brush)
        {
            double imageFontSize = _fontSizePt;
            double minImageFontSize = MinFontScreenPx / Scale;
            if (imageFontSize < minImageFontSize) imageFontSize = minImageFontSize;

            return new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                GetTypeface(_fontFamily),
                imageFontSize,
                brush,
                1.0);
        }

        private static readonly Dictionary<Color, SolidColorBrush> BrushCache =
            new Dictionary<Color, SolidColorBrush>();
        private static readonly object BrushCacheLock = new object();

        private static readonly Dictionary<string, Typeface> TypefaceCache =
            new Dictionary<string, Typeface>();
        private static readonly object TypefaceCacheLock = new object();

        private static SolidColorBrush GetBrush(Color c)
        {
            lock (BrushCacheLock)
            {
                SolidColorBrush b;
                if (!BrushCache.TryGetValue(c, out b))
                {
                    b = new SolidColorBrush(c);
                    b.Freeze();
                    BrushCache[c] = b;
                }
                return b;
            }
        }

        private static Typeface GetTypeface(string family)
        {
            lock (TypefaceCacheLock)
            {
                Typeface t;
                if (!TypefaceCache.TryGetValue(family, out t))
                {
                    t = new Typeface(family);
                    TypefaceCache[family] = t;
                }
                return t;
            }
        }

        private Pen CreatePen()
        {

            double thickness = _lineWidth / Scale;

            var pen = new Pen(GetBrush(_color), thickness);

            if (_lineStyle != null && _lineStyle.Length > 0)
            {

                double unit = _lineWidth <= 0 ? 1.0 : _lineWidth;
                var dashes = new double[_lineStyle.Length];
                for (int i = 0; i < _lineStyle.Length; i++)
                {
                    dashes[i] = _lineStyle[i] / unit;
                }
                pen.DashStyle = new DashStyle(dashes, 0);
            }

            pen.Freeze();
            return pen;
        }

        internal void Complete()
        {
        }

        public static Color ParseColor(string name)
        {
            if (string.IsNullOrEmpty(name)) return Colors.Red;

            switch (name.Trim().ToLowerInvariant())
            {
                case "red": return Colors.Red;
                case "green": return Colors.Lime;
                case "blue": return Colors.Blue;
                case "white": return Colors.White;
                case "black": return Colors.Black;
                case "yellow": return Colors.Yellow;
                case "cyan": return Colors.Cyan;
                case "magenta": return Colors.Magenta;
                case "orange": return Color.FromRgb(0xFF, 0xA5, 0x00);
                case "gray":
                case "grey": return Color.FromRgb(0x80, 0x80, 0x80);
                case "violet": return Color.FromRgb(0xEE, 0x82, 0xEE);
                case "spring green":
                case "springgreen": return Color.FromRgb(0x00, 0xFF, 0x7F);
                case "gold": return Color.FromRgb(0xFF, 0xD7, 0x00);
            }

            try
            {
                var obj = ColorConverter.ConvertFromString(name);
                if (obj is Color) return (Color)obj;
            }
            catch
            {

            }

            return Colors.Red;
        }

    }
}
