using System.Windows;

namespace SmartAOI.Views
{

    public partial class RelocateWarnDialog : Window
    {

        private static RelocateWarnDialog _open;

        public RelocateWarnDialog(string body)
        {
            InitializeComponent();
            txtBody.Text = body ?? "";
        }

        public static void ShowOnce(string body)
        {
            var app = Application.Current;
            if (app == null) return;
            app.Dispatcher.Invoke(() =>
            {
                if (_open != null)
                {
                    _open.txtBody.Text = body ?? "";
                    return;
                }
                var dlg = new RelocateWarnDialog(body);
                _open = dlg;
                dlg.Closed += (s, e) => { _open = null; };
                dlg.ShowDialog();
            });
        }

        public static void ForceClose()
        {
            var dlg = _open;
            if (dlg == null) return;
            try
            {
                if (!dlg.Dispatcher.CheckAccess()) dlg.Dispatcher.Invoke(() => { try { dlg.Close(); } catch { } });
                else { try { dlg.Close(); } catch { } }
            }
            catch { /* 关闭期窗口已销毁：忽略 */ }
        }

        private void OnOk(object sender, RoutedEventArgs e) => Close();
    }
}
