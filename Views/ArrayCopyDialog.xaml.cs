using System;
using System.Globalization;
using System.Windows;
using SmartAOI.Core.Localization;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class ArrayCopyDialog : Window
    {
        public string PinType { get; private set; }
        public ArrayCopyMode CopyMode { get; private set; } = ArrayCopyMode.InBoard;
        public int SubBoardStep { get; private set; } = 1;
        public double PitchX { get; private set; }
        public double PitchY { get; private set; }
        public int Cols { get; private set; }
        public int Rows { get; private set; }
        public double AngleDeg { get; private set; }

        public ArrayCopyDialog(string pinType, string targetName, int roiCount, ArrayCopyMode initialMode = ArrayCopyMode.InBoard)
        {
            InitializeComponent();

            PinType = pinType;
            CopyMode = initialMode;
            txtTarget.Text = string.IsNullOrEmpty(targetName)
                ? Loc.F("S.PinArray.Target", pinType, roiCount)
                : Loc.F("S.PinArray.TargetOf", targetName, roiCount);

            txtPitchX.Text = "";
            txtPitchY.Text = "";
            txtCols.Text = "1";
            txtRows.Text = "1";
            txtAngle.Text = "0";

            if (initialMode == ArrayCopyMode.SubBoard) rbSubBoard.IsChecked = true;
            else if (initialMode == ArrayCopyMode.Panel) rbPanel.IsChecked = true;
            else rbInBoard.IsChecked = true;
            UpdateModeUi();
        }

        private void ModeRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (rbSubBoard?.IsChecked == true) CopyMode = ArrayCopyMode.SubBoard;
            else if (rbPanel?.IsChecked == true) CopyMode = ArrayCopyMode.Panel;
            else CopyMode = ArrayCopyMode.InBoard;
            UpdateModeUi();
        }

        private void UpdateModeUi()
        {
            if (titleBar == null || chkAlternateSubBoard == null) return;
            string modeTitleKey = CopyMode == ArrayCopyMode.SubBoard ? "S.PinArray.ModeSubBoard"
                                : CopyMode == ArrayCopyMode.Panel ? "S.PinArray.ModePanel"
                                : "S.PinArray.ModeInBoard";
            titleBar.Title = $"{Loc.T("S.PinArray.Title")} · {Loc.T(modeTitleKey)}";
            this.Title = titleBar.Title;
            chkAlternateSubBoard.Visibility = CopyMode == ArrayCopyMode.SubBoard
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse((txtCols.Text ?? "").Trim(), out int cols) || cols < 1 || cols > 500)
            {
                Warn(Loc.T("S.PinArray.ErrCount"));
                return;
            }
            if (!int.TryParse((txtRows.Text ?? "").Trim(), out int rows) || rows < 1 || rows > 500)
            {
                Warn(Loc.T("S.PinArray.ErrCount"));
                return;
            }

            if (!TryPitch(txtPitchX.Text, cols == 1, out double px))
            {
                Warn(Loc.T("S.PinArray.ErrPitch"));
                return;
            }
            if (!TryPitch(txtPitchY.Text, rows == 1, out double py))
            {
                Warn(Loc.T("S.PinArray.ErrPitch"));
                return;
            }
            if (!TryNum(txtAngle.Text, out double ang))
            {
                Warn(Loc.T("S.PinArray.ErrAngle"));
                return;
            }

            PitchX = px;
            PitchY = py;
            Cols = cols;
            Rows = rows;
            AngleDeg = ang;
            SubBoardStep = (CopyMode == ArrayCopyMode.SubBoard && chkAlternateSubBoard.IsChecked == true) ? 2 : 1;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private static bool TryPitch(string text, bool allowZeroOrEmpty, out double value)
        {
            value = 0;
            string t = (text ?? "").Trim();
            if (t.Length == 0) return allowZeroOrEmpty;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
            return allowZeroOrEmpty || value != 0;
        }

        private static bool TryNum(string text, out double value)
        {
            value = 0;
            string t = (text ?? "").Trim();
            return t.Length > 0 && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private void Warn(string message) =>
            MessageBox.Show(this, message, Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
