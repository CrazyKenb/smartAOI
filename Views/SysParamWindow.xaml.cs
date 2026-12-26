using SmartAOI.Core.Mock;
using SmartAOI.Core;
using SmartAOI.Core.Motion;
using SmartAOI.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{
    public partial class SysParamWindow : Window
    {
        private SysParamViewModel _viewModel;
        private IMotionController _motionIO;
        private LightSourceController _light;

        public SysParamWindow(string initialPage = null)
        {
            InitializeComponent();
            _viewModel = new SysParamViewModel();
            _motionIO = MockMotion.Instance;
            _light = LightSourceController.Instance;

            _motionIO.ErrorOccurred += _motionIO_ErrorOccurred;

            _viewModel.UpdateLinkTextAndButton(_motionIO.IsConnected);
            _viewModel.UpdateLightTextAndButton(_light.IsOpen);// 初始化光源状态

            DataContext = _viewModel;

            if (string.Equals(initialPage, "personal", StringComparison.OrdinalIgnoreCase))
                navPersonal.IsChecked = true;
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void BtnTestLink_Click(object sender, RoutedEventArgs e)
        {
            if (_motionIO.IsConnected)
            {
                await _motionIO.DisconnectAsync();
                _viewModel.UpdateLinkTextAndButton(false);
                return;
            }
            try
            {
                string portName = _viewModel.SelectedChannel;
                int factor = _viewModel.SelectedSpeedFactor;
                bool isConnected = await _motionIO.ConnectAsync(portName, factor);
                _viewModel.UpdateLinkTextAndButton(isConnected);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("S.M.ConnectError", ex.Message), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void BtnTestLight_Click(object sender, RoutedEventArgs e)
        {
            if (_light.IsOpen)
            {
                _light.Close();
                _viewModel.UpdateLightTextAndButton(false);
                return;
            }
            try
            {
                string portName = _viewModel.LightSourceChannel;
                int factor = _viewModel.LightSourceSpeedFactor;
                bool isConnected = _light.Open(portName, factor);
                _viewModel.UpdateLightTextAndButton(isConnected);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("S.M.ConnectError", ex.Message), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.Toggle();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            var viewModel = DataContext as SysParamViewModel;
            viewModel?.Save();
            MessageBox.Show(Loc.T("S.M.ParamsSaved"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void _motionIO_ErrorOccurred(string obj)
        {
            MessageBox.Show(Loc.F("S.M.ConnectError2", obj), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
        }

        protected override void OnClosed(EventArgs e)
        {

            if (_motionIO != null)
            {
                _motionIO.ErrorOccurred -= _motionIO_ErrorOccurred;
            }

            _viewModel?.Dispose();

            base.OnClosed(e);
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_viewModel.HasChanges())
            {
                var answer = MessageBox.Show(this, Loc.T("S.M.SaveParamsAsk"), Loc.T("S.Msg.Tip"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer == MessageBoxResult.Yes) _viewModel.Save();
                else _viewModel.Revert();
            }
            base.OnClosing(e);
        }

    }
}