

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartAOI.Core.Controls
{

    public enum AuxRoiEditKind
    {
        None = 0,
        PlaneRect = 1,
        CircleFind = 2,
        AtomicWindow = 3
    }

    public partial class TileImageViewer : FrameworkElement
    {

        private int _rows;
        private int _cols;
        private double _tileW = 100;
        private double _tileH = 100;
        private double _stepX = 100;
        private double _stepY = 100;
        private readonly Dictionary<int, BitmapSource> _tiles = new Dictionary<int, BitmapSource>();

        private readonly Dictionary<int, BitmapSource> _pinTiles = new Dictionary<int, BitmapSource>();

        private bool _showPinChannel;

        public bool ShowPinChannel
        {
            get { return _showPinChannel; }
            set
            {
                if (_showPinChannel == value) return;
                _showPinChannel = value;
                InvalidateVisual();
            }
        }

        public int GridRows
        {
            get { return _rows; }
            set { _rows = value < 0 ? 0 : value; OnGridChanged(); }
        }

        public int GridCols
        {
            get { return _cols; }
            set { _cols = value < 0 ? 0 : value; OnGridChanged(); }
        }

        public double TileWidth
        {
            get { return _tileW; }
            set { _tileW = value <= 0 ? 1 : value; _stepX = _tileW; OnGridChanged(); }
        }

        public double TileHeight
        {
            get { return _tileH; }
            set { _tileH = value <= 0 ? 1 : value; _stepY = _tileH; OnGridChanged(); }
        }

        public double TileStepX { get { return _stepX; } }

        public double TileStepY { get { return _stepY; } }

        public bool ShowTileBorder { get; set; }

        public Brush TileBorderBrush { get; set; }

        public bool ShowEmptyPlaceholder { get; set; }

        public double TileBleedPixels { get; set; }

        private Brush _background = new SolidColorBrush(TileViewerOptions.BackgroundColor);
        private Brush _placeholderBrush = new SolidColorBrush(TileViewerOptions.PlaceholderColor);

        public Brush Background
        {
            get { return _background; }
            set { _background = value; InvalidateVisual(); }
        }

        public Brush PlaceholderBrush
        {
            get { return _placeholderBrush; }
            set { _placeholderBrush = value; InvalidateVisual(); }
        }

        public BitmapScalingMode ScalingMode
        {
            get { return RenderOptions.GetBitmapScalingMode(this); }
            set { RenderOptions.SetBitmapScalingMode(this, value); }
        }

        private Matrix _matrix = Matrix.Identity;
        private bool _needFit = true;
        private bool _autoFit = true;

        public double MaxScale { get; set; }

        public double MinScale { get; set; }

        public bool ZoomOutBeyondFit { get; set; }

        public double Scale
        {
            get { return _matrix.M11 <= 1e-9 ? 1.0 : _matrix.M11; }
        }

        public bool IsAtMaxScale
        {
            get { return EffectiveMaxScale() - Scale < 1e-6; }
        }

        public bool IsAtMinScale
        {
            get { return Scale - EffectiveMinScale() < 1e-6; }
        }

        private double CalcFitScale()
        {
            double cw, ch;
            GetAvailableViewport(out cw, out ch);
            if (cw <= 0 || ch <= 0) return 0;

            double totalW, totalH;
            GetContentSize(out totalW, out totalH);
            if (totalW <= 0 || totalH <= 0) return 0;

            return Math.Min(cw / totalW, ch / totalH);
        }

        private double EffectiveMinScale()
        {
            double lo = MinScale;
            double fit = CalcFitScale();

            if (fit > 0 && fit < lo) lo = fit;

            if (ZoomOutBeyondFit) return lo;
            if (fit > lo) lo = fit;
            return lo;
        }

        private double EffectiveMaxScale()
        {
            double cur = Scale;
            return MaxScale > cur ? MaxScale : cur;
        }

        private bool ClampScale(ref double target)
        {
            double cur = Scale;
            double lo = EffectiveMinScale();
            double hi = EffectiveMaxScale();
            if (lo > cur) lo = cur;
            if (hi < cur) hi = cur;

            double clamped = target;
            if (clamped > hi) clamped = hi;
            if (clamped < lo) clamped = lo;

            if (Math.Abs(clamped - cur) < 1e-9) return false;

            target = clamped;
            return true;
        }

        public bool HasImages { get { return _tiles.Count > 0; } }

        public event EventHandler ViewChanged;

        public event Action<double, double> TileClicked;

        public event Action<double, double> ContextMenuRequested;

        public event Action<double, double> MousePositionChanged;

        public bool IsRoiPickMode
        {
            get { return _roiPickMode; }
            set
            {
                if (_roiPickMode == value) return;
                _roiPickMode = value;

                if (value)
                {
                    if (IsAuxRoiEditMode) EndAuxRoiEdit();
                    if (IsWindowRoiEditMode) EndWindowRoiEdit();
                    IsRoiAdjustable = false;
                    _roiDragKind = RoiDragKind.None;
                    _roiHandle = -1;
                }

                if (!value)
                {

                    _roiDragging = false;
                    if (IsMouseCaptured) ReleaseMouseCapture();
                    if (IsMouseCaptured) ReleaseMouseCapture();
                    _selectionLayer.Invalidate();
                    InvalidateVisual();
                }
                Cursor = value ? Cursors.Cross : null;
            }
        }
        private bool _roiPickMode;
        private bool _roiDragging;
        private bool _roiHasRect;
        private double _roiDownRow, _roiDownCol;
        private double _roiRow1, _roiCol1, _roiRow2, _roiCol2;

        public event Action<double, double, double, double> RoiCompleted;

        public event Action RoiCancelled;

        public bool IsRoiAdjustable { get; set; }

        public void SetRoiEditRect(double row1, double col1, double row2, double col2)
        {
            _roiRow1 = Math.Min(row1, row2);
            _roiRow2 = Math.Max(row1, row2);
            _roiCol1 = Math.Min(col1, col2);
            _roiCol2 = Math.Max(col1, col2);

            _roiHasRect = true;
            _roiDragging = false;
            _roiDragKind = RoiDragKind.None;
            _roiHandle = -1;
            IsRoiAdjustable = true;

            Cursor = Cursors.SizeAll;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void EndRoiEdit()
        {
            IsRoiAdjustable = false;
            _roiDragKind = RoiDragKind.None;
            _roiHandle = -1;
            Cursor = null;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public event Action<double, double, double, double> RoiAdjusted;

        public bool IsRoiDragging { get { return _roiDragKind != RoiDragKind.None; } }

        public event Action RoiDragStateChanged;

        public event Action<double, double> RoiClickedOutsideAt;

        public event Action RoiClickedOutside;

        public bool IsBoxSelectEnabled { get; set; } = true;

        public event Action RoiFinishRequested;

        private enum RoiDragKind { None, Move, Resize }
        private RoiDragKind _roiDragKind = RoiDragKind.None;
        private int _roiHandle = -1;
        private Point _roiDragDownImg;
        private double _roiOrigR1, _roiOrigC1, _roiOrigR2, _roiOrigC2;

        private void GetRoiHandles(double[] rs, double[] cs)
        {
            double midR = (_roiRow1 + _roiRow2) / 2.0, midC = (_roiCol1 + _roiCol2) / 2.0;
            rs[0] = _roiRow1; cs[0] = _roiCol1;
            rs[1] = _roiRow1; cs[1] = midC;
            rs[2] = _roiRow1; cs[2] = _roiCol2;
            rs[3] = midR;     cs[3] = _roiCol2;
            rs[4] = _roiRow2; cs[4] = _roiCol2;
            rs[5] = _roiRow2; cs[5] = midC;
            rs[6] = _roiRow2; cs[6] = _roiCol1;
            rs[7] = midR;     cs[7] = _roiCol1;
        }

        private int HitRectBorderOrCorner(Point screenPt, double r1, double c1, double r2, double c2)
        {
            Point tl = ImageToScreen(new Point(c1, r1));
            Point br = ImageToScreen(new Point(c2, r2));
            double xL = Math.Min(tl.X, br.X), xR = Math.Max(tl.X, br.X);
            double yT = Math.Min(tl.Y, br.Y), yB = Math.Max(tl.Y, br.Y);
            double w = xR - xL, h = yB - yT;
            if (w < 24.0 || h < 24.0) return -1;

            double cornerTol = Math.Min(8.0, Math.Min(w, h) * 0.35);
            double edgeTol = 6.0;
            double x = screenPt.X, y = screenPt.Y;

            if (Math.Abs(x - xL) <= cornerTol && Math.Abs(y - yT) <= cornerTol) return 0;
            if (Math.Abs(x - xR) <= cornerTol && Math.Abs(y - yT) <= cornerTol) return 2;
            if (Math.Abs(x - xR) <= cornerTol && Math.Abs(y - yB) <= cornerTol) return 4;
            if (Math.Abs(x - xL) <= cornerTol && Math.Abs(y - yB) <= cornerTol) return 6;

            if (Math.Abs(y - yT) <= edgeTol && x >= xL - edgeTol && x <= xR + edgeTol) return 1;
            if (Math.Abs(x - xR) <= edgeTol && y >= yT - edgeTol && y <= yB + edgeTol) return 3;
            if (Math.Abs(y - yB) <= edgeTol && x >= xL - edgeTol && x <= xR + edgeTol) return 5;
            if (Math.Abs(x - xL) <= edgeTol && y >= yT - edgeTol && y <= yB + edgeTol) return 7;

            return -1;
        }

        private int HitRoiHandle(Point screenPt)
        {
            if (!_roiHasRect) return -1;
            return HitRectBorderOrCorner(screenPt, _roiRow1, _roiCol1, _roiRow2, _roiCol2);
        }

        private bool InsideRoi(Point imgPt)
        {
            if (!_roiHasRect) return false;
            return imgPt.Y >= _roiRow1 && imgPt.Y <= _roiRow2 &&
                   imgPt.X >= _roiCol1 && imgPt.X <= _roiCol2;
        }

        private static Cursor CursorForHandle(int h)
        {
            switch (h)
            {
                case 0: case 4: return Cursors.SizeNWSE;
                case 2: case 6: return Cursors.SizeNESW;
                case 1: case 5: return Cursors.SizeNS;
                case 3: case 7: return Cursors.SizeWE;
                default: return Cursors.SizeAll;
            }
        }

        private void ApplyRoiDrag(Point p)
        {
            if (_roiDragKind == RoiDragKind.Move)
            {
                double dR = p.Y - _roiDragDownImg.Y, dC = p.X - _roiDragDownImg.X;
                _roiRow1 = _roiOrigR1 + dR;
                _roiRow2 = _roiOrigR2 + dR;
                _roiCol1 = _roiOrigC1 + dC;
                _roiCol2 = _roiOrigC2 + dC;
                return;
            }

            if (_roiDragKind != RoiDragKind.Resize) return;

            double r1 = _roiOrigR1, r2 = _roiOrigR2, c1 = _roiOrigC1, c2 = _roiOrigC2;
            switch (_roiHandle)
            {
                case 0: r1 = p.Y; c1 = p.X; break;
                case 1: r1 = p.Y; break;
                case 2: r1 = p.Y; c2 = p.X; break;
                case 3: c2 = p.X; break;
                case 4: r2 = p.Y; c2 = p.X; break;
                case 5: r2 = p.Y; break;
                case 6: r2 = p.Y; c1 = p.X; break;
                case 7: c1 = p.X; break;
            }

            const double minSpan = 2.0;
            if (Math.Abs(r2 - r1) < minSpan || Math.Abs(c2 - c1) < minSpan) return;

            _roiRow1 = Math.Min(r1, r2);
            _roiRow2 = Math.Max(r1, r2);
            _roiCol1 = Math.Min(c1, c2);
            _roiCol2 = Math.Max(c1, c2);
        }

        public bool IsInMeasureMode
        {
            get { return _measureMode; }
            set
            {
                if (_measureMode == value) return;
                _measureMode = value;

                if (value)
                {

                    if (IsAuxRoiEditMode) EndAuxRoiEdit();
                    if (IsWindowRoiEditMode) EndWindowRoiEdit();
                    if (_roiPickMode) IsRoiPickMode = false;
                    ResetMeasureLine();
                }
                else
                {
                    ResetMeasureLine();
                }

                Cursor = value ? Cursors.Cross : null;
                _selectionLayer.Invalidate();
                InvalidateVisual();

                var hmm = MeasureModeChanged;
                if (hmm != null) hmm();
            }
        }
        private bool _measureMode;

        public event Action MeasureModeChanged;

        private bool _measureDragging;
        private bool _measureHasLine;
        private double _measureR1, _measureC1, _measureR2, _measureC2;

        public bool HasMeasureLine { get { return _measureHasLine; } }

        public event Action<double, double, double, double> MeasureCompleted;

        public void ClearMeasureLine()
        {
            if (!_measureHasLine && !_measureDragging) return;
            ResetMeasureLine();
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        private void ResetMeasureLine()
        {
            _measureDragging = false;
            _measureHasLine = false;
            _measureR1 = _measureC1 = _measureR2 = _measureC2 = 0;
        }

        internal void DrawMeasureLine(OverlayDrawContext ctx)
        {
            if (ctx == null || !_measureMode || !_measureHasLine) return;
            if (Math.Abs(_measureR2 - _measureR1) < 0.5 && Math.Abs(_measureC2 - _measureC1) < 0.5) return;

            ctx.SetDraw("margin");
            ctx.SetLineWidth(2);
            ctx.SetLineStyle(null);
            ctx.SetColor("#00E0FF");
            ctx.DispLine(_measureR1, _measureC1, _measureR2, _measureC2);

            const double tick = 7;
            ctx.SetLineWidth(1);
            ctx.DispCross(_measureR1, _measureC1, tick, 0);
            ctx.DispCross(_measureR2, _measureC2, tick, 0);
        }

        public bool TryGetRoi(out double row1, out double col1, out double row2, out double col2)
        {
            row1 = _roiRow1; col1 = _roiCol1; row2 = _roiRow2; col2 = _roiCol2;
            return _roiHasRect;
        }

        public void ClearRoi()
        {
            _roiHasRect = false;
            _roiDragging = false;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public TileImageViewer()
        {
            ShowEmptyPlaceholder = TileViewerOptions.ShowEmptyPlaceholder;
            ShowTileBorder = TileViewerOptions.ShowTileBorder;
            TileBleedPixels = TileViewerOptions.TileBleedPixels;

            MaxScale = TileViewerOptions.MaxScale;
            MinScale = TileViewerOptions.MinScale;
            ZoomOutBeyondFit = TileViewerOptions.ZoomOutBeyondFit;

            ((SolidColorBrush)_background).Freeze();
            ((SolidColorBrush)_placeholderBrush).Freeze();
            TileBorderBrush = new SolidColorBrush(TileViewerOptions.TileBorderColor);
            TileBorderBrush.Freeze();
            Focusable = true;
            ScalingMode = BitmapScalingMode.Linear;

            SnapsToDevicePixels = false;

            ClipToBounds = true;
        }

        public void SetGrid(int rows, int cols, double tileW, double tileH)
        {
            _rows = rows < 0 ? 0 : rows;
            _cols = cols < 0 ? 0 : cols;
            _tileW = tileW <= 0 ? 1 : tileW;
            _tileH = tileH <= 0 ? 1 : tileH;
            _stepX = _tileW;
            _stepY = _tileH;
            OnGridChanged();
        }

        private void OnGridChanged()
        {
            _needFit = true;
            _autoFit = true;
            InvalidateVisual();
        }

        public void SetTile(int gridIndex, BitmapSource bitmap)
        {
            if (gridIndex < 0) return;

            if (bitmap == null)
            {
                if (_tiles.Remove(gridIndex)) InvalidateVisual();
                return;
            }

            _tiles[gridIndex] = bitmap;
            InvalidateVisual();
        }

        public void SetTiles(IList<BitmapSource> bitmaps)
        {
            _tiles.Clear();
            _pinTiles.Clear();
            if (bitmaps != null)
            {
                for (int i = 0; i < bitmaps.Count; i++)
                {
                    if (bitmaps[i] != null) _tiles[i] = bitmaps[i];
                }
            }
            _needFit = true;
            _autoFit = true;
            InvalidateVisual();
        }

        public void SetTilesBatch(IList<KeyValuePair<int, BitmapSource>> tiles)
        {
            if (tiles == null || tiles.Count == 0) return;

            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].Value != null) _tiles[tiles[i].Key] = tiles[i].Value;
            }

            InvalidateVisual();
        }

        public void SetPinTile(int gridIndex, BitmapSource bitmap)
        {
            if (gridIndex < 0) return;

            if (bitmap == null)
            {
                if (_pinTiles.Remove(gridIndex) && _showPinChannel) InvalidateVisual();
                return;
            }

            _pinTiles[gridIndex] = bitmap;
            if (_showPinChannel) InvalidateVisual();
        }

        public void SetPinTilesBatch(IList<KeyValuePair<int, BitmapSource>> tiles)
        {
            if (tiles == null || tiles.Count == 0) return;

            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].Value != null) _pinTiles[tiles[i].Key] = tiles[i].Value;
            }

            if (_showPinChannel) InvalidateVisual();
        }

        public void ClearPinTiles()
        {
            if (_pinTiles.Count == 0) return;
            _pinTiles.Clear();
            if (_showPinChannel) InvalidateVisual();
        }

        public void ClearTiles()
        {
            _tiles.Clear();
            _pinTiles.Clear();
            _needFit = true;
            _autoFit = true;
            InvalidateVisual();
        }

        public void Redraw()
        {
            InvalidateVisual();
        }

        private Thickness _viewPadding;

        public Thickness ViewPadding
        {
            get { return _viewPadding; }
            set
            {
                if (_viewPadding.Equals(value)) return;
                _viewPadding = value;

                if (_autoFit) _needFit = true;
                InvalidateVisual();
            }
        }

        private void GetAvailableViewport(out double width, out double height)
        {
            double w = ActualWidth - _viewPadding.Left - _viewPadding.Right;
            double h = ActualHeight - _viewPadding.Top - _viewPadding.Bottom;
            width = w > 0 ? w : ActualWidth;
            height = h > 0 ? h : ActualHeight;
        }

        public void GetContentSize(out double width, out double height)
        {
            width = _cols <= 0 ? 0 : (_cols - 1) * _stepX + _tileW;
            height = _rows <= 0 ? 0 : (_rows - 1) * _stepY + _tileH;
        }

        public void FitToWindow()
        {
            double cw, ch;
            GetAvailableViewport(out cw, out ch);
            if (cw <= 0 || ch <= 0) return;

            double totalW, totalH;
            GetContentSize(out totalW, out totalH);
            if (totalW <= 0 || totalH <= 0)
            {
                _matrix = Matrix.Identity;
                _needFit = false;
                _autoFit = true;
                InvalidateVisual();
                RaiseViewChanged();
                return;
            }

            double s = Math.Min(cw / totalW, ch / totalH);

            var m = Matrix.Identity;
            m.Scale(s, s);
            m.Translate(
                _viewPadding.Left + (cw - totalW * s) / 2.0,
                _viewPadding.Top + (ch - totalH * s) / 2.0);

            _matrix = m;
            _needFit = false;
            _autoFit = true;
            InvalidateVisual();
            RaiseViewChanged();
        }

        public void SetViewRect(double row1, double col1, double row2, double col2)
        {
            double cw, ch;
            GetAvailableViewport(out cw, out ch);
            if (cw <= 0 || ch <= 0) return;

            double spanW = Math.Abs(col2 - col1);
            double spanH = Math.Abs(row2 - row1);
            if (spanW <= 0 || spanH <= 0) return;

            double s = Math.Min(cw / spanW, ch / spanH);

            double hi = EffectiveMaxScale();
            double lo = EffectiveMinScale();
            if (s > hi) s = hi;
            if (s < lo) s = lo;

            var m = Matrix.Identity;
            m.Scale(s, s);
            m.Translate(
                _viewPadding.Left + (cw - spanW * s) / 2.0 - Math.Min(col1, col2) * s,
                _viewPadding.Top + (ch - spanH * s) / 2.0 - Math.Min(row1, row2) * s);

            _matrix = m;
            _needFit = false;
            _autoFit = false;
            InvalidateVisual();
            RaiseViewChanged();
        }

        public void GetViewRect(out double row1, out double col1, out double row2, out double col2)
        {
            Matrix inv = _matrix;
            if (inv.HasInverse) inv.Invert();

            Point p1 = inv.Transform(new Point(0, 0));
            Point p2 = inv.Transform(new Point(ActualWidth, ActualHeight));

            col1 = p1.X; row1 = p1.Y;
            col2 = p2.X; row2 = p2.Y;
        }

        public void CenterOn(double imgRow, double imgCol, double spanRows, double spanCols)
        {
            SetViewRect(imgRow - spanRows / 2, imgCol - spanCols / 2,
                        imgRow + spanRows / 2, imgCol + spanCols / 2);
        }

        public void PanToImagePoint(double imgRow, double imgCol)
        {
            double cw, ch;
            GetAvailableViewport(out cw, out ch);
            if (cw <= 0 || ch <= 0) return;

            double s = Scale;
            double centerX = _viewPadding.Left + cw / 2.0;
            double centerY = _viewPadding.Top + ch / 2.0;

            var m = _matrix;
            m.OffsetX = centerX - imgCol * s;
            m.OffsetY = centerY - imgRow * s;
            _matrix = m;
            _needFit = false;
            _autoFit = false;
            InvalidateVisual();
            RaiseViewChanged();
        }

        public void ZoomAt(Point screenPoint, double factor)
        {
            if (factor <= 0) return;

            double cur = Scale;
            double target = cur * factor;

            if (!ClampScale(ref target)) return;

            double realFactor = target / cur;

            var m = _matrix;
            m.ScaleAt(realFactor, realFactor, screenPoint.X, screenPoint.Y);
            _matrix = m;
            _needFit = false;
            _autoFit = false;
            InvalidateVisual();
            RaiseViewChanged();
        }

        public void PanBy(Vector screenDelta)
        {
            var m = _matrix;
            m.Translate(screenDelta.X, screenDelta.Y);
            _matrix = m;
            _needFit = false;
            _autoFit = false;
            InvalidateVisual();
            RaiseViewChanged();
        }

        public Point ImageToScreen(Point imagePoint)
        {
            return _matrix.Transform(imagePoint);
        }

        public Point ScreenToImage(Point screenPoint)
        {
            Matrix inv = _matrix;
            if (!inv.HasInverse) return new Point();
            inv.Invert();
            return inv.Transform(screenPoint);
        }

        private void RaiseViewChanged()
        {
            var h = ViewChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private sealed class OverlayLayer
        {
            public Action<OverlayDrawContext> Draw;
            public DrawingGroup Cache;
            public double CacheScale = double.NaN;

            public void Invalidate()
            {
                Cache = null;
                CacheScale = double.NaN;
            }
        }

        private readonly OverlayLayer _selectionLayer = new OverlayLayer();
        private readonly OverlayLayer _resultLayer = new OverlayLayer();
        private bool _overlayVisible = true;

        public Action<OverlayDrawContext> SelectionDraw
        {
            get { return _selectionLayer.Draw; }
            set
            {
                _selectionLayer.Draw = value;
                InvalidateOverlay();
            }
        }

        public Action<OverlayDrawContext> OverlayDraw
        {
            get { return _resultLayer.Draw; }
            set
            {
                _resultLayer.Draw = value;
                InvalidateOverlay();
            }
        }

        public bool OverlayVisible
        {
            get { return _overlayVisible; }
            set
            {
                if (_overlayVisible == value) return;
                _overlayVisible = value;
                InvalidateVisual();
            }
        }

        public void InvalidateOverlay()
        {
            _selectionLayer.Invalidate();
            _resultLayer.Invalidate();
            InvalidateVisual();
        }

        private DrawingGroup GetOrBuildOverlay(OverlayLayer layer, double scale)
        {
            var draw = layer.Draw;
            if (draw == null) return null;

            if (layer.Cache != null && Math.Abs(layer.CacheScale - scale) < 1e-9)
                return layer.Cache;

            var group = new DrawingGroup();
            try
            {
                using (DrawingContext c = group.Open())
                {
                    var ctx = new OverlayDrawContext(c, scale);
                    draw(ctx);
                    ctx.Complete();
                }
                group.Freeze();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("叠加层构建失败: " + ex.Message);
                return layer.Cache;
            }

            layer.Cache = group;
            layer.CacheScale = scale;
            return group;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (_needFit && ActualWidth > 0 && ActualHeight > 0)
            {
                FitToWindow();
            }

            var viewport = new Rect(0, 0, ActualWidth, ActualHeight);

            var clipGeo = new RectangleGeometry(viewport);
            clipGeo.Freeze();
            dc.PushClip(clipGeo);

            dc.DrawRectangle(Background, null, viewport);

            if (_rows <= 0 || _cols <= 0)
            {
                dc.Pop();
                return;
            }

            Matrix m = _matrix;
            dc.PushTransform(new MatrixTransform(m));

            double vx0, vy0, vx1, vy1;
            GetVisibleImageBounds(out vx0, out vy0, out vx1, out vy1);

            if (ShowEmptyPlaceholder)
            {
                double contentW, contentH;
                GetContentSize(out contentW, out contentH);
                if (contentW > 0 && contentH > 0)
                {
                    dc.DrawRectangle(PlaceholderBrush, null, new Rect(0, 0, contentW, contentH));
                }
            }

            Brush borderBrush = ShowTileBorder ? TileBorderBrush : null;
            Pen borderPen = borderBrush == null
                ? null
                : new Pen(borderBrush, 1.0 / Math.Max(m.M11, 1e-6));

            double bleed = TileBleedPixels <= 0 ? 0 : TileBleedPixels / Math.Max(m.M11, 1e-6);

            for (int r = 0; r < _rows; r++)
            {
                double y = r * _stepY;
                if (y + _tileH < vy0 || y > vy1) continue;

                for (int c = 0; c < _cols; c++)
                {
                    int cellIdx = r * _cols + c;

                    double x = c * _stepX;
                    if (x + _tileW < vx0 || x > vx1) continue;

                    var cellRect = new Rect(x, y, _tileW, _tileH);

                    BitmapSource bmp;
                    int cellIndex = cellIdx;
                    bool has;

                    if (_showPinChannel && _pinTiles.TryGetValue(cellIndex, out bmp) && bmp != null)
                    {
                        has = true;
                    }
                    else
                    {
                        has = _tiles.TryGetValue(cellIndex, out bmp) && bmp != null;
                    }

                    if (has)
                    {

                        var drawRect = bleed <= 0
                            ? cellRect
                            : new Rect(x, y, _tileW + bleed, _tileH + bleed);
                        dc.DrawImage(bmp, drawRect);
                    }

                    if (borderPen != null)
                    {
                        dc.DrawRectangle(null, borderPen, cellRect);
                    }
                }
            }

            DrawingGroup selection = GetOrBuildOverlay(_selectionLayer, m.M11);
            if (selection != null) dc.DrawDrawing(selection);

            if (_overlayVisible)
            {
                DrawingGroup result = GetOrBuildOverlay(_resultLayer, m.M11);
                if (result != null) dc.DrawDrawing(result);
            }

            dc.Pop();

            DrawAxisIndicator(dc);

            dc.Pop();
        }

        private void GetVisibleImageBounds(out double x0, out double y0, out double x1, out double y1)
        {
            Point p1 = ScreenToImage(new Point(0, 0));
            Point p2 = ScreenToImage(new Point(ActualWidth, ActualHeight));

            x0 = Math.Min(p1.X, p2.X);
            x1 = Math.Max(p1.X, p2.X);
            y0 = Math.Min(p1.Y, p2.Y);
            y1 = Math.Max(p1.Y, p2.Y);
        }

        public Rect VisibleImageRect
        {
            get
            {
                if (ActualWidth <= 0 || ActualHeight <= 0) return Rect.Empty;
                double x0, y0, x1, y1;
                GetVisibleImageBounds(out x0, out y0, out x1, out y1);
                if (x1 <= x0 || y1 <= y0) return Rect.Empty;
                return new Rect(new Point(x0, y0), new Point(x1, y1));
            }
        }

        public bool ShowAxisIndicator { get; set; }

        private static readonly Brush HudBackBrush = FreezeBrush(Color.FromArgb(150, 0, 0, 0));
        private static readonly Brush HudAxisBrush = FreezeBrush(Color.FromRgb(240, 240, 240));
        private static readonly Pen HudAxisPen = FreezePen(Color.FromRgb(240, 240, 240), 1.4);
        private static readonly Pen HudOutlinePen = FreezePen(Color.FromArgb(200, 0, 0, 0), 3.4);
        private static readonly Typeface HudTypeface =
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        private static Brush FreezeBrush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Pen FreezePen(Color c, double thickness)
        {
            var p = new Pen(FreezeBrush(c), thickness);
            p.Freeze();
            return p;
        }

        private void DrawAxisIndicator(DrawingContext dc)
        {
            if (!ShowAxisIndicator) return;

            double w = ActualWidth, h = ActualHeight;
            if (w < 130 || h < 130) return;

            const double pad = 14, box = 76, axLen = 36;
            double bx = pad, by = h - pad - box;

            dc.DrawRoundedRectangle(HudBackBrush, null, new Rect(bx, by, box, box), 6, 6);

            double ox = bx + 24, oy = by + box - 24;
            var pO = new Point(ox, oy);
            var pX = new Point(ox + axLen, oy);
            var pY = new Point(ox, oy - axLen);

            dc.DrawLine(HudOutlinePen, pO, pX);
            dc.DrawLine(HudOutlinePen, pO, pY);
            dc.DrawLine(HudAxisPen, pO, pX);
            dc.DrawLine(HudAxisPen, pO, pY);

            DrawHudArrow(dc, pX, new Vector(1, 0));
            DrawHudArrow(dc, pY, new Vector(0, -1));
            dc.DrawEllipse(HudAxisBrush, null, pO, 2.0, 2.0);

            DrawHudText(dc, "X", ox + axLen + 4, oy - 13);
            DrawHudText(dc, "Y", ox + 5, oy - axLen - 3);
            DrawHudText(dc, "O", ox + 4, oy + 3);
        }

        private static void DrawHudArrow(DrawingContext dc, Point tip, Vector dir)
        {
            const double size = 6.0, halfW = 2.6;
            Vector d = dir;
            d.Normalize();
            var n = new Vector(-d.Y, d.X);
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(tip, true, true);
                ctx.LineTo(tip - d * size + n * halfW, true, false);
                ctx.LineTo(tip - d * size - n * halfW, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(HudAxisBrush, null, geo);
        }

        private void DrawHudText(DrawingContext dc, string text, double x, double y)
        {
            var ft = new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, HudTypeface, 11, HudAxisBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(ft, new Point(x, y));
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (_autoFit) _needFit = true;
            InvalidateVisual();
        }

        private const double DragThreshold = TileViewerOptions.DragThreshold;
        private bool _isPanning;
        private bool _rightDragged;
        private Point _rightDownPoint;
        private Point _panLastPoint;

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            double step = TileViewerOptions.WheelZoomStep;
            double factor = e.Delta > 0 ? step : 1.0 / step;
            ZoomAt(e.GetPosition(this), factor);
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Focus();

            if (_measureMode)
            {
                Point pm = ScreenToImage(e.GetPosition(this));
                _measureR1 = pm.Y; _measureC1 = pm.X;
                _measureR2 = pm.Y; _measureC2 = pm.X;
                _measureDragging = true;
                _measureHasLine = true;
                CaptureMouse();
                _selectionLayer.Invalidate();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (IsAuxRoiEditMode)
            {
                HandleAuxMouseLeftButtonDown(e);
                return;
            }

            if (IsWindowRoiEditMode)
            {
                HandleWinRoiMouseLeftButtonDown(e);
                return;
            }

            if (_roiPickMode || (IsRoiAdjustable && _roiHasRect))
            {
                Point screen = e.GetPosition(this);
                Point d = ScreenToImage(screen);

                if (IsRoiAdjustable && _roiHasRect)
                {
                    int h = HitRoiHandle(screen);
                    if (h >= 0 || InsideRoi(d))
                    {
                        _roiDragKind = h >= 0 ? RoiDragKind.Resize : RoiDragKind.Move;
                        _roiHandle = h;
                        _roiDragDownImg = d;
                        _roiOrigR1 = _roiRow1; _roiOrigC1 = _roiCol1;
                        _roiOrigR2 = _roiRow2; _roiOrigC2 = _roiCol2;
                        Cursor = h >= 0 ? CursorForHandle(h) : Cursors.SizeAll;
                        CaptureMouse();
                        var hds = RoiDragStateChanged;
                        if (hds != null) hds();
                        e.Handled = true;
                        return;
                    }

                    var outsideAt = RoiClickedOutsideAt;
                    if (outsideAt != null)
                    {
                        outsideAt(d.Y, d.X);
                    }
                    else
                    {
                        var outside = RoiClickedOutside;
                        if (outside != null) outside();
                    }
                    e.Handled = true;
                    return;
                }

                _roiDownRow = d.Y;
                _roiDownCol = d.X;
                _roiDragging = true;
                _roiHasRect = false;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            Point down = e.GetPosition(this);
            Point dimg = ScreenToImage(down);
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            _boxArmed = true;
            _boxSelecting = false;
            _selDragArmed = !ctrl && CanDragSelectedAt != null && CanDragSelectedAt(dimg.Y, dimg.X);
            _selDragging = false;
            _boxDownScreen = down;
            _boxDownRow = dimg.Y;
            _boxDownCol = dimg.X;
            CaptureMouse();
            e.Handled = true;
        }

        private bool _boxArmed;
        private bool _boxSelecting;
        private bool _selDragArmed;
        private bool _selDragging;
        private Point _boxDownScreen;
        private double _boxDownRow, _boxDownCol;
        private double _boxR1, _boxC1, _boxR2, _boxC2;

        public event Action<double, double, double, double> BoxSelected;

        public Func<double, double, bool> CanDragSelectedAt { get; set; }

        public event Action<double, double> SelectedDragMoving;

        public event Action<double, double> SelectedDragCompleted;

        public bool IsBoxSelecting { get { return _boxSelecting; } }

        public void GetBoxSelectRect(out double r1, out double c1, out double r2, out double c2)
        {
            r1 = _boxR1; c1 = _boxC1; r2 = _boxR2; c2 = _boxC2;
        }

        private void CancelBoxSelect()
        {
            _boxArmed = false;
            if (_boxSelecting)
            {
                _boxSelecting = false;
                _selectionLayer.Invalidate();
                InvalidateVisual();
            }
        }

        public void DrawBoxSelect(OverlayDrawContext ctx)
        {
            if (ctx == null || !_boxSelecting) return;
            if (_boxR2 - _boxR1 <= 0 || _boxC2 - _boxC1 <= 0) return;

            ctx.SetLineWidth(1);
            ctx.SetLineStyle(new double[] { 6, 4 });
            ctx.SetDraw("margin");
            ctx.SetColor("cyan");
            ctx.DispRectangle1(_boxR1, _boxC1, _boxR2, _boxC2);
            ctx.SetLineStyle(null);
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle)
            {
                FitToWindow();
                e.Handled = true;
                return;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
        {

            if (_measureMode)
            {
                e.Handled = true;
                return;
            }

            _rightDownPoint = e.GetPosition(this);
            _panLastPoint = _rightDownPoint;
            _rightDragged = false;
            _isPanning = true;
            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point pos = e.GetPosition(this);

            if (_measureMode && _measureDragging)
            {
                Point pm = ScreenToImage(pos);
                _measureR2 = pm.Y; _measureC2 = pm.X;
                _selectionLayer.Invalidate();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (IsAuxRoiEditMode && HandleAuxMouseMove(e, pos))
                return;

            if (IsWindowRoiEditMode && HandleWinRoiMouseMove(e, pos))
                return;

            if (_roiDragKind != RoiDragKind.None && e.LeftButton == MouseButtonState.Pressed)
            {
                Point pd = ScreenToImage(pos);
                ApplyRoiDrag(pd);
                _selectionLayer.Invalidate();
                InvalidateVisual();
                var hm = MousePositionChanged;
                if (hm != null) hm(pd.Y, pd.X);
                e.Handled = true;
                return;
            }

            if (IsRoiAdjustable && _roiHasRect && !_roiDragging && !IsAuxRoiEditMode && !IsWindowRoiEditMode)
            {
                int hh2 = HitRoiHandle(pos);
                Cursor = hh2 >= 0 ? CursorForHandle(hh2)
                       : (InsideRoi(ScreenToImage(pos)) ? Cursors.SizeAll : Cursors.Arrow);
            }

            if (_roiPickMode && _roiDragging && e.LeftButton == MouseButtonState.Pressed)
            {
                Point p = ScreenToImage(pos);
                _roiRow1 = Math.Min(_roiDownRow, p.Y);
                _roiCol1 = Math.Min(_roiDownCol, p.X);
                _roiRow2 = Math.Max(_roiDownRow, p.Y);
                _roiCol2 = Math.Max(_roiDownCol, p.X);
                _selectionLayer.Invalidate();
                InvalidateVisual();

                var hh = MousePositionChanged;
                if (hh != null) hh(p.Y, p.X);
                e.Handled = true;
                return;
            }

            if (_isPanning && e.RightButton == MouseButtonState.Pressed)
            {
                if (!_rightDragged)
                {
                    if (Math.Abs(pos.X - _rightDownPoint.X) > DragThreshold ||
                        Math.Abs(pos.Y - _rightDownPoint.Y) > DragThreshold)
                    {
                        _rightDragged = true;
                    }
                }

                if (_rightDragged)
                {
                    Cursor = Cursors.SizeAll;
                    PanBy(new Vector(pos.X - _panLastPoint.X, pos.Y - _panLastPoint.Y));
                    _panLastPoint = pos;
                }
                e.Handled = true;
                return;
            }

            if (_boxArmed && e.LeftButton == MouseButtonState.Pressed)
            {
                if (_selDragArmed)
                {
                    if (!_selDragging &&
                        (Math.Abs(pos.X - _boxDownScreen.X) > DragThreshold ||
                         Math.Abs(pos.Y - _boxDownScreen.Y) > DragThreshold))
                    {
                        _selDragging = true;
                        Cursor = Cursors.SizeAll;
                    }
                    if (_selDragging)
                    {
                        Point pimg = ScreenToImage(pos);
                        SelectedDragMoving?.Invoke(pimg.Y - _boxDownRow, pimg.X - _boxDownCol);
                        MousePositionChanged?.Invoke(pimg.Y, pimg.X);
                        e.Handled = true;
                        return;
                    }
                }
                else if (IsBoxSelectEnabled)
                {
                    if (!_boxSelecting &&
                        (Math.Abs(pos.X - _boxDownScreen.X) > DragThreshold ||
                         Math.Abs(pos.Y - _boxDownScreen.Y) > DragThreshold))
                    {
                        _boxSelecting = true;
                    }

                    if (_boxSelecting)
                    {
                        Point pimg = ScreenToImage(pos);
                        _boxR1 = Math.Min(_boxDownRow, pimg.Y);
                        _boxR2 = Math.Max(_boxDownRow, pimg.Y);
                        _boxC1 = Math.Min(_boxDownCol, pimg.X);
                        _boxC2 = Math.Max(_boxDownCol, pimg.X);

                        _selectionLayer.Invalidate();
                        InvalidateVisual();

                        var hb = MousePositionChanged;
                        if (hb != null) hb(pimg.Y, pimg.X);
                        e.Handled = true;
                        return;
                    }
                }
            }

            Point img = ScreenToImage(pos);
            if (!_roiPickMode && !IsRoiAdjustable && !_isPanning && !_boxArmed && !IsAuxRoiEditMode && !IsWindowRoiEditMode)
            {
                Cursor = (CanDragSelectedAt != null && CanDragSelectedAt(img.Y, img.X))
                    ? Cursors.SizeAll : Cursors.Arrow;
            }
            var h = MousePositionChanged;
            if (h != null) h(img.Y, img.X);

            base.OnMouseMove(e);
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {

            if (_measureMode)
            {
                if (_measureHasLine && !_measureDragging)
                {
                    var hm = MeasureCompleted;
                    if (hm != null) hm(_measureR1, _measureC1, _measureR2, _measureC2);
                }
                IsInMeasureMode = false;
                e.Handled = true;
                return;
            }

            Point up = e.GetPosition(this);
            bool wasDragged = _rightDragged
                || Math.Abs(up.X - _rightDownPoint.X) > DragThreshold
                || Math.Abs(up.Y - _rightDownPoint.Y) > DragThreshold;

            _isPanning = false;
            _rightDragged = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (_roiPickMode) Cursor = Cursors.Cross;

            if (!wasDragged)
            {
                if (IsRoiAdjustable)
                {
                    var hf = RoiFinishRequested;
                    if (hf != null) hf();
                }
                else if (!_roiPickMode && !IsAuxRoiEditMode && !IsWindowRoiEditMode)
                {

                    Point img = ScreenToImage(up);
                    var h = ContextMenuRequested;
                    if (h != null) h(img.Y, img.X);
                }
            }

            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            _isPanning = false;
            _rightDragged = false;
            _auxDragKind = AuxDragKind.None;
            _auxDragHandle = -1;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            CancelBoxSelect();
            base.OnLostMouseCapture(e);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {

            if (_measureMode && _measureDragging)
            {
                Point pm = ScreenToImage(e.GetPosition(this));
                _measureR2 = pm.Y; _measureC2 = pm.X;
                _measureDragging = false;
                if (IsMouseCaptured) ReleaseMouseCapture();
                _selectionLayer.Invalidate();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (IsAuxRoiEditMode && HandleAuxMouseLeftButtonUp(e))
                return;

            if (IsWindowRoiEditMode && HandleWinRoiMouseLeftButtonUp(e))
                return;

            if (_roiDragKind != RoiDragKind.None)
            {
                _roiDragKind = RoiDragKind.None;
                _roiHandle = -1;
                if (IsMouseCaptured) ReleaseMouseCapture();
                _roiHasRect = true;
                _selectionLayer.Invalidate();
                InvalidateVisual();

                var ha = RoiAdjusted;
                if (ha != null) ha(_roiRow1, _roiCol1, _roiRow2, _roiCol2);

                var hde = RoiDragStateChanged;
                if (hde != null) hde();
                e.Handled = true;
                return;
            }

            if (_roiPickMode && _roiDragging)
            {
                Point p = ScreenToImage(e.GetPosition(this));
                _roiRow1 = Math.Min(_roiDownRow, p.Y);
                _roiCol1 = Math.Min(_roiDownCol, p.X);
                _roiRow2 = Math.Max(_roiDownRow, p.Y);
                _roiCol2 = Math.Max(_roiDownCol, p.X);

                _roiDragging = false;
                if (IsMouseCaptured) ReleaseMouseCapture();

                if ((_roiRow2 - _roiRow1) >= 4 || (_roiCol2 - _roiCol1) >= 4)
                    _roiHasRect = true;
                else
                    _roiHasRect = false;

                _selectionLayer.Invalidate();
                InvalidateVisual();

                if (_roiHasRect)
                {
                    var cb = RoiCompleted;
                    if (cb != null) cb(_roiRow1, _roiCol1, _roiRow2, _roiCol2);
                }

                e.Handled = true;
                return;
            }

            if (_boxArmed)
            {
                bool wasSelecting = _boxSelecting;
                bool wasSelDragging = _selDragging;
                double downRow = _boxDownRow, downCol = _boxDownCol;
                double r1 = _boxR1, c1 = _boxC1, r2 = _boxR2, c2 = _boxC2;
                Point pos = e.GetPosition(this);

                if (IsMouseCaptured) ReleaseMouseCapture();
                _selDragArmed = false;
                _selDragging = false;
                Cursor = Cursors.Arrow;
                CancelBoxSelect();
                e.Handled = true;

                if (wasSelDragging)
                {
                    Point pimg = ScreenToImage(pos);
                    SelectedDragCompleted?.Invoke(pimg.Y - downRow, pimg.X - downCol);
                    return;
                }

                if (wasSelecting)
                {
                    var hb = BoxSelected;
                    if (hb != null) hb(r1, c1, r2, c2);
                    return;
                }

                Point img = ScreenToImage(pos);
                var h = TileClicked;
                if (h != null) h(img.Y, img.X);
                return;
            }

            base.OnMouseLeftButtonUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {

            if (_measureMode && e.Key == Key.Escape)
            {
                IsInMeasureMode = false;
                e.Handled = true;
                return;
            }

            if (IsAuxRoiEditMode && e.Key == Key.Escape)
            {
                EndAuxRoiEdit();
                var cb = AuxRoiEditCancelled;
                if (cb != null) cb();
                e.Handled = true;
                return;
            }

            if (IsWindowRoiEditMode && e.Key == Key.Escape)
            {
                EndWindowRoiEdit();
                var cb = WindowRoiEditCancelled;
                if (cb != null) cb();
                e.Handled = true;
                return;
            }

            if (_roiPickMode && (e.Key == Key.Escape))
            {
                _roiDragging = false;
                _roiHasRect = false;
                if (IsMouseCaptured) ReleaseMouseCapture();
                _selectionLayer.Invalidate();
                InvalidateVisual();
                var cb = RoiCancelled;
                if (cb != null) cb();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        internal void DrawRoiRubberBand(OverlayDrawContext ctx)
        {
            if (ctx == null) return;

            if (!_roiPickMode && !_roiHasRect) return;
            if (!_roiDragging && !_roiHasRect) return;
            if (_roiRow2 - _roiRow1 <= 0 && _roiCol2 - _roiCol1 <= 0) return;

            bool adjustableDone = IsRoiAdjustable && _roiHasRect;

            ctx.SetDraw("margin");
            ctx.SetLineWidth(2);
            ctx.SetLineStyle(adjustableDone ? null : (_roiHasRect ? null : new double[] { 6, 4 }));

            ctx.SetColor(adjustableDone ? "#2F81F7" : (_roiHasRect ? "green" : "yellow"));
            ctx.DispRectangle1(_roiRow1, _roiCol1, _roiRow2, _roiCol2);
            if (adjustableDone)
            {
                ctx.DispRootBottomTriangle(_roiRow1, _roiCol1, _roiRow2, _roiCol2);
            }
        }

        private const string AuxBoxColor = "#F0D23C";
        private const string AuxPeerBoxColor = "#99F0D23C";
        private const string AuxRingColor = "#50BEFF";
        private const string AuxCaliperColor = "#FFC850";
        private const int AuxMaxCalipersDrawn = 120;

        private AuxRoiEditKind _auxRoiKind = AuxRoiEditKind.None;
        private double _auxRefRow, _auxRefCol, _auxRefW, _auxRefH;
        private double _auxRow1, _auxCol1, _auxRow2, _auxCol2;
        private readonly List<Rect> _auxPeerRects = new List<Rect>();

        private double _auxCircleMinR;
        private double _auxCircleMaxR;
        private int _auxCircleRadNum = 36;
        private double _auxCircleEdgeWidth = 5.0;

        private bool _auxFittedCircleOk;
        private double _auxFittedCircleRow;
        private double _auxFittedCircleCol;
        private double _auxFittedCircleR;

        private enum AuxDragKind { None, Move, Resize, CircleMin, CircleMax }
        private AuxDragKind _auxDragKind = AuxDragKind.None;
        private int _auxDragHandle = -1;
        private Point _auxDragDownImg;
        private double _auxOrigR1, _auxOrigC1, _auxOrigR2, _auxOrigC2;

        public AuxRoiEditKind AuxRoiKind => _auxRoiKind;

        public bool IsAuxRoiEditMode => _auxRoiKind != AuxRoiEditKind.None;

        public event Action<double, double, double, double> AuxRoiRectChanged;

        public event Action<double, double> AuxCircleRadiusChanged;

        public event Action AuxRoiEditCancelled;

        public event Action AuxRoiModeChanged;

        public void BeginAuxRoiEdit(
            AuxRoiEditKind kind,
            double refRow, double refCol, double refW, double refH,
            double u, double v, double rw, double rh,
            IList<Rect> peerPinRects = null,
            double circleMinR = 0, double circleMaxR = 0,
            int circleRadNum = 36, double circleEdgeWidth = 5.0)
        {
            if (kind == AuxRoiEditKind.None || refW <= 0.5 || refH <= 0.5) return;

            if (IsWindowRoiEditMode) EndWindowRoiEdit();
            if (_measureMode) IsInMeasureMode = false;
            if (_roiPickMode) IsRoiPickMode = false;
            if (IsRoiAdjustable || _roiHasRect)
            {
                EndRoiEdit();
                ClearRoi();
            }
            CancelBoxSelect();

            _auxRefRow = refRow;
            _auxRefCol = refCol;
            _auxRefW = refW;
            _auxRefH = refH;

            _auxPeerRects.Clear();
            if (peerPinRects != null)
            {
                for (int i = 0; i < peerPinRects.Count; i++)
                    _auxPeerRects.Add(peerPinRects[i]);
            }

            _auxCircleMinR = Math.Max(0, circleMinR);
            _auxCircleMaxR = Math.Max(_auxCircleMinR + 1.0, circleMaxR);
            _auxCircleRadNum = Math.Max(3, circleRadNum);
            _auxCircleEdgeWidth = Math.Max(1.0, circleEdgeWidth);
            _auxFittedCircleOk = false;

            _auxDragKind = AuxDragKind.None;
            _auxDragHandle = -1;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            _auxRoiKind = kind;

            ApplyNormalizedToAuxRect(u, v, rw, rh);
            _selectionLayer.Invalidate();
            InvalidateVisual();

            var mc = AuxRoiModeChanged;
            if (mc != null) mc();
        }

        public void UpdateAuxRoiFromNormalized(double u, double v, double rw, double rh)
        {
            if (!IsAuxRoiEditMode) return;
            ApplyNormalizedToAuxRect(u, v, rw, rh);
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void UpdateAuxCircleGuides(double circleMinR, double circleMaxR, int circleRadNum, double circleEdgeWidth)
        {
            if (_auxRoiKind != AuxRoiEditKind.CircleFind) return;
            _auxCircleMinR = Math.Max(0, circleMinR);
            _auxCircleMaxR = Math.Max(_auxCircleMinR + 1.0, circleMaxR);
            _auxCircleRadNum = Math.Max(3, circleRadNum);
            _auxCircleEdgeWidth = Math.Max(1.0, circleEdgeWidth);
            _auxFittedCircleOk = false;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void UpdateAuxFittedCirclePreview(bool ok, double displayRow, double displayCol, double displayRadius)
        {
            if (_auxRoiKind != AuxRoiEditKind.CircleFind) return;
            _auxFittedCircleOk = ok && displayRadius > 0.5;
            _auxFittedCircleRow = displayRow;
            _auxFittedCircleCol = displayCol;
            _auxFittedCircleR = displayRadius;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void EndAuxRoiEdit()
        {
            if (_auxRoiKind == AuxRoiEditKind.None) return;
            _auxRoiKind = AuxRoiEditKind.None;
            _auxDragKind = AuxDragKind.None;
            _auxDragHandle = -1;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            _auxFittedCircleOk = false;
            _auxPeerRects.Clear();
            if (IsMouseCaptured) ReleaseMouseCapture();
            Cursor = null;
            _selectionLayer.Invalidate();
            InvalidateVisual();

            var mc = AuxRoiModeChanged;
            if (mc != null) mc();
        }

        private void ApplyNormalizedToAuxRect(double u, double v, double rw, double rh)
        {
            double cx = _auxRefCol + u * _auxRefW;
            double cy = _auxRefRow + v * _auxRefH;
            double w = Math.Max(2.0, Math.Abs(rw) * _auxRefW);
            double h = Math.Max(2.0, Math.Abs(rh) * _auxRefH);
            _auxRow1 = cy - h / 2.0;
            _auxRow2 = cy + h / 2.0;
            _auxCol1 = cx - w / 2.0;
            _auxCol2 = cx + w / 2.0;
        }

        private void ComputeAuxNormalized(out double u, out double v, out double rw, out double rh)
        {
            double cx = (_auxCol1 + _auxCol2) / 2.0;
            double cy = (_auxRow1 + _auxRow2) / 2.0;
            double w = Math.Max(1.0, _auxCol2 - _auxCol1);
            double h = Math.Max(1.0, _auxRow2 - _auxRow1);
            u = _auxRefW > 0.5 ? (cx - _auxRefCol) / _auxRefW : 0;
            v = _auxRefH > 0.5 ? (cy - _auxRefRow) / _auxRefH : 0;
            rw = _auxRefW > 0.5 ? w / _auxRefW : 1.0;
            rh = _auxRefH > 0.5 ? h / _auxRefH : 1.0;
        }

        private void GetAuxHandles(double[] rs, double[] cs)
        {
            double midR = (_auxRow1 + _auxRow2) / 2.0, midC = (_auxCol1 + _auxCol2) / 2.0;
            rs[0] = _auxRow1; cs[0] = _auxCol1;
            rs[1] = _auxRow1; cs[1] = midC;
            rs[2] = _auxRow1; cs[2] = _auxCol2;
            rs[3] = midR;     cs[3] = _auxCol2;
            rs[4] = _auxRow2; cs[4] = _auxCol2;
            rs[5] = _auxRow2; cs[5] = midC;
            rs[6] = _auxRow2; cs[6] = _auxCol1;
            rs[7] = midR;     cs[7] = _auxCol1;
        }

        private int HitAuxHandle(Point screenPt)
        {
            return HitRectBorderOrCorner(screenPt, _auxRow1, _auxCol1, _auxRow2, _auxCol2);
        }

        private bool TryHitAuxCircleRing(Point screenPt, out bool isMaxRing)
        {
            isMaxRing = false;
            if (_auxRoiKind != AuxRoiEditKind.CircleFind) return false;

            double cx = (_auxCol1 + _auxCol2) / 2.0;
            double cy = (_auxRow1 + _auxRow2) / 2.0;
            Point centerScreen = ImageToScreen(new Point(cx, cy));
            double dScreen = Math.Sqrt(
                (screenPt.X - centerScreen.X) * (screenPt.X - centerScreen.X) +
                (screenPt.Y - centerScreen.Y) * (screenPt.Y - centerScreen.Y));

            double scale = Math.Max(1e-6, Scale);
            double rMaxScreen = _auxCircleMaxR * scale;
            double rMinScreen = _auxCircleMinR * scale;
            const double tol = 8.0;

            if (Math.Abs(dScreen - rMaxScreen) <= tol) { isMaxRing = true; return true; }
            if (rMinScreen > 1.0 && Math.Abs(dScreen - rMinScreen) <= tol) { isMaxRing = false; return true; }
            return false;
        }

        private bool InsideAuxRect(Point imgPt)
        {
            return imgPt.Y >= _auxRow1 && imgPt.Y <= _auxRow2
                && imgPt.X >= _auxCol1 && imgPt.X <= _auxCol2;
        }

        private bool CanMoveAuxRectAt(Point imgPt)
        {
            if (!InsideAuxRect(imgPt)) return false;
            if (_auxRoiKind == AuxRoiEditKind.CircleFind && _auxCircleMaxR > 0)
            {
                double cx = (_auxCol1 + _auxCol2) / 2.0;
                double cy = (_auxRow1 + _auxRow2) / 2.0;
                double dx = imgPt.X - cx;
                double dy = imgPt.Y - cy;
                if (dx * dx + dy * dy <= _auxCircleMaxR * _auxCircleMaxR)
                    return false;
            }
            return true;
        }

        private void HandleAuxMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Point screen = e.GetPosition(this);
            Point img = ScreenToImage(screen);

            bool isMaxRing;
            if (TryHitAuxCircleRing(screen, out isMaxRing))
            {
                _auxDragKind = isMaxRing ? AuxDragKind.CircleMax : AuxDragKind.CircleMin;
                _auxDragHandle = -1;
                Cursor = Cursors.Cross;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            int h = HitAuxHandle(screen);
            if (h >= 0)
            {
                _auxDragKind = AuxDragKind.Resize;
                _auxDragHandle = h;
                _auxDragDownImg = img;
                _auxOrigR1 = _auxRow1; _auxOrigC1 = _auxCol1;
                _auxOrigR2 = _auxRow2; _auxOrigC2 = _auxCol2;
                Cursor = CursorForHandle(h);
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (CanMoveAuxRectAt(img))
            {
                _auxDragKind = AuxDragKind.Move;
                _auxDragHandle = -1;
                _auxDragDownImg = img;
                _auxOrigR1 = _auxRow1; _auxOrigC1 = _auxCol1;
                _auxOrigR2 = _auxRow2; _auxOrigC2 = _auxCol2;
                Cursor = Cursors.SizeAll;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (InsideAuxRect(img))
            {
                e.Handled = true;
                return;
            }

            if (_auxRoiKind == AuxRoiEditKind.CircleFind
                || _auxRoiKind == AuxRoiEditKind.PlaneRect
                || _auxRoiKind == AuxRoiEditKind.AtomicWindow)
            {
                var outsideAt = RoiClickedOutsideAt;
                if (outsideAt != null) outsideAt(img.Y, img.X);
            }
            e.Handled = true;
        }

        private bool HandleAuxMouseMove(MouseEventArgs e, Point screen)
        {
            Point img = ScreenToImage(screen);

            if (_auxDragKind != AuxDragKind.None && e.LeftButton == MouseButtonState.Pressed)
            {
                if (_auxDragKind == AuxDragKind.CircleMin || _auxDragKind == AuxDragKind.CircleMax)
                {
                    double cx = (_auxCol1 + _auxCol2) / 2.0;
                    double cy = (_auxRow1 + _auxRow2) / 2.0;
                    double r = Math.Sqrt((img.X - cx) * (img.X - cx) + (img.Y - cy) * (img.Y - cy));
                    if (_auxDragKind == AuxDragKind.CircleMax)
                        _auxCircleMaxR = Math.Max(_auxCircleMinR + 1.0, r);
                    else
                        _auxCircleMinR = Math.Max(0.5, Math.Min(r, _auxCircleMaxR - 1.0));

                    _selectionLayer.Invalidate();
                    InvalidateVisual();

                    var rc = AuxCircleRadiusChanged;
                    if (rc != null) rc(_auxCircleMinR, _auxCircleMaxR);
                }
                else if (_auxDragKind == AuxDragKind.Move)
                {
                    double dR = img.Y - _auxDragDownImg.Y;
                    double dC = img.X - _auxDragDownImg.X;
                    _auxRow1 = _auxOrigR1 + dR;
                    _auxRow2 = _auxOrigR2 + dR;
                    _auxCol1 = _auxOrigC1 + dC;
                    _auxCol2 = _auxOrigC2 + dC;

                    _selectionLayer.Invalidate();
                    InvalidateVisual();
                    RaiseAuxRectChanged();
                }
                else if (_auxDragKind == AuxDragKind.Resize)
                {
                    double r1 = _auxOrigR1, r2 = _auxOrigR2, c1 = _auxOrigC1, c2 = _auxOrigC2;
                    switch (_auxDragHandle)
                    {
                        case 0: r1 = img.Y; c1 = img.X; break;
                        case 1: r1 = img.Y; break;
                        case 2: r1 = img.Y; c2 = img.X; break;
                        case 3: c2 = img.X; break;
                        case 4: r2 = img.Y; c2 = img.X; break;
                        case 5: r2 = img.Y; break;
                        case 6: r2 = img.Y; c1 = img.X; break;
                        case 7: c1 = img.X; break;
                    }
                    const double minSpan = 2.0;
                    if (Math.Abs(r2 - r1) >= minSpan && Math.Abs(c2 - c1) >= minSpan)
                    {
                        _auxRow1 = Math.Min(r1, r2);
                        _auxRow2 = Math.Max(r1, r2);
                        _auxCol1 = Math.Min(c1, c2);
                        _auxCol2 = Math.Max(c1, c2);
                        _selectionLayer.Invalidate();
                        InvalidateVisual();
                        RaiseAuxRectChanged();
                    }
                }

                var hm = MousePositionChanged;
                if (hm != null) hm(img.Y, img.X);
                e.Handled = true;
                return true;
            }

            if (!_isPanning)
            {
                bool isMax;
                if (TryHitAuxCircleRing(screen, out isMax))
                    Cursor = Cursors.Cross;
                else
                {
                    int hh = HitAuxHandle(screen);
                    Cursor = hh >= 0 ? CursorForHandle(hh)
                           : (CanMoveAuxRectAt(img) ? Cursors.SizeAll : Cursors.Arrow);
                }
            }

            return false;
        }

        private bool HandleAuxMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (_auxDragKind == AuxDragKind.None) return false;

            AuxDragKind prev = _auxDragKind;
            _auxDragKind = AuxDragKind.None;
            _auxDragHandle = -1;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            if (IsMouseCaptured) ReleaseMouseCapture();
            _selectionLayer.Invalidate();
            InvalidateVisual();

            if (prev == AuxDragKind.CircleMin || prev == AuxDragKind.CircleMax)
            {
                var rc = AuxCircleRadiusChanged;
                if (rc != null) rc(_auxCircleMinR, _auxCircleMaxR);
            }
            else
            {
                RaiseAuxRectChanged();
            }

            e.Handled = true;
            return true;
        }

        private void RaiseAuxRectChanged()
        {
            double u, v, rw, rh;
            ComputeAuxNormalized(out u, out v, out rw, out rh);
            var cb = AuxRoiRectChanged;
            if (cb != null) cb(u, v, rw, rh);
        }

        private Action<OverlayDrawContext> _drawBlobPreview;

        public void UpdateAuxBlobPreview(double row, double col, double width, double height, double angleDeg)
        {
            _drawBlobPreview = ctx =>
            {
                ctx.SetDraw("margin");
                ctx.SetLineWidth(2);
                ctx.SetColor("#FF00E5FF");
                ctx.DispRectangle2(row, col, angleDeg * Math.PI / 180, width / 2, height / 2);
            };
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void ClearAuxBlobPreview()
        {
            if (_drawBlobPreview == null) return;
            _drawBlobPreview = null;
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        internal void DrawAuxRoiEditor(OverlayDrawContext ctx)
        {
            if (ctx == null) return;
            _drawBlobPreview?.Invoke(ctx);
            if (!IsAuxRoiEditMode) return;
            if (_auxRow2 - _auxRow1 <= 0 || _auxCol2 - _auxCol1 <= 0) return;

            double u, v, rw, rh;
            ComputeAuxNormalized(out u, out v, out rw, out rh);

            if (_auxPeerRects.Count > 0)
            {
                ctx.SetDraw("margin");
                ctx.SetLineWidth(1.2);
                ctx.SetLineStyle(new double[] { 4, 3 });
                ctx.SetColor(AuxPeerBoxColor);
                for (int i = 0; i < _auxPeerRects.Count; i++)
                {
                    Rect pr = _auxPeerRects[i];
                    if (pr.Width <= 0 || pr.Height <= 0) continue;
                    double pcx = pr.X + pr.Width / 2.0 + u * pr.Width;
                    double pcy = pr.Y + pr.Height / 2.0 + v * pr.Height;
                    double pw = Math.Max(1.0, rw * pr.Width);
                    double ph = Math.Max(1.0, rh * pr.Height);
                    ctx.DispRectangle1(pcy - ph / 2.0, pcx - pw / 2.0, pcy + ph / 2.0, pcx + pw / 2.0);
                }
            }

            ctx.SetDraw("margin");
            ctx.SetLineWidth(2.0);
            ctx.SetLineStyle(null);
            ctx.SetColor(_auxRoiKind == AuxRoiEditKind.AtomicWindow ? "#FF38BDF8" : AuxBoxColor);
            ctx.DispRectangle1(_auxRow1, _auxCol1, _auxRow2, _auxCol2);

            if (_auxRoiKind == AuxRoiEditKind.CircleFind && _auxCircleMaxR > 0.5)
            {
                double cx = (_auxCol1 + _auxCol2) / 2.0;
                double cy = (_auxRow1 + _auxRow2) / 2.0;

                ctx.SetDraw("margin");
                ctx.SetColor(AuxRingColor);
                ctx.SetLineWidth(1.8);
                ctx.SetLineStyle(new double[] { 5, 4 });
                ctx.DispCircle(cy, cx, _auxCircleMaxR);

                if (_auxCircleMinR > 0.5)
                {
                    ctx.SetLineWidth(1.2);
                    ctx.SetLineStyle(null);
                    ctx.DispCircle(cy, cx, _auxCircleMinR);
                }

                if (_auxFittedCircleOk && _auxFittedCircleR > 0.5)
                {
                    ctx.SetColor("#FF22C55E");
                    ctx.SetLineWidth(2.0);
                    ctx.SetLineStyle(null);
                    ctx.DispCircle(_auxFittedCircleRow, _auxFittedCircleCol, _auxFittedCircleR);
                    ctx.DispCross(_auxFittedCircleRow, _auxFittedCircleCol, 6.0 / ctx.Scale, 0);
                }
            }

            ctx.SetLineStyle(null);
            ctx.SetDraw("margin");
        }

    }
}
