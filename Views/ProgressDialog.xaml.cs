using System.ComponentModel;
using System.Windows;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{
    public partial class ProgressDialog : Window
    {
        private bool _isCompleted;

        private readonly string _title;

        public ProgressDialog(string title = null)
        {
            _title = string.IsNullOrEmpty(title) ? Loc.T("S.Progress.LoadingImages") : title;
            InitializeComponent();
        }

        public void UpdateProgress(int current, int total)
        {
            int pct = total > 0 ? (int)((double)current / total * 100) : 0;
            progressBar.Value = pct;
            txtProgress.Text = $"{_title}... {current}/{total}";
        }

        public void SetDetail(string detail)
        {
            if (txtDetail == null) return;
            bool show = !string.IsNullOrEmpty(detail);
            txtDetail.Text = detail ?? "";
            txtDetail.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        public void MarkCompleted()
        {
            _isCompleted = true;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_isCompleted)
                e.Cancel = true;
            base.OnClosing(e);
        }
    }
}
