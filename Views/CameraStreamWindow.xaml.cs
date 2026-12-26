using SmartAOI.Core.Mock;
using SmartAOI.Core.Motion;
using SmartAOI.Core.Utility;
using SmartAOI.ViewModels;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SmartAOI.Views
{
    public partial class CameraStreamWindow : Window
    {
        private enum AfRoiDragMode { None, DrawNew, Move, ResizeTL, ResizeTR, ResizeBL, ResizeBR }
        private Rect? _afNormalizedRoi;
        private bool _isDrawingAfRoi;
        private AfRoiDragMode _afDragMode = AfRoiDragMode.None;
        private Point _afDragStartPt;
        private Rect _afDragStartScreenRect;
        private async void BtnYPos_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Y", true); }
        private async void BtnYPos_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Y"); }

        private async void BtnYNeg_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Y", false); }
        private async void BtnYNeg_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Y"); }

        private async void BtnXNeg_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("X", false); }
        private async void BtnXNeg_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("X"); }

        private async void BtnXPos_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("X", true); }
        private async void BtnXPos_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("X"); }

        private async void BtnZNeg_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Z", false); }
        private async void BtnZNeg_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Z"); }

        private async void BtnZPos_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Z", true); }
        private async void BtnZPos_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Z"); }
        private void SetAfStatus(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                txtAfStatus.Text = "";
                txtAfStatus.Visibility = Visibility.Collapsed;
            }
            else
            {
                txtAfStatus.Text = text;
                txtAfStatus.Visibility = Visibility.Visible;
            }
        }

        private Rect GetImageDisplayRect()
        {
            if (StreamImage == null || AfRoiOverlay == null) return Rect.Empty;
            if (StreamImage.ActualWidth < 4 || StreamImage.ActualHeight < 4) return Rect.Empty;
            Point origin = StreamImage.TranslatePoint(new Point(0, 0), AfRoiOverlay);
            return new Rect(origin.X, origin.Y, StreamImage.ActualWidth, StreamImage.ActualHeight);
        }

        private void SetDrawMode(bool enabled)
        {
            _isDrawingAfRoi = enabled;
            AfRoiOverlay.Cursor = enabled ? Cursors.Cross : Cursors.Arrow;
            if (enabled)
            {
                btnDrawAfRoi.SetResourceReference(BackgroundProperty, "ThemeActive");
                btnDrawAfRoi.Foreground = Brushes.White;
            }
            else
            {
                btnDrawAfRoi.SetResourceReference(BackgroundProperty, "ThemeButton");
                btnDrawAfRoi.SetResourceReference(ForegroundProperty, "ThemeText");
            }
        }

        private void BtnDrawAfRoi_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoFocusing) return;
            SetDrawMode(!_isDrawingAfRoi);
        }

        private void BtnClearAfRoi_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoFocusing) return;
            SetDrawMode(false);
            _afNormalizedRoi = null;
            savedRoi = null;
            txtLiveSharpness.Text = "--";
            UpdateAfRoiVisual();
            UpdateAxisUi();
        }

        private void AfRoiOverlay_LayoutChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateAfRoiVisual();
        }

        private void UpdateAfRoiVisual()
        {
            if (AfRoiRect == null) return;
            Rect imgRect = GetImageDisplayRect();
            if (imgRect.IsEmpty || !_afNormalizedRoi.HasValue)
            {
                AfRoiRect.Visibility = Visibility.Collapsed;
                AfHandleTL.Visibility = AfHandleTR.Visibility = AfHandleBL.Visibility = AfHandleBR.Visibility = Visibility.Collapsed;
                return;
            }

            Rect r = ClampNormalized(_afNormalizedRoi.Value);
            double x = imgRect.X + r.X * imgRect.Width;
            double y = imgRect.Y + r.Y * imgRect.Height;
            double w = r.Width * imgRect.Width;
            double h = r.Height * imgRect.Height;

            Canvas.SetLeft(AfRoiRect, x);
            Canvas.SetTop(AfRoiRect, y);
            AfRoiRect.Width = Math.Max(4, w);
            AfRoiRect.Height = Math.Max(4, h);
            AfRoiRect.Visibility = Visibility.Visible;

            PlaceHandle(AfHandleTL, x, y);
            PlaceHandle(AfHandleTR, x + w, y);
            PlaceHandle(AfHandleBL, x, y + h);
            PlaceHandle(AfHandleBR, x + w, y + h);
        }

        private static void PlaceHandle(UIElement handle, double cx, double cy)
        {
            Canvas.SetLeft(handle, cx - 4);
            Canvas.SetTop(handle, cy - 4);
            handle.Visibility = Visibility.Visible;
        }

        private AfRoiDragMode HitTestAfRoi(Point pt, out Rect screenRect)
        {
            screenRect = Rect.Empty;
            Rect imgRect = GetImageDisplayRect();
            if (imgRect.IsEmpty || !_afNormalizedRoi.HasValue) return AfRoiDragMode.None;

            Rect r = ClampNormalized(_afNormalizedRoi.Value);
            screenRect = new Rect(
                imgRect.X + r.X * imgRect.Width,
                imgRect.Y + r.Y * imgRect.Height,
                r.Width * imgRect.Width,
                r.Height * imgRect.Height);

            const double hit = 10.0;
            if (Math.Abs(pt.X - screenRect.Left) <= hit && Math.Abs(pt.Y - screenRect.Top) <= hit) return AfRoiDragMode.ResizeTL;
            if (Math.Abs(pt.X - screenRect.Right) <= hit && Math.Abs(pt.Y - screenRect.Top) <= hit) return AfRoiDragMode.ResizeTR;
            if (Math.Abs(pt.X - screenRect.Left) <= hit && Math.Abs(pt.Y - screenRect.Bottom) <= hit) return AfRoiDragMode.ResizeBL;
            if (Math.Abs(pt.X - screenRect.Right) <= hit && Math.Abs(pt.Y - screenRect.Bottom) <= hit) return AfRoiDragMode.ResizeBR;
            if (screenRect.Contains(pt)) return AfRoiDragMode.Move;
            return AfRoiDragMode.None;
        }

        private void AfRoiOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_isAutoFocusing) return;
            Rect imgRect = GetImageDisplayRect();
            if (imgRect.IsEmpty) return;

            Point pt = e.GetPosition(AfRoiOverlay);
            if (_isDrawingAfRoi)
            {
                if (!imgRect.Contains(pt)) return;
                _afDragMode = AfRoiDragMode.DrawNew;
                _afDragStartPt = pt;
                _afDragStartScreenRect = new Rect(pt, new Size(0, 0));
                AfRoiOverlay.CaptureMouse();
                e.Handled = true;
                return;
            }

            Rect curRect;
            AfRoiDragMode mode = HitTestAfRoi(pt, out curRect);
            if (mode == AfRoiDragMode.None) return;

            _afDragMode = mode;
            _afDragStartPt = pt;
            _afDragStartScreenRect = curRect;
            AfRoiOverlay.CaptureMouse();
            e.Handled = true;
        }

        private void AfRoiOverlay_MouseMove(object sender, MouseEventArgs e)
        {
            Point pt = e.GetPosition(AfRoiOverlay);

            if (_afDragMode == AfRoiDragMode.None)
            {
                if (!_isDrawingAfRoi && !_isAutoFocusing)
                {
                    Rect _;
                    var hover = HitTestAfRoi(pt, out _);
                    AfRoiOverlay.Cursor = hover == AfRoiDragMode.Move ? Cursors.SizeAll
                        : (hover == AfRoiDragMode.ResizeTL || hover == AfRoiDragMode.ResizeBR) ? Cursors.SizeNWSE
                        : (hover == AfRoiDragMode.ResizeTR || hover == AfRoiDragMode.ResizeBL) ? Cursors.SizeNESW
                        : Cursors.Arrow;
                }
                return;
            }

            Rect imgRect = GetImageDisplayRect();
            if (imgRect.IsEmpty) return;

            double cx = ClampToRange(pt.X, imgRect.Left, imgRect.Right);
            double cy = ClampToRange(pt.Y, imgRect.Top, imgRect.Bottom);
            const double minPx = 12.0;

            double left = _afDragStartScreenRect.Left;
            double top = _afDragStartScreenRect.Top;
            double right = _afDragStartScreenRect.Right;
            double bottom = _afDragStartScreenRect.Bottom;

            switch (_afDragMode)
            {
                case AfRoiDragMode.DrawNew:
                    left = Math.Min(_afDragStartPt.X, cx);
                    right = Math.Max(_afDragStartPt.X, cx);
                    top = Math.Min(_afDragStartPt.Y, cy);
                    bottom = Math.Max(_afDragStartPt.Y, cy);
                    break;
                case AfRoiDragMode.Move:
                    double dx = cx - _afDragStartPt.X;
                    double dy = cy - _afDragStartPt.Y;
                    double w = right - left;
                    double h = bottom - top;
                    left = ClampToRange(left + dx, imgRect.Left, imgRect.Right - w);
                    top = ClampToRange(top + dy, imgRect.Top, imgRect.Bottom - h);
                    right = left + w;
                    bottom = top + h;
                    break;
                case AfRoiDragMode.ResizeTL:
                    left = Math.Min(cx, right - minPx);
                    top = Math.Min(cy, bottom - minPx);
                    break;
                case AfRoiDragMode.ResizeTR:
                    right = Math.Max(cx, left + minPx);
                    top = Math.Min(cy, bottom - minPx);
                    break;
                case AfRoiDragMode.ResizeBL:
                    left = Math.Min(cx, right - minPx);
                    bottom = Math.Max(cy, top + minPx);
                    break;
                case AfRoiDragMode.ResizeBR:
                    right = Math.Max(cx, left + minPx);
                    bottom = Math.Max(cy, top + minPx);
                    break;
            }

            if (right - left >= minPx && bottom - top >= minPx)
            {
                _afNormalizedRoi = ClampNormalized(new Rect(
                    (left - imgRect.Left) / imgRect.Width,
                    (top - imgRect.Top) / imgRect.Height,
                    (right - left) / imgRect.Width,
                    (bottom - top) / imgRect.Height));
                UpdateAfRoiVisual();
            }
            e.Handled = true;
        }

        private void AfRoiOverlay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_afDragMode == AfRoiDragMode.None) return;

            bool wasDrawing = _afDragMode == AfRoiDragMode.DrawNew;
            _afDragMode = AfRoiDragMode.None;
            if (AfRoiOverlay.IsMouseCaptured) AfRoiOverlay.ReleaseMouseCapture();

            if (wasDrawing) SetDrawMode(false);

            if (_afNormalizedRoi.HasValue)
                savedRoi = _afNormalizedRoi;

            UpdateAfRoiVisual();
            UpdateAxisUi();
            e.Handled = true;
        }


        private readonly MockMotion motion = MockMotion.Instance;
        private readonly LightSourceController light = LightSourceController.Instance;
        private static Rect? savedRoi;
        private bool _isAutoFocusing;
        private int samples;
        private static double ClampToRange(double value, double low, double high) => Math.Max(low,Math.Min(high,value));
        private static Rect ClampNormalized(Rect r) => Rect.Intersect(new Rect(0,0,1,1),r);

        public CameraStreamWindow()
        {
            InitializeComponent();
            _afNormalizedRoi = savedRoi;
            StreamImage.Source = FullImageManager.Board;
            HintText.Visibility = Visibility.Collapsed;
            StatusText.Text = "SmartAOI   •   PCB";
            LightLowerSlider.Value = light.Channels[0].On ? light.Channels[0].Brightness : 0;
            LightUpperSlider.Value = light.Channels[1].On ? light.Channels[1].Brightness : 0;
            ExposureSlider.Value = light.Exposure;
            motion.StateSnapshotUpdated += UpdatePosition;
            Loaded += async (s,e) =>
            {
                AxisSpeedSlider.Value = await motion.GetJogSpeed();
                UpdatePosition(motion.LastStateSnapshot);
                UpdateAfRoiVisual();
                UpdateAxisUi();
                UpdateLight();
            };
            Closed += (s,e) => { motion.StateSnapshotUpdated -= UpdatePosition; _ = motion.StopAsync(); };
            var apply = new Button { Content = "PCB   ←   Z", Padding = new Thickness(10,4,10,4) };
            apply.Click += (s,e) => ProjectManager.Instance.CurrentProject.BoardFocus = motion.LastStateSnapshot.Zmm;
            AfApplyPanel.Children.Add(apply);
        }

        private void UpdatePosition(PositionInfo state)
        {
            txtXPos.Text = state.Xmm.ToString("F2");
            txtYPos.Text = state.Ymm.ToString("F2");
            txtZPos.Text = state.Zmm.ToString("F2");
            txtLiveSharpness.Text = (100/(1+Math.Pow(state.Zmm-1.5,2))).ToString("F1");
            StreamImage.Effect = new System.Windows.Media.Effects.BlurEffect { Radius = Math.Min(8,Math.Abs(state.Zmm-1.5)*0.65) };
        }
        private void UpdateAxisUi() => btnAutoFocus.IsEnabled = motion.IsConnected && !_isAutoFocusing;
        private Task StartJogAsync(string axis, bool positive) => motion.JogAsync(axis,positive);
        private Task StopJogAsync(string axis) => motion.StopAsync(axis);
        private async void BtnHomeXyz_Click(object s, RoutedEventArgs e) => await motion.Home("XYZ");
        private async void BtnSyncSpeed_Click(object s, RoutedEventArgs e) => AxisSpeedSlider.Value = await motion.GetJogSpeed();
        private async void AxisSpeedSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e)
        {
            if (IsLoaded) await motion.SetSpeedJog(e.NewValue);
        }

        private void UpdateLight()
        {
            if (!IsLoaded) return;
            int lower = (int)LightLowerSlider.Value, upper = (int)LightUpperSlider.Value;
            light.SetAll(new LightChannelState(lower,lower>0),new LightChannelState(upper,upper>0));
            light.Exposure = ExposureSlider.Value;
            StreamImage.Opacity = ClampToRange((lower+upper)/350.0 * light.Exposure/8000,0.08,1);
            var project = ProjectManager.Instance.CurrentProject;
            project.LightOn1 = lower>0;
            project.LightOn2 = upper>0;
            project.LightChannel1 = lower;
            project.LightChannel2 = upper;
            project.CameraExposureTime = light.Exposure;
        }
        private void LightSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) => UpdateLight();
        private void ExposureSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) => UpdateLight();
        private void Exit_Click(object s, RoutedEventArgs e) => Close();
        private async void BtnAutoFocus_Click(object s, RoutedEventArgs e)
        {
            _isAutoFocusing = true;
            UpdateAxisUi();
            double z = motion.LastStateSnapshot.Zmm;
            double range = Math.Max(1,cmbAfRange.SelectedIndex+1);
            double best = ClampToRange(1.5,z-range,z+range);
            for (samples=0; samples<=40 && IsLoaded; samples++)
            {
                DrawCurve();
                await Task.Delay(20);
            }
            if (IsLoaded && await motion.MoveToAndWaitOK(z:best)) SetAfStatus($"Z = {best:F2} mm");
            _isAutoFocusing = false;
            UpdateAxisUi();
        }
        private void AfCurveCanvas_SizeChanged(object s, SizeChangedEventArgs e) => DrawCurve();
        private void DrawCurve()
        {
            if (AfCurveLine == null) return;
            var points = new PointCollection();
            for (int i=0; i<=Math.Min(40,samples); i++)
                points.Add(new Point(i*AfCurveCanvas.ActualWidth/40,AfCurveCanvas.ActualHeight*(0.95-0.88*Math.Exp(-Math.Pow((i-25)/8.0,2)))));
            AfCurveLine.Points = points;
            if (samples >= 25)
            {
                Canvas.SetLeft(AfPeakDot,points[25].X-3);
                Canvas.SetTop(AfPeakDot,points[25].Y-3);
                AfPeakDot.Visibility = Visibility.Visible;
            }
        }
    }
}
