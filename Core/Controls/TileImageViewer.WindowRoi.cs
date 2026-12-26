using System;
using System.Windows;
using System.Windows.Input;
using SmartAOI.Core.Inspection;

namespace SmartAOI.Core.Controls
{

    public partial class TileImageViewer
    {

        private const string WinRoiColor = "#FF38BDF8";
        private const string WinRoiHandleFill = "#FFFFFFFF";

        private bool _isWinRoiEditing;
        private RoiShapeKind _winRoiShape = RoiShapeKind.Rect;
        private double _winRefRow, _winRefCol, _winRefW, _winRefH;

        private double _winCx, _winCy, _winHw, _winHh;
        private double _winAngleDeg;
        private double _winInnerRatio = 0.5;

        private enum WinRoiDragKind { None, Move, ResizeRect, RotateRect, ResizeOuterCircle, ResizeInnerCircle }
        private WinRoiDragKind _winDragKind = WinRoiDragKind.None;
        private int _winDragHandle = -1;
        private Point _winDragDownImg;
        private double _winOrigCx, _winOrigCy, _winOrigHw, _winOrigHh, _winOrigAngleDeg;

        public bool IsWindowRoiEditMode => _isWinRoiEditing;

        public event Action<double, double, double, double, double, double> WindowRoiChanging;

        public event Action<double, double, double, double, double, double> WindowRoiCommitted;

        public event Action WindowRoiEditCancelled;

        public event Action WindowRoiModeChanged;

        public void BeginWindowRoiEdit(
            RoiShapeKind shape,
            double refRow, double refCol, double refW, double refH,
            double u, double v, double rw, double rh,
            double angleDeg = 0.0, double innerRatio = 0.5)
        {
            if (shape == RoiShapeKind.None || refW <= 0.5 || refH <= 0.5)
            {
                EndWindowRoiEdit();
                return;
            }

            if (IsAuxRoiEditMode) EndAuxRoiEdit();
            if (_measureMode) IsInMeasureMode = false;
            if (_roiPickMode) IsRoiPickMode = false;
            if (IsRoiAdjustable || _roiHasRect)
            {
                EndRoiEdit();
                ClearRoi();
            }
            CancelBoxSelect();

            _winRefRow = refRow;
            _winRefCol = refCol;
            _winRefW = refW;
            _winRefH = refH;
            _winRoiShape = shape;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            _isWinRoiEditing = true;

            ApplyNormalizedToWinRoi(u, v, rw, rh, angleDeg, innerRatio);
            _selectionLayer.Invalidate();
            InvalidateVisual();

            var mc = WindowRoiModeChanged;
            if (mc != null) mc();
        }

        public void UpdateWindowRoi(
            RoiShapeKind shape,
            double u, double v, double rw, double rh,
            double angleDeg, double innerRatio)
        {
            if (!_isWinRoiEditing) return;
            if (shape == RoiShapeKind.None)
            {
                EndWindowRoiEdit();
                return;
            }
            _winRoiShape = shape;
            ApplyNormalizedToWinRoi(u, v, rw, rh, angleDeg, innerRatio);
            _selectionLayer.Invalidate();
            InvalidateVisual();
        }

        public void EndWindowRoiEdit()
        {
            if (!_isWinRoiEditing) return;
            _isWinRoiEditing = false;
            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            if (IsMouseCaptured) ReleaseMouseCapture();
            Cursor = null;
            _selectionLayer.Invalidate();
            InvalidateVisual();

            var mc = WindowRoiModeChanged;
            if (mc != null) mc();
        }

        private void ApplyNormalizedToWinRoi(double u, double v, double rw, double rh, double angleDeg, double innerRatio)
        {
            _winCx = _winRefCol + u * _winRefW;
            _winCy = _winRefRow + v * _winRefH;
            _winHw = Math.Max(2.0, Math.Abs(rw) * _winRefW / 2.0);
            _winHh = Math.Max(2.0, Math.Abs(rh) * _winRefH / 2.0);
            _winAngleDeg = NormalizeWinAngle(angleDeg);
            _winInnerRatio = Math.Max(0.08, Math.Min(0.95, innerRatio));
        }

        private void ComputeWinRoiNormalized(out double u, out double v, out double rw, out double rh, out double angleDeg, out double innerRatio)
        {
            u = _winRefW > 0.5 ? (_winCx - _winRefCol) / _winRefW : 0.0;
            v = _winRefH > 0.5 ? (_winCy - _winRefRow) / _winRefH : 0.0;
            rw = _winRefW > 0.5 ? (_winHw * 2.0) / _winRefW : 0.8;
            rh = _winRefH > 0.5 ? (_winHh * 2.0) / _winRefH : 0.8;
            angleDeg = NormalizeWinAngle(_winAngleDeg);
            innerRatio = Math.Max(0.08, Math.Min(0.95, _winInnerRatio));
        }

        private static double NormalizeWinAngle(double deg)
        {
            double a = deg % 360.0;
            if (a > 180.0) a -= 360.0;
            if (a <= -180.0) a += 360.0;
            return a;
        }

        private double GetWinOuterRadius()
        {
            return Math.Max(2.0, Math.Min(_winHw, _winHh));
        }

        private void ImgToWinLocal(Point img, double cx, double cy, double angleDeg, out double lx, out double ly)
        {
            double rad = angleDeg * Math.PI / 180.0;
            double cos = Math.Cos(rad), sin = Math.Sin(rad);
            double dx = img.X - cx;
            double dy = img.Y - cy;
            lx = dx * cos + dy * sin;
            ly = -dx * sin + dy * cos;
        }

        private Point WinLocalToImg(double lx, double ly, double cx, double cy, double angleDeg)
        {
            double rad = angleDeg * Math.PI / 180.0;
            double cos = Math.Cos(rad), sin = Math.Sin(rad);
            return new Point(
                cx + lx * cos - ly * sin,
                cy + lx * sin + ly * cos);
        }

        private Point GetRectRotateHandleImg()
        {
            double armImg = 18.0 / Math.Max(0.05, Scale);
            return WinLocalToImg(0, -_winHh - armImg, _winCx, _winCy, _winAngleDeg);
        }

        private bool HitRectRotateHandle(Point screenPt)
        {
            if (_winRoiShape != RoiShapeKind.Rect) return false;
            Point hScreen = ImageToScreen(GetRectRotateHandleImg());
            double dx = screenPt.X - hScreen.X;
            double dy = screenPt.Y - hScreen.Y;
            return dx * dx + dy * dy <= 9.0 * 9.0;
        }

        private int HitRotatedRectHandle(Point screenPt)
        {
            if (_winRoiShape != RoiShapeKind.Rect) return -1;
            double scale = Math.Max(0.05, Scale);
            Point img = ScreenToImage(screenPt);
            double lx, ly;
            ImgToWinLocal(img, _winCx, _winCy, _winAngleDeg, out lx, out ly);

            double tol = 7.0 / scale;
            bool nearL = Math.Abs(lx + _winHw) <= tol;
            bool nearR = Math.Abs(lx - _winHw) <= tol;
            bool nearT = Math.Abs(ly + _winHh) <= tol;
            bool nearB = Math.Abs(ly - _winHh) <= tol;
            bool inX = lx >= -_winHw - tol && lx <= _winHw + tol;
            bool inY = ly >= -_winHh - tol && ly <= _winHh + tol;

            if (nearT && nearL) return 0;
            if (nearT && nearR) return 2;
            if (nearB && nearR) return 4;
            if (nearB && nearL) return 6;
            if (nearT && inX) return 1;
            if (nearR && inY) return 3;
            if (nearB && inX) return 5;
            if (nearL && inY) return 7;
            return -1;
        }

        private bool InsideWinRoi(Point img)
        {
            if (_winRoiShape == RoiShapeKind.Rect)
            {
                double lx, ly;
                ImgToWinLocal(img, _winCx, _winCy, _winAngleDeg, out lx, out ly);
                return Math.Abs(lx) <= _winHw && Math.Abs(ly) <= _winHh;
            }

            double dx = img.X - _winCx;
            double dy = img.Y - _winCy;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            return dist <= GetWinOuterRadius();
        }

        private bool TryHitWinCircleRing(Point screenPt, out bool isOuter)
        {
            isOuter = true;
            if (_winRoiShape != RoiShapeKind.Circle && _winRoiShape != RoiShapeKind.Annulus)
                return false;

            Point centerScr = ImageToScreen(new Point(_winCx, _winCy));
            double dScr = Math.Sqrt(
                (screenPt.X - centerScr.X) * (screenPt.X - centerScr.X) +
                (screenPt.Y - centerScr.Y) * (screenPt.Y - centerScr.Y));

            double scale = Math.Max(1e-6, Scale);
            double outerR = GetWinOuterRadius();
            double outerScr = outerR * scale;
            const double tol = 8.0;

            if (Math.Abs(dScr - outerScr) <= tol)
            {
                isOuter = true;
                return true;
            }
            if (_winRoiShape == RoiShapeKind.Annulus)
            {
                double innerScr = outerR * _winInnerRatio * scale;
                if (innerScr > 1.0 && Math.Abs(dScr - innerScr) <= tol)
                {
                    isOuter = false;
                    return true;
                }
            }
            return false;
        }

        private void HandleWinRoiMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Point screen = e.GetPosition(this);
            Point img = ScreenToImage(screen);

            if (_winRoiShape == RoiShapeKind.Rect && HitRectRotateHandle(screen))
            {
                _winDragKind = WinRoiDragKind.RotateRect;
                _winDragHandle = -1;
                _winDragDownImg = img;
                _winOrigCx = _winCx; _winOrigCy = _winCy;
                _winOrigHw = _winHw; _winOrigHh = _winHh;
                _winOrigAngleDeg = _winAngleDeg;
                Cursor = Cursors.Hand;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            bool isOuter;
            if (TryHitWinCircleRing(screen, out isOuter))
            {
                _winDragKind = isOuter ? WinRoiDragKind.ResizeOuterCircle : WinRoiDragKind.ResizeInnerCircle;
                _winDragHandle = -1;
                _winDragDownImg = img;
                Cursor = Cursors.Cross;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (_winRoiShape == RoiShapeKind.Rect)
            {
                int h = HitRotatedRectHandle(screen);
                if (h >= 0)
                {
                    _winDragKind = WinRoiDragKind.ResizeRect;
                    _winDragHandle = h;
                    _winDragDownImg = img;
                    _winOrigCx = _winCx; _winOrigCy = _winCy;
                    _winOrigHw = _winHw; _winOrigHh = _winHh;
                    _winOrigAngleDeg = _winAngleDeg;
                    Cursor = CursorForHandle(h);
                    CaptureMouse();
                    e.Handled = true;
                    return;
                }
            }

            if (InsideWinRoi(img))
            {
                _winDragKind = WinRoiDragKind.Move;
                _winDragHandle = -1;
                _winDragDownImg = img;
                _winOrigCx = _winCx; _winOrigCy = _winCy;
                _winOrigHw = _winHw; _winOrigHh = _winHh;
                _winOrigAngleDeg = _winAngleDeg;
                Cursor = Cursors.SizeAll;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            var outsideAt = RoiClickedOutsideAt;
            if (outsideAt != null) outsideAt(img.Y, img.X);
            e.Handled = true;
        }

        private bool HandleWinRoiMouseMove(MouseEventArgs e, Point screen)
        {
            Point img = ScreenToImage(screen);

            if (_winDragKind != WinRoiDragKind.None && e.LeftButton == MouseButtonState.Pressed)
            {
                switch (_winDragKind)
                {
                    case WinRoiDragKind.Move:
                        _winCx = _winOrigCx + (img.X - _winDragDownImg.X);
                        _winCy = _winOrigCy + (img.Y - _winDragDownImg.Y);
                        break;

                    case WinRoiDragKind.RotateRect:
                        {
                            double dx = img.X - _winCx;
                            double dy = img.Y - _winCy;
                            if (dx * dx + dy * dy > 1.0)
                            {
                                double ang = Math.Atan2(dx, -dy) * 180.0 / Math.PI;
                                if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                                    ang = Math.Round(ang / 15.0) * 15.0;
                                _winAngleDeg = NormalizeWinAngle(ang);
                            }
                            break;
                        }

                    case WinRoiDragKind.ResizeRect:
                        {
                            double lx, ly;
                            ImgToWinLocal(img, _winOrigCx, _winOrigCy, _winOrigAngleDeg, out lx, out ly);
                            double minX = -_winOrigHw, maxX = _winOrigHw;
                            double minY = -_winOrigHh, maxY = _winOrigHh;

                            switch (_winDragHandle)
                            {
                                case 0: minY = ly; minX = lx; break;
                                case 1: minY = ly; break;
                                case 2: minY = ly; maxX = lx; break;
                                case 3: maxX = lx; break;
                                case 4: maxY = ly; maxX = lx; break;
                                case 5: maxY = ly; break;
                                case 6: maxY = ly; minX = lx; break;
                                case 7: minX = lx; break;
                            }

                            const double minSpan = 2.0;
                            if (Math.Abs(maxX - minX) >= minSpan && Math.Abs(maxY - minY) >= minSpan)
                            {
                                double nMinX = Math.Min(minX, maxX), nMaxX = Math.Max(minX, maxX);
                                double nMinY = Math.Min(minY, maxY), nMaxY = Math.Max(minY, maxY);
                                double midX = (nMinX + nMaxX) / 2.0;
                                double midY = (nMinY + nMaxY) / 2.0;
                                Point newCenter = WinLocalToImg(midX, midY, _winOrigCx, _winOrigCy, _winOrigAngleDeg);
                                _winCx = newCenter.X;
                                _winCy = newCenter.Y;
                                _winHw = (nMaxX - nMinX) / 2.0;
                                _winHh = (nMaxY - nMinY) / 2.0;
                            }
                            break;
                        }

                    case WinRoiDragKind.ResizeOuterCircle:
                        {
                            double dx = img.X - _winCx;
                            double dy = img.Y - _winCy;
                            double r = Math.Max(2.0, Math.Sqrt(dx * dx + dy * dy));
                            _winHw = r;
                            _winHh = r;
                            break;
                        }

                    case WinRoiDragKind.ResizeInnerCircle:
                        {
                            double dx = img.X - _winCx;
                            double dy = img.Y - _winCy;
                            double r = Math.Sqrt(dx * dx + dy * dy);
                            double outerR = GetWinOuterRadius();
                            if (outerR > 1.0)
                                _winInnerRatio = Math.Max(0.08, Math.Min(0.95, r / outerR));
                            break;
                        }
                }

                _selectionLayer.Invalidate();
                InvalidateVisual();
                RaiseWinRoiChanging();

                var hm = MousePositionChanged;
                if (hm != null) hm(img.Y, img.X);
                e.Handled = true;
                return true;
            }

            if (!_isPanning)
            {
                bool isOuter;
                if (_winRoiShape == RoiShapeKind.Rect && HitRectRotateHandle(screen))
                    Cursor = Cursors.Hand;
                else if (TryHitWinCircleRing(screen, out isOuter))
                    Cursor = Cursors.Cross;
                else if (_winRoiShape == RoiShapeKind.Rect)
                {
                    int hh = HitRotatedRectHandle(screen);
                    Cursor = hh >= 0 ? CursorForHandle(hh)
                           : (InsideWinRoi(img) ? Cursors.SizeAll : Cursors.Arrow);
                }
                else
                {
                    Cursor = InsideWinRoi(img) ? Cursors.SizeAll : Cursors.Arrow;
                }
            }

            return false;
        }

        private bool HandleWinRoiMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (_winDragKind == WinRoiDragKind.None) return false;

            _winDragKind = WinRoiDragKind.None;
            _winDragHandle = -1;
            if (IsMouseCaptured) ReleaseMouseCapture();
            _selectionLayer.Invalidate();
            InvalidateVisual();

            RaiseWinRoiCommitted();
            e.Handled = true;
            return true;
        }

        private void RaiseWinRoiChanging()
        {
            double u, v, rw, rh, ang, ir;
            ComputeWinRoiNormalized(out u, out v, out rw, out rh, out ang, out ir);
            var cb = WindowRoiChanging;
            if (cb != null) cb(u, v, rw, rh, ang, ir);
        }

        private void RaiseWinRoiCommitted()
        {
            double u, v, rw, rh, ang, ir;
            ComputeWinRoiNormalized(out u, out v, out rw, out rh, out ang, out ir);
            var cb = WindowRoiCommitted;
            if (cb != null) cb(u, v, rw, rh, ang, ir);
        }

        internal void DrawWindowRoiEditor(OverlayDrawContext ctx)
        {
            if (ctx == null || !_isWinRoiEditing || _winRoiShape == RoiShapeKind.None) return;

            double scale = Math.Max(0.05, ctx.Scale);
            ctx.SetDraw("margin");
            ctx.SetLineWidth(2.0);
            ctx.SetLineStyle(null);
            ctx.SetColor(WinRoiColor);

            switch (_winRoiShape)
            {
                case RoiShapeKind.Rect:
                    {
                        double rad = _winAngleDeg * Math.PI / 180.0;
                        ctx.DispRectangle2(_winCy, _winCx, rad, _winHw, _winHh);

                        Point topMid = WinLocalToImg(0, -_winHh, _winCx, _winCy, _winAngleDeg);
                        Point rotPt = GetRectRotateHandleImg();
                        ctx.SetLineWidth(1.4);
                        ctx.DispLine(topMid.Y, topMid.X, rotPt.Y, rotPt.X);

                        double knobR = 4.5 / scale;
                        ctx.SetDraw("fill");
                        ctx.SetColor(WinRoiHandleFill);
                        ctx.DispCircle(rotPt.Y, rotPt.X, knobR);
                        ctx.SetDraw("margin");
                        ctx.SetLineWidth(1.5);
                        ctx.SetColor(WinRoiColor);
                        ctx.DispCircle(rotPt.Y, rotPt.X, knobR);

                        ctx.SetLineWidth(1.2);
                        ctx.DispCross(_winCy, _winCx, 5.0 / scale, rad);
                        break;
                    }

                case RoiShapeKind.Circle:
                    {
                        double r = GetWinOuterRadius();
                        ctx.DispCircle(_winCy, _winCx, r);
                        ctx.SetLineWidth(1.2);
                        ctx.DispCross(_winCy, _winCx, 5.0 / scale, 0);
                        break;
                    }

                case RoiShapeKind.Annulus:
                    {
                        double outerR = GetWinOuterRadius();
                        double innerR = Math.Max(1.0, outerR * _winInnerRatio);
                        ctx.DispCircle(_winCy, _winCx, outerR);
                        ctx.SetLineWidth(1.6);
                        ctx.SetLineStyle(new double[] { 4, 3 });
                        ctx.DispCircle(_winCy, _winCx, innerR);
                        ctx.SetLineStyle(null);
                        ctx.SetLineWidth(1.2);
                        ctx.DispCross(_winCy, _winCx, 5.0 / scale, 0);
                        break;
                    }
            }

            ctx.SetLineStyle(null);
            ctx.SetDraw("margin");
        }

    }
}
