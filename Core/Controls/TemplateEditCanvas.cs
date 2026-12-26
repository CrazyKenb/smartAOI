using SmartAOI.Core.Mock;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SmartAOI.Core.Imaging;
using SmartAOI.Core.Utility;
using SmartAOI.Models;

namespace SmartAOI.Core.Controls
{

    public enum TemplateEditTool
    {

        Select = 0,

        Rectangle = 1,

        MaskRectangle = 2,

        Polygon = 3,

        MaskPolygon = 4,

        Circle = 5,

        MaskCircle = 6,

        Eraser = 7,
    }

    public class TemplateEditCanvas : FrameworkElement
    {

        private static readonly Color ColPass = Color.FromRgb(0x2F, 0x81, 0xF7);
        private static readonly Color ColMask = Color.FromRgb(0xFF, 0x5A, 0x52);
        private static readonly Color ColHandle = Color.FromRgb(0xFF, 0x8C, 0x1A);
        private static readonly Color ColDot = Color.FromRgb(0x3C, 0xE8, 0x7A);
        private static readonly Color ColDotHalo = Color.FromArgb(0xB0, 0x00, 0x00, 0x00);

        private BitmapSource _image;
        private IList<TemplateRegion> _regions;

        public BitmapSource Image
        {
            get { return _image; }
            set
            {
                if (!ReferenceEquals(_image, value)) SetMaskStrokes(null);
                _image = value;
                FitToWindow();
                InvalidateVisual();
            }
        }

        public IList<TemplateRegion> Regions
        {
            get { return _regions; }
            set { _regions = value; InvalidateVisual(); }
        }

        private TemplateRegion _selected;

        public event Action SelectionChanged;

        public TemplateRegion Selected
        {
            get { return _selected; }
            set
            {
                if (ReferenceEquals(_selected, value)) return;
                _selected = value;
                InvalidateVisual();
                var h = SelectionChanged;
                if (h != null) h();
            }
        }

        public List<float[]> Outlines { get; set; }

        private TemplateEditTool _tool = TemplateEditTool.Select;

        public TemplateEditTool Tool
        {
            get { return _tool; }
            set
            {
                bool changed = _tool != value;
                _tool = value;
                if (_polyPts.Count > 0) _polyPts.Clear();
                ApplyToolCursor();
                InvalidateVisual();

                if (changed)
                {
                    var h = ToolChanged;
                    if (h != null) h();
                }
            }
        }

        public event Action ToolChanged;

        private void ApplyToolCursor()
        {
            switch (_tool)
            {
                case TemplateEditTool.Select:
                    Cursor = Cursors.Arrow;
                    break;
                case TemplateEditTool.Eraser:
                    Cursor = Cursors.Cross;
                    break;
                default:
                    Cursor = Cursors.Cross;
                    break;
            }
        }

        public event Action<Point?> CursorMoved;

        public event Action RegionsChanged;

        public event Action<string> Hint;

        private double _zoom = 1.0;
        private double _offX;
        private double _offY;

        private bool _panning;
        private Point _panStartScreen;
        private Point _rightDownScreen;
        private bool _rightDragged;
        private double _panStartOffX, _panStartOffY;

        public event Action<Point, TemplateRegion> ContextMenuRequested;

        public bool RegionsLocked
        {
            get { return _regionsLocked; }
            set { _regionsLocked = value; InvalidateVisual(); }
        }
        private bool _regionsLocked;

        private bool _dragging;
        private Point _dragStartImg;
        private Point _dragCurImg;

        private readonly List<Point> _polyPts = new List<Point>();
        private Point _polyCursorImg;

        private static readonly BitmapPalette MaskPalette = new BitmapPalette(new[]
        {
            Colors.Transparent,
            Color.FromArgb(0x70, ColMask.R, ColMask.G, ColMask.B)
        });
        private TemplatePixelMask _pixelMask;
        private WriteableBitmap _maskOverlay;
        private double _brushRadius = 2.0;
        private double _strokeRadius;
        private bool _brushing;
        private Point _lastBrushImg;
        private readonly List<double> _strokePts = new List<double>();

        public event Action<double, List<double>> MaskStrokeCompleted;

        public void SetMaskStrokes(IList<MaskStroke> strokes)
        {
            _pixelMask = null;
            _maskOverlay = null;
            if (_image != null && strokes != null && strokes.Count > 0)
                InitializeMask(strokes);
            InvalidateVisual();
        }

        public double BrushRadius
        {
            get { return _brushRadius; }
            set { if (!double.IsNaN(value)) _brushRadius = Math.Max(1, Math.Min(200, value)); }
        }

        private enum EditMode { None = 0, MoveRegion, ResizeRect, ResizeCircle, DragVertex }

        private EditMode _editMode = EditMode.None;
        private int _handleIndex = -1;
        private Point _editStartImg;
        private TemplateRegion _editRegion;
        private double _origCx, _origCy, _origW, _origH, _origR;
        private List<double> _origPoints;

        public TemplateEditCanvas()
        {
            ClipToBounds = true;
            Focusable = true;
            SnapsToDevicePixels = true;

            ApplyToolCursor();

        }

        public void FitToWindow()
        {
            if (_image == null || ActualWidth <= 1 || ActualHeight <= 1) return;

            double sx = (ActualWidth - 8) / _image.PixelWidth;
            double sy = (ActualHeight - 8) / _image.PixelHeight;
            _zoom = Math.Min(sx, sy);
            if (_zoom <= 0 || double.IsNaN(_zoom)) _zoom = 1.0;

            _offX = (ActualWidth - _image.PixelWidth * _zoom) / 2.0;
            _offY = (ActualHeight - _image.PixelHeight * _zoom) / 2.0;
            InvalidateVisual();
        }

        public void ZoomBy(double factor)
        {
            ZoomAt(factor, new Point(ActualWidth / 2.0, ActualHeight / 2.0));
        }

        public void ZoomOneToOne()
        {
            if (_image == null) return;
            _zoom = 1.0;
            _offX = (ActualWidth - _image.PixelWidth) / 2.0;
            _offY = (ActualHeight - _image.PixelHeight) / 2.0;
            InvalidateVisual();
        }

        public int ZoomPercent { get { return (int)Math.Round(_zoom * 100.0); } }

        private void ZoomAt(double factor, Point screenAnchor)
        {
            if (_image == null) return;

            double old = _zoom;
            double z = _zoom * factor;
            if (z < 0.02) z = 0.02;
            if (z > 40.0) z = 40.0;
            if (Math.Abs(z - old) < 1e-9) return;

            double ix = (screenAnchor.X - _offX) / old;
            double iy = (screenAnchor.Y - _offY) / old;
            _zoom = z;
            _offX = screenAnchor.X - ix * z;
            _offY = screenAnchor.Y - iy * z;
            InvalidateVisual();
        }

        private Point ToScreen(Point img)
        {
            return new Point(img.X * _zoom + _offX, img.Y * _zoom + _offY);
        }

        private Point ToImage(Point screen)
        {
            return new Point((screen.X - _offX) / _zoom, (screen.Y - _offY) / _zoom);
        }

        private bool InsideImage(Point ip)
        {
            return _image != null
                && ip.X >= 0 && ip.Y >= 0
                && ip.X <= _image.PixelWidth && ip.Y <= _image.PixelHeight;
        }

        private Point ClampToImage(Point ip)
        {
            if (_image == null) return ip;
            double maxX = _image.PixelWidth - 1;
            double maxY = _image.PixelHeight - 1;
            if (ip.X < 0) ip.X = 0; else if (ip.X > maxX) ip.X = maxX;
            if (ip.Y < 0) ip.Y = 0; else if (ip.Y > maxY) ip.Y = maxY;
            return ip;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            if (_image == null) return;

            if (_needFitOnFirstLayout)
            {
                _needFitOnFirstLayout = false;
                FitToWindow();
            }
        }

        private bool _needFitOnFirstLayout = true;

        protected override void OnRender(DrawingContext dc)
        {

            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x2B, 0x2B, 0x2B)), null,
                             new Rect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight)));

            if (_image == null)
            {
                DrawText(dc, "无图像", new Point(ActualWidth / 2 - 20, ActualHeight / 2 - 8), Brushes.Gray);
                return;
            }

            var dest = new Rect(_offX, _offY, _image.PixelWidth * _zoom, _image.PixelHeight * _zoom);

            RenderOptions.SetBitmapScalingMode(this,
                _zoom >= 1.0 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            dc.DrawImage(_image, dest);

            if (_maskOverlay != null) dc.DrawImage(_maskOverlay, dest);

            if (_regions != null)
            {
                for (int i = 0; i < _regions.Count; i++)
                {
                    TemplateRegion r = _regions[i];
                    if (r == null || !r.Visible || ReferenceEquals(r, Selected)) continue;
                    DrawRegion(dc, r, false);
                }
                if (Selected?.Visible == true) DrawRegion(dc, Selected, true);
            }

            if (Outlines != null && Outlines.Count > 0)
            {
                int total = 0;
                for (int k = 0; k < Outlines.Count; k++)
                    total += Outlines[k] == null ? 0 : Outlines[k].Length / 2;

                if (total > 0 && total <= 20000)
                {
                    var haloGeo = new StreamGeometry();
                    var dotGeo = new StreamGeometry();
                    using (StreamGeometryContext hc = haloGeo.Open())
                    using (StreamGeometryContext ctx = dotGeo.Open())
                    {
                        const double rDot = 1.15;
                        const double rHalo = 2.1;
                        for (int k = 0; k < Outlines.Count; k++)
                        {
                            float[] pts = Outlines[k];
                            if (pts == null) continue;

                            for (int i = 0; i + 1 < pts.Length; i += 2)
                            {
                                Point sp2 = ToScreen(new Point(pts[i], pts[i + 1]));
                                AppendSquare(hc, sp2, rHalo);
                                AppendSquare(ctx, sp2, rDot);
                            }
                        }
                    }
                    haloGeo.Freeze();
                    dotGeo.Freeze();
                    dc.DrawGeometry(new SolidColorBrush(ColDotHalo), null, haloGeo);
                    dc.DrawGeometry(new SolidColorBrush(ColDot), null, dotGeo);
                }
                else if (total > 20000)
                {
                    DrawText(dc, "轮廓点 " + total + " 个（过多，暂不绘制）", new Point(12, 12),
                        new SolidColorBrush(Color.FromRgb(0xFF, 0xA5, 0x3D)));
                }
            }

            if (_dragging)
            {
                bool mask = Tool == TemplateEditTool.MaskRectangle || Tool == TemplateEditTool.MaskCircle;
                var pen = new Pen(new SolidColorBrush(mask ? ColMask : ColPass), 1.5);
                pen.DashStyle = DashStyles.Dash;

                if (Tool == TemplateEditTool.Circle || Tool == TemplateEditTool.MaskCircle)
                {

                    double r = RadiusOf(_dragStartImg, _dragCurImg) * _zoom;
                    if (r >= 1)
                        dc.DrawEllipse(null, pen, ToScreen(_dragStartImg), r, r);
                }
                else
                {
                    Point a = ToScreen(_dragStartImg);
                    Point b = ToScreen(_dragCurImg);
                    dc.DrawRectangle(null, pen, new Rect(a, b));
                }
            }

            if (_polyPts.Count > 0)
            {
                bool mask = Tool == TemplateEditTool.MaskPolygon;
                var color = mask ? ColMask : ColPass;
                var brush = new SolidColorBrush(color);

                var geo = new StreamGeometry();
                using (StreamGeometryContext ctx = geo.Open())
                {
                    ctx.BeginFigure(ToScreen(_polyPts[0]), false, false);
                    for (int i = 1; i < _polyPts.Count; i++) ctx.LineTo(ToScreen(_polyPts[i]), true, false);
                    ctx.LineTo(ToScreen(_polyCursorImg), true, false);
                }
                geo.Freeze();
                dc.DrawGeometry(null, new Pen(brush, 1.5), geo);

                foreach (Point p in _polyPts)
                {
                    Point sp = ToScreen(p);
                    dc.DrawEllipse(brush, null, sp, 3, 3);
                }
            }
        }

        private void InitializeMask(IList<MaskStroke> strokes)
        {
            int width = _image.PixelWidth, height = _image.PixelHeight;
            _pixelMask = new TemplatePixelMask(width, height, strokes);
            _maskOverlay = new WriteableBitmap(width, height, 96, 96, PixelFormats.Indexed8, MaskPalette);
            if (_pixelMask.MaskedPixelCount > 0)
                UpdateMaskOverlay(new Int32Rect(0, 0, width, height));
        }

        private void UpdateMaskOverlay(Int32Rect rect)
        {
            int stride = _maskOverlay.PixelWidth;
            _maskOverlay.WritePixels(rect, _pixelMask.Pixels, stride, rect.X, rect.Y);
        }

        private static void AppendSquare(StreamGeometryContext ctx, Point c, double r)        {
            ctx.BeginFigure(new Point(c.X - r, c.Y - r), true, true);
            ctx.LineTo(new Point(c.X + r, c.Y - r), false, false);
            ctx.LineTo(new Point(c.X + r, c.Y + r), false, false);
            ctx.LineTo(new Point(c.X - r, c.Y + r), false, false);
        }

        private void DrawRegion(DrawingContext dc, TemplateRegion r, bool selected)
        {

            Color c = r.IsMask ? ColMask : ColPass;
            Color drawColor = c;

            var brush = new SolidColorBrush(Color.FromArgb((byte)(selected ? 0x30 : 0x1C), c.R, c.G, c.B));
            var pen = new Pen(new SolidColorBrush(drawColor), selected ? 2.4 : 1.3);

            Geometry geo = null;
            if (r.Shape == TemplateRegionShape.Polygon && r.Points != null && r.Points.Count >= 6)
            {
                var sg = new StreamGeometry();
                using (StreamGeometryContext ctx = sg.Open())
                {
                    ctx.BeginFigure(ToScreen(new Point(r.Points[0], r.Points[1])), true, true);
                    for (int i = 2; i + 1 < r.Points.Count; i += 2)
                        ctx.LineTo(ToScreen(new Point(r.Points[i], r.Points[i + 1])), true, false);
                }
                sg.Freeze();
                geo = sg;
            }
            else if (r.Shape == TemplateRegionShape.Circle)
            {
                Point cc = ToScreen(new Point(r.Cx, r.Cy));
                double rr = Math.Abs(r.Radius) * _zoom;
                geo = new EllipseGeometry(cc, rr, rr);
                geo.Freeze();
            }
            else
            {
                Point a = ToScreen(new Point(r.Cx - r.W / 2.0, r.Cy - r.H / 2.0));
                Point b = ToScreen(new Point(r.Cx + r.W / 2.0, r.Cy + r.H / 2.0));
                geo = new RectangleGeometry(new Rect(a, b));
                geo.Freeze();
            }

            dc.DrawGeometry(brush, pen, geo);

            if (r.IsMask && r.Shape != TemplateRegionShape.Circle)
            {
                double cx, cy;
                r.GetCenter(out cx, out cy);
                Point p = ToScreen(new Point(cx, cy));
                var xp = new Pen(new SolidColorBrush(c), 1.2);
                dc.DrawLine(xp, new Point(p.X - 4, p.Y - 4), new Point(p.X + 4, p.Y + 4));
                dc.DrawLine(xp, new Point(p.X - 4, p.Y + 4), new Point(p.X + 4, p.Y - 4));
            }

            if (selected && !_regionsLocked)
            {
                Point[] hs = GetHandlePoints(r);
                var hb = new SolidColorBrush(ColHandle);
                var hp = new Pen(new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x18)), 1.0);
                for (int i = 0; i < hs.Length; i++)
                {
                    Point sp2 = ToScreen(hs[i]);
                    dc.DrawRectangle(hb, hp, new Rect(sp2.X - 3.5, sp2.Y - 3.5, 7, 7));
                }
            }
        }

        private void DrawText(DrawingContext dc, string text, Point at, Brush brush)
        {

            var ft = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, new Typeface("Microsoft YaHei"), 12, brush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(ft, at);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_image == null) return;
            ZoomAt(e.Delta > 0 ? 1.2 : 1 / 1.2, e.GetPosition(this));
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            Point sp = e.GetPosition(this);
            Point ip = ToImage(sp);

            var h = CursorMoved;
            if (h != null)
            {
                bool inside = _image != null && ip.X >= 0 && ip.Y >= 0 &&
                              ip.X <= _image.PixelWidth && ip.Y <= _image.PixelHeight;
                h(inside ? (Point?)ip : null);
            }

            if (_panning)
            {
                _offX = _panStartOffX + (sp.X - _panStartScreen.X);
                _offY = _panStartOffY + (sp.Y - _panStartScreen.Y);
                InvalidateVisual();
                return;
            }

            if (_brushing)
            {
                PaintBrushTo(ip);
                return;
            }

            if (_editMode != EditMode.None)
            {
                ApplyEdit(ClampToImage(ip));
                InvalidateVisual();
                return;
            }

            if (_dragging)
            {
                _dragCurImg = ClampToImage(ip);
                InvalidateVisual();
                return;
            }

            if (_polyPts.Count > 0)
            {
                _polyCursorImg = ClampToImage(ip);
                InvalidateVisual();
            }

            UpdateCursorFor(sp);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_image == null) return;

            Focus();
            Point ip = ToImage(e.GetPosition(this));

            if (_regionsLocked)
            {
                if (Tool == TemplateEditTool.Select)
                {
                    TemplateRegion hit0 = HitTest(ip);
                    Selected = hit0;
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }
                NotifyHint("区域已锁定，右键 → ROI解锁 后才能编辑");
                e.Handled = true;
                return;
            }

            if (Tool == TemplateEditTool.Select)
            {
                Point sp = e.GetPosition(this);

                int hd = HitHandle(Selected, sp);
                if (hd >= 0 && Selected != null)
                {
                    EditMode m = Selected.Shape == TemplateRegionShape.Circle ? EditMode.ResizeCircle
                               : Selected.Shape == TemplateRegionShape.Polygon ? EditMode.DragVertex
                               : EditMode.ResizeRect;
                    BeginEdit(Selected, m, hd, ip);
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                TemplateRegion hitRegion = HitTest(ip);
                if (hitRegion != null)
                {
                    Selected = hitRegion;
                    BeginEdit(hitRegion, EditMode.MoveRegion, -1, ip);
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                Selected = null;
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (!InsideImage(ip))
            {
                NotifyHint("请在图像范围内绘制");
                e.Handled = true;
                return;
            }

            if (Tool == TemplateEditTool.Eraser)
            {
                if (_pixelMask == null) InitializeMask(null);
                _brushing = true;
                _strokeRadius = Math.Round(_brushRadius, 1);
                PaintBrushTo(ip);
                if (!CaptureMouse()) FinishBrushStroke();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (Tool == TemplateEditTool.Rectangle || Tool == TemplateEditTool.MaskRectangle ||
                Tool == TemplateEditTool.Circle || Tool == TemplateEditTool.MaskCircle)
            {
                if (e.ClickCount >= 2) return;
                _dragging = true;
                _dragStartImg = ip;
                _dragCurImg = ip;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (e.ClickCount >= 2)
            {

                FinishPolygon();
                e.Handled = true;
                return;
            }

            _polyPts.Add(ip);
            _polyCursorImg = ip;
            var hint = Hint;
            if (hint != null) hint(string.Format("已加 {0} 个顶点（双击闭合，Esc 取消）", _polyPts.Count));
            InvalidateVisual();
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);

            if (_brushing)
            {
                PaintBrushTo(ToImage(e.GetPosition(this)));
                FinishBrushStroke();
                ReleaseMouseCapture();
                e.Handled = true;
                return;
            }

            if (_editMode != EditMode.None)
            {
                _editMode = EditMode.None;
                _handleIndex = -1;
                _editRegion = null;
                _origPoints = null;
                ReleaseMouseCapture();
                NotifyRegionsChanged();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (!_dragging) return;

            _dragging = false;
            ReleaseMouseCapture();

            Point ip = ToImage(e.GetPosition(this));
            _dragCurImg = ClampToImage(ip);

            if (Tool == TemplateEditTool.Circle || Tool == TemplateEditTool.MaskCircle)
            {
                double r = RadiusOf(_dragStartImg, _dragCurImg);
                if (r >= 2)
                {
                    AddRegion(new TemplateRegion
                    {
                        Shape = TemplateRegionShape.Circle,
                        IsMask = Tool == TemplateEditTool.MaskCircle,
                        Cx = _dragStartImg.X,
                        Cy = _dragStartImg.Y,
                        Radius = r,
                        W = r * 2,
                        H = r * 2,
                    });
                }
                InvalidateVisual();
                return;
            }

            double x0 = Math.Min(_dragStartImg.X, _dragCurImg.X);
            double x1 = Math.Max(_dragStartImg.X, _dragCurImg.X);
            double y0 = Math.Min(_dragStartImg.Y, _dragCurImg.Y);
            double y1 = Math.Max(_dragStartImg.Y, _dragCurImg.Y);

            if (x1 - x0 >= 4 && y1 - y0 >= 4)
            {
                bool mask = Tool == TemplateEditTool.MaskRectangle;
                var r = new TemplateRegion
                {
                    Shape = TemplateRegionShape.Rectangle,
                    IsMask = mask,
                    Cx = (x0 + x1) / 2.0,
                    Cy = (y0 + y1) / 2.0,
                    W = x1 - x0,
                    H = y1 - y0,
                };
                AddRegion(r);
            }

            InvalidateVisual();
        }

        private static double RadiusOf(Point a, Point b)
        {
            double dx = a.X - b.X, dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Right)
            {
                if (_brushing) return;
                _panning = true;
                _panStartScreen = e.GetPosition(this);
                _panStartOffX = _offX;
                _panStartOffY = _offY;
                _rightDownScreen = _panStartScreen;
                _rightDragged = false;
                Cursor = Cursors.SizeAll;
                CaptureMouse();
                e.Handled = true;
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (_panning && (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Right))
            {
                Point up = e.GetPosition(this);
                bool dragged = _rightDragged
                    || Math.Abs(up.X - _rightDownScreen.X) > 4
                    || Math.Abs(up.Y - _rightDownScreen.Y) > 4;

                _panning = false;

                ApplyToolCursor();
                ReleaseMouseCapture();
                e.Handled = true;

                if (e.ChangedButton == MouseButton.Right && !dragged && _image != null)
                {
                    Point ip = ToImage(up);
                    TemplateRegion hitRegion = HitTest(ip);
                    if (hitRegion != null) Selected = hitRegion;
                    var h = ContextMenuRequested;
                    if (h != null) h(ip, hitRegion);
                    InvalidateVisual();
                }
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            var h = CursorMoved;
            if (h != null) h(null);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Escape)
            {
                if (_polyPts.Count > 0)
                {
                    _polyPts.Clear();
                    InvalidateVisual();
                    NotifyHint("");
                    e.Handled = true;
                }
                else if (Selected != null)
                {
                    Selected = null;
                    InvalidateVisual();
                    e.Handled = true;
                }
                return;
            }

            if (e.Key == Key.Delete && Selected != null && _regions != null && !_regionsLocked)
            {
                _regions.Remove(Selected);
                Selected = null;
                NotifyRegionsChanged();
                InvalidateVisual();
                e.Handled = true;
            }
        }

        private void AddRegion(TemplateRegion r)
        {
            if (_regions == null) return;
            if (!r.IsUsable())
            {
                NotifyHint("区域太小（<4px），已忽略");
                return;
            }
            _regions.Add(r);
            Selected = r;
            NotifyRegionsChanged();

            if (Tool != TemplateEditTool.Select) Tool = TemplateEditTool.Select;
        }

        private void FinishPolygon()
        {
            if (_polyPts.Count < 3)
            {
                _polyPts.Clear();
                NotifyHint("多边形至少 3 个顶点，已取消");
                InvalidateVisual();
                return;
            }

            var pts = new List<double>(_polyPts.Count * 2);
            foreach (Point p in _polyPts)
            {
                pts.Add(p.X);
                pts.Add(p.Y);
            }

            bool mask = Tool == TemplateEditTool.MaskPolygon;
            var r = new TemplateRegion
            {
                Shape = TemplateRegionShape.Polygon,
                IsMask = mask,
                Points = pts,
            };
            _polyPts.Clear();
            AddRegion(r);
            NotifyHint("");
            InvalidateVisual();
        }

        private void PaintBrushTo(Point point)
        {

            var current = new Point(Math.Round(point.X, 1), Math.Round(point.Y, 1));
            bool first = _strokePts.Count == 0;
            if (!first && _lastBrushImg == current) return;

            Int32Rect dirty = _pixelMask.PaintSegment(first ? current : _lastBrushImg, current, _strokeRadius);
            if (dirty.HasArea) UpdateMaskOverlay(dirty);
            _strokePts.Add(current.X);
            _strokePts.Add(current.Y);
            _lastBrushImg = current;
        }

        private void FinishBrushStroke()
        {
            _brushing = false;
            var points = new List<double>(_strokePts);
            _strokePts.Clear();
            MaskStrokeCompleted?.Invoke(_strokeRadius, points);
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_brushing) FinishBrushStroke();
        }

        private static Point[] GetHandlePoints(TemplateRegion r)
        {
            if (r == null) return new Point[0];

            if (r.Shape == TemplateRegionShape.Circle)
            {
                double rad = Math.Abs(r.Radius);
                return new[]
                {
                    new Point(r.Cx + rad, r.Cy),
                    new Point(r.Cx, r.Cy - rad),
                    new Point(r.Cx - rad, r.Cy),
                    new Point(r.Cx, r.Cy + rad),
                };
            }

            if (r.Shape == TemplateRegionShape.Polygon && r.Points != null && r.Points.Count >= 6)
            {
                int n = r.Points.Count / 2;
                var ps = new Point[n];
                for (int i = 0; i < n; i++) ps[i] = new Point(r.Points[i * 2], r.Points[i * 2 + 1]);
                return ps;
            }

            double x0 = r.Cx - r.W / 2.0, x1 = r.Cx + r.W / 2.0;
            double y0 = r.Cy - r.H / 2.0, y1 = r.Cy + r.H / 2.0;
            double mx = r.Cx, my = r.Cy;

            return new[]
            {
                new Point(x0, y0), new Point(mx, y0), new Point(x1, y0), new Point(x1, my),
                new Point(x1, y1), new Point(mx, y1), new Point(x0, y1), new Point(x0, my),
            };
        }

        private int HitHandle(TemplateRegion r, Point screenPt)
        {
            if (r == null || !r.Visible) return -1;

            if (r.Shape == TemplateRegionShape.Circle)
            {
                Point c = ToScreen(new Point(r.Cx, r.Cy));
                double rr = Math.Abs(r.Radius) * _zoom;
                double dx = screenPt.X - c.X, dy = screenPt.Y - c.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                return Math.Abs(d - rr) <= 7.0 ? 0 : -1;
            }

            Point[] hs = GetHandlePoints(r);
            const double tol = 7.0;
            for (int i = 0; i < hs.Length; i++)
            {
                Point sPt = ToScreen(hs[i]);
                if (Math.Abs(sPt.X - screenPt.X) <= tol && Math.Abs(sPt.Y - screenPt.Y) <= tol) return i;
            }
            return -1;
        }

        private static bool ContainsRegion(TemplateRegion r, Point ip)
        {
            if (r == null) return false;

            if (r.Shape == TemplateRegionShape.Circle)
                return RadiusOf(ip, new Point(r.Cx, r.Cy)) <= Math.Abs(r.Radius);

            if (r.Shape == TemplateRegionShape.Polygon && r.Points != null && r.Points.Count >= 6)
                return PointInPolygon(ip, r.Points);

            double x0 = r.Cx - r.W / 2.0, x1 = r.Cx + r.W / 2.0;
            double y0 = r.Cy - r.H / 2.0, y1 = r.Cy + r.H / 2.0;
            return ip.X >= x0 && ip.X <= x1 && ip.Y >= y0 && ip.Y <= y1;
        }

        private void BeginEdit(TemplateRegion r, EditMode mode, int handle, Point imgPt)
        {
            _editRegion = r;
            _editMode = mode;
            _handleIndex = handle;
            _editStartImg = imgPt;
            _origCx = r.Cx;
            _origCy = r.Cy;
            _origW = r.W;
            _origH = r.H;
            _origR = Math.Abs(r.Radius);
            _origPoints = r.Points == null ? null : new List<double>(r.Points);
            CaptureMouse();
        }

        private void ApplyEdit(Point ip)
        {
            TemplateRegion r = _editRegion;
            if (r == null) return;

            double dx = ip.X - _editStartImg.X;
            double dy = ip.Y - _editStartImg.Y;

            if (_editMode == EditMode.MoveRegion)
            {
                r.Cx = _origCx + dx;
                r.Cy = _origCy + dy;
                if (r.Points != null && _origPoints != null)
                {
                    for (int i = 0; i + 1 < r.Points.Count && i + 1 < _origPoints.Count; i += 2)
                    {
                        r.Points[i] = _origPoints[i] + dx;
                        r.Points[i + 1] = _origPoints[i + 1] + dy;
                    }
                }
                return;
            }

            if (_editMode == EditMode.ResizeCircle)
            {
                double rad = RadiusOf(ip, new Point(r.Cx, r.Cy));
                if (rad < 2) rad = 2;
                r.Radius = rad;
                r.W = rad * 2;
                r.H = rad * 2;
                return;
            }

            if (_editMode == EditMode.DragVertex)
            {
                int k = _handleIndex * 2;
                if (r.Points != null && k >= 0 && k + 1 < r.Points.Count)
                {
                    r.Points[k] = ip.X;
                    r.Points[k + 1] = ip.Y;
                }
                return;
            }

            if (_editMode == EditMode.ResizeRect)
            {
                double x0 = _origCx - _origW / 2.0, x1 = _origCx + _origW / 2.0;
                double y0 = _origCy - _origH / 2.0, y1 = _origCy + _origH / 2.0;

                switch (_handleIndex)
                {
                    case 0: x0 += dx; y0 += dy; break;
                    case 1: y0 += dy; break;
                    case 2: x1 += dx; y0 += dy; break;
                    case 3: x1 += dx; break;
                    case 4: x1 += dx; y1 += dy; break;
                    case 5: y1 += dy; break;
                    case 6: x0 += dx; y1 += dy; break;
                    case 7: x0 += dx; break;
                }

                if (x1 - x0 < 4)
                {
                    if (_handleIndex == 0 || _handleIndex == 6 || _handleIndex == 7) x0 = x1 - 4;
                    else x1 = x0 + 4;
                }
                if (y1 - y0 < 4)
                {
                    if (_handleIndex == 0 || _handleIndex == 1 || _handleIndex == 2) y0 = y1 - 4;
                    else y1 = y0 + 4;
                }

                r.Cx = (x0 + x1) / 2.0;
                r.Cy = (y0 + y1) / 2.0;
                r.W = x1 - x0;
                r.H = y1 - y0;
            }
        }

        private void UpdateCursorFor(Point screenPt)
        {
            if (Tool != TemplateEditTool.Select) return;

            int h = HitHandle(Selected, screenPt);
            if (h >= 0 && Selected != null)
            {

                if (Selected.Shape == TemplateRegionShape.Circle) { Cursor = Cursors.SizeNWSE; return; }
                if (Selected.Shape == TemplateRegionShape.Polygon) { Cursor = Cursors.Cross; return; }

                Cursor = (h == 0 || h == 4) ? Cursors.SizeNWSE
                       : (h == 2 || h == 6) ? Cursors.SizeNESW
                       : (h == 1 || h == 5) ? Cursors.SizeNS
                       : Cursors.SizeWE;
                return;
            }

            Point ip = ToImage(screenPt);
            TemplateRegion hit = HitTest(ip);
            Cursor = hit != null ? Cursors.SizeAll : Cursors.Arrow;
        }

        private TemplateRegion HitTest(Point imgPt)
        {
            if (_regions == null) return null;
            if (Selected?.Visible == true && ContainsRegion(Selected, imgPt)) return Selected;

            for (int i = _regions.Count - 1; i >= 0; i--)
            {
                TemplateRegion r = _regions[i];
                if (r?.Visible == true && ContainsRegion(r, imgPt)) return r;
            }
            return null;
        }

        private static bool PointInPolygon(Point p, List<double> pts)
        {
            bool inside = false;
            int n = pts.Count / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = pts[i * 2], yi = pts[i * 2 + 1];
                double xj = pts[j * 2], yj = pts[j * 2 + 1];
                if (((yi > p.Y) != (yj > p.Y)) &&
                    (p.X < (xj - xi) * (p.Y - yi) / (yj - yi + 1e-12) + xi))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private void NotifyRegionsChanged()
        {
            var h = RegionsChanged;
            if (h != null) h();
        }

        private void NotifyHint(string text)
        {
            var h = Hint;
            if (h != null) h(text ?? "");
        }
    }
}
