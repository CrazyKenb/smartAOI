using SmartAOI.Core.Mock;
using SmartAOI.Core.Motion;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{
    public partial class EditProjectWindow : Window, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private void RaisePropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public double BoardWidth { get; set; }
        public double BoardHeight { get; set; }
        public double FovWidth { get; set; }
        public double FovHeight { get; set; }
        public double Overlap { get; set; }
        public int SubBoardCount { get; set; }

        public double BoardFocusValue { get; set; }
        private double _boardFocus;

        public double CameraExposureValue { get; set; }

        public double LightChannel1 { get; set; }
        public double LightChannel2 { get; set; }
        public double LightChannel3 { get; set; }
        public double LightChannel4 { get; set; }
        public bool LightOn1 { get; set; } = true;
        public bool LightOn2 { get; set; } = true;
        public bool LightOn3 { get; set; } = true;
        public bool LightOn4 { get; set; } = true;

        public string Remark { get; set; }

        public EditProjectWindow(double boardWidth, double boardHeight, double fovWidth, double fovHeight,
            double overlap, int subBoardCount,
            string remark = "",
            double boardFocus = 0, double cameraExposureTime = 0,
            double lightChannel1 = 128, double lightChannel2 = 128,
            double lightChannel3 = 128, double lightChannel4 = 128,
            bool lightOn1 = true, bool lightOn2 = true, bool lightOn3 = true, bool lightOn4 = true)
        {
            InitializeComponent();
            BoardWidth = boardWidth;
            BoardHeight = boardHeight;
            FovWidth = fovWidth;
            FovHeight = fovHeight;
            Overlap = overlap;
            SubBoardCount = subBoardCount;
            Remark = remark;
            _boardFocus = boardFocus;
            BoardFocusValue = boardFocus;
            CameraExposureValue = cameraExposureTime;
            LightChannel1 = lightChannel1;
            LightChannel2 = lightChannel2;
            LightChannel3 = lightChannel3;
            LightChannel4 = lightChannel4;
            LightOn1 = lightOn1;
            LightOn2 = lightOn2;
            LightOn3 = lightOn3;
            LightOn4 = lightOn4;

            DataContext = this;

            Loaded += (s, e) => UpdateFlowButton();

        }

        private void BtnToggleVisionFlow_Click(object sender, RoutedEventArgs e)
        {
            var model = Application.Current.MainWindow?.DataContext as ViewModels.MainViewModel;
            if (model == null)
            {
                MessageBox.Show(Loc.T("S.M.MainFlowUnavailable"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                if (model.IsVisionFlowReady)
                    model.UnloadVisionFlow();
                else
                    model.LoadVisionFlowFromCurrentProject();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("S.M.FlowOpFailed") + ex.Message, Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }

            UpdateFlowButton();
        }

        private void UpdateFlowButton()
        {
            var model = Application.Current.MainWindow?.DataContext as ViewModels.MainViewModel;
            bool loaded = model?.IsVisionFlowReady ?? false;
            btnToggleVisionFlow.Content = loaded ? Loc.T("S.EditProject.UnloadFlow") : Loc.T("S.EditProject.LoadFlow");
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnLightControl_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new LightControlWindow(
                this,
                CameraExposureValue,
                LightChannel1, LightChannel2, LightChannel3, LightChannel4,
                LightOn1, LightOn2, LightOn3, LightOn4)
            {
                Owner = this
            };
            dlg.Show();
        }

        private async void BtnMoveToFocus_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn && btn.DataContext is PinTypeParameter param)) return;
            if (!MockMotion.Instance.IsConnected)
            {
                MessageBox.Show(Loc.T("S.M.MotionNotConnected"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            btn.IsEnabled = false;
            try
            {
                bool ok = await MockMotion.Instance.MoveToAndWaitOK(z: param.Focus,
                    timeoutMs: (int)SysParam.Instance.Data.MoveZTimeout);
                MessageBox.Show(ok
                        ? Loc.F("S.EditProject.MovedToPinFocus", param.Label, param.Focus)
                        : Loc.F("S.EditProject.MoveToPinFocusFail", param.Label),
                    Loc.T("S.EditProject.MoveToTitle"), MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("S.M.MoveFailed", ex.Message), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btn.IsEnabled = true;
            }
        }

        private async void BtnMoveBoardFocus_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (!MockMotion.Instance.IsConnected)
            {
                MessageBox.Show(Loc.T("S.M.MotionNotConnected"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (btn != null) btn.IsEnabled = false;
            try
            {
                bool ok = await MockMotion.Instance.MoveToAndWaitOK(z: BoardFocusValue,
                    timeoutMs: (int)SysParam.Instance.Data.MoveZTimeout);
                MessageBox.Show(ok
                        ? Loc.F("S.EditProject.MoveToBoardFocusOk", BoardFocusValue)
                        : Loc.T("S.EditProject.MoveToBoardFocusFail"),
                    Loc.T("S.EditProject.MoveToTitle"), MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("S.M.MoveFailed", ex.Message), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }

    }
}
