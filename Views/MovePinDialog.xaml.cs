using SmartAOI.Core.Mock;
using System.Globalization;
using System.Windows;
using SmartAOI.Core.Localization;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class MovePinDialog : Window
    {
        public double DeltaXMm { get; private set; }
        public double DeltaYMm { get; private set; }
        public PinMoveScope MoveScope { get; private set; } = PinMoveScope.Selected;

        public MovePinDialog(double initialDxMm, double initialDyMm, int selectedCount)
        {
            InitializeComponent();

            txtSummary.Text = Loc.F("S.PinMove.Summary", selectedCount);
            txtDx.Text = initialDxMm.ToString("F3", CultureInfo.InvariantCulture);
            txtDy.Text = initialDyMm.ToString("F3", CultureInfo.InvariantCulture);

            Loaded += (s, e) => { txtDx.Focus(); txtDx.SelectAll(); };
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!TryNum(txtDx.Text, out double dx) || !TryNum(txtDy.Text, out double dy))
            {
                txtError.Text = Loc.T("S.PinMove.ErrDelta");
                txtError.Visibility = Visibility.Visible;
                return;
            }

            DeltaXMm = dx;
            DeltaYMm = dy;
            MoveScope = rbAllWithMark.IsChecked == true ? PinMoveScope.AllPinsAndMarkOrigin
                      : rbAllPins.IsChecked == true ? PinMoveScope.AllPins
                      : rbSameMaterial.IsChecked == true ? PinMoveScope.SameMaterial
                      : PinMoveScope.Selected;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private static bool TryNum(string text, out double value)
        {
            value = 0;
            string t = (text ?? "").Trim();
            return t.Length > 0 && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
