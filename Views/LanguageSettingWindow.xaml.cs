using SmartAOI.Core.Mock;
using SmartAOI.Core.Localization;
using System;
using System.Windows;
using System.Windows.Controls;

namespace SmartAOI.Views
{

    public partial class LanguageSettingWindow : Window
    {

        private bool _suppressChecked;

        public LanguageSettingWindow()
        {
            InitializeComponent();
            BuildLanguageList();
        }

        private void BuildLanguageList()
        {
            _suppressChecked = true;
            try
            {
                LanguageList.Children.Clear();

                foreach (string code in Loc.SupportedLanguages)
                {
                    var rb = new RadioButton
                    {

                        Content = Loc.T("S.Lang." + code),
                        Tag = code,
                        GroupName = "UiLanguage",
                        Style = (Style)FindResource("LangRadioStyle"),
                        IsChecked = string.Equals(code, Loc.Current, StringComparison.OrdinalIgnoreCase)
                    };
                    rb.Checked += Language_Checked;
                    LanguageList.Children.Add(rb);
                }
            }
            finally
            {
                _suppressChecked = false;
            }
        }

        private void Language_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressChecked) return;

            var rb = sender as RadioButton;
            string code = rb == null ? null : rb.Tag as string;
            if (string.IsNullOrEmpty(code)) return;
            if (string.Equals(code, Loc.Current, StringComparison.OrdinalIgnoreCase)) return;

            if (!Loc.Apply(code))
            {

                MessageBox.Show(this, Loc.T("S.Lang.ApplyFailed"), Loc.T("S.Msg.Tip"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                BuildLanguageList();
                return;
            }

            SysParam.Instance.Language = code;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
