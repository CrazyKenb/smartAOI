using SmartAOI.Core.Mock;
using SmartAOI.Core.Utility;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{

    public partial class LightControlWindow : Window, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private readonly LightSourceController _light = LightSourceController.Instance;
        private readonly EditProjectWindow _owner;

        private void RaisePropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private int _channelCount = 4;

        private double _exposureValue = 10000;
        public double ExposureValue
        {
            get => _exposureValue;
            set
            {
                _exposureValue = Math.Round(ClampExposure(value));
                RaisePropertyChanged();
                if (_owner != null) _owner.CameraExposureValue = _exposureValue;
                NotifyExposureChanged();
            }
        }
        private static double ClampExposure(double v) => v < 0 ? 0 : (v > 30000 ? 30000 : v);

        private void NotifyExposureChanged() => _light.Exposure = ExposureValue;
        private double _channel1;
        public double Channel1
        {
            get => _channel1;
            set { _channel1 = Math.Round(Clamp(value)); RaisePropertyChanged(); if (_owner != null) _owner.LightChannel1 = _channel1; NotifyLightChanged(); }
        }

        private double _channel2;
        public double Channel2
        {
            get => _channel2;
            set { _channel2 = Math.Round(Clamp(value)); RaisePropertyChanged(); if (_owner != null) _owner.LightChannel2 = _channel2; NotifyLightChanged(); }
        }

        private double _channel3;
        public double Channel3
        {
            get => _channel3;
            set { _channel3 = Math.Round(Clamp(value)); RaisePropertyChanged(); if (_owner != null) _owner.LightChannel3 = _channel3; NotifyLightChanged(); }
        }

        private double _channel4;
        public double Channel4
        {
            get => _channel4;
            set { _channel4 = Math.Round(Clamp(value)); RaisePropertyChanged(); if (_owner != null) _owner.LightChannel4 = _channel4; NotifyLightChanged(); }
        }

        private bool _lightOn1 = true;
        public bool LightOn1 { get => _lightOn1; set { _lightOn1 = value; RaisePropertyChanged(); if (_owner != null) _owner.LightOn1 = value; NotifyLightChanged(); } }

        private bool _lightOn2 = true;
        public bool LightOn2 { get => _lightOn2; set { _lightOn2 = value; RaisePropertyChanged(); if (_owner != null) _owner.LightOn2 = value; NotifyLightChanged(); } }

        private bool _lightOn3 = true;
        public bool LightOn3 { get => _lightOn3; set { _lightOn3 = value; RaisePropertyChanged(); if (_owner != null) _owner.LightOn3 = value; NotifyLightChanged(); } }

        private bool _lightOn4 = true;
        public bool LightOn4 { get => _lightOn4; set { _lightOn4 = value; RaisePropertyChanged(); if (_owner != null) _owner.LightOn4 = value; NotifyLightChanged(); } }

        private static double Clamp(double v) => v < 0 ? 0 : (v > 255 ? 255 : v);

        private static LightChannelState ToChannelState(double brightness, bool on)
            => new LightChannelState((int)System.Math.Round(brightness), on);

        public LightControlWindow(EditProjectWindow owner, double exposure, double ch1, double ch2, double ch3, double ch4,
            bool on1, bool on2, bool on3, bool on4)
        {
            InitializeComponent();
            _owner = owner;
            _exposureValue = ClampExposure(exposure);
            Channel1 = ch1;
            Channel2 = ch2;
            Channel3 = ch3;
            Channel4 = ch4;
            LightOn1 = on1;
            LightOn2 = on2;
            LightOn3 = on3;
            LightOn4 = on4;

            DataContext = this;

            string port = SysParam.Instance.LightSourceChannel;

            ApplyChannelCount(SysParam.Instance.LightSourceChannelCount);

            bool connected = _light.IsOpen
                ? string.Equals(_light.PortName, port, StringComparison.OrdinalIgnoreCase)
                : _light.Open(port, SysParam.Instance.LightSourceSpeedFactor);
            if (connected)
            {
                NotifyLightChanged();
            }
            else
            {
                MessageBox.Show(Loc.F("S.M.LightLinkFailed", port),
                    Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ApplyChannelCount(int count)
        {
            _channelCount = count == 2 ? 2 : 4;
            _light.SetChannelCount(_channelCount);
            ChRow3.Visibility = _channelCount >= 3 ? Visibility.Visible : Visibility.Collapsed;
            ChRow4.Visibility = _channelCount >= 4 ? Visibility.Visible : Visibility.Collapsed;
            NotifyLightChanged();
        }

        private void NotifyLightChanged()
        {
                var states = new LightChannelState[_channelCount];
                for (var i = 0; i < states.Length; i++)
                {
                    switch (i)
                    {
                        case 0: states[i] = ToChannelState(_channel1, _lightOn1); break;
                        case 1: states[i] = ToChannelState(_channel2, _lightOn2); break;
                        case 2: states[i] = ToChannelState(_channel3, _lightOn3); break;
                        case 3: states[i] = ToChannelState(_channel4, _lightOn4); break;
                    }
                }
            _light.SetAll(states);
        }
        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {

            Channel1 = Clamp(Channel1);
            Channel2 = Clamp(Channel2);
            Channel3 = Clamp(Channel3);
            Channel4 = Clamp(Channel4);
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.')
                {
                    e.Handled = true;
                    return;
                }
            }
        }
    }
}
