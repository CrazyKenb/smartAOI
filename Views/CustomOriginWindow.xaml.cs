using System;
using System.Globalization;
using System.Windows;
using SmartAOI.Core.Localization;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class CustomOriginWindow : Window
    {

        public class PickRequest
        {

            public int Target;
        }

        public class Input
        {
            public bool Has1;
            public double X1, Y1, W1, H1;

            public double R1;

            public double OffX1, OffY1;
            public int Grid1 = -1;

            public bool Has2;
            public double X2, Y2, W2, H2, R2, OffX2, OffY2;
            public int Grid2 = -1;
        }

        public event Action<PickRequest> PickRequested;

        public event Action OkRequested;

        public event Action ClearRequested;

        public event Action EdgeAxisRequested;

        private double _r1, _offX1, _offY1;
        private int _grid1 = -1;
        private double _r2, _offX2, _offY2;
        private int _grid2 = -1;

        public CustomOriginWindow()
        {
            InitializeComponent();
        }

        public void LoadFromProject(ProjectData project)
        {
            if (project == null) return;

            var t1 = project.GetRelocateTemplate(MarkTemplate.RoleOrigin1);
            var t2 = project.GetRelocateTemplate(MarkTemplate.RoleOrigin2);

            if (project.HasCustomOrigin && project.OriginGridIndex >= 0)
            {
                SetText(txtX1, project.OriginMachineX);
                SetText(txtY1, project.OriginMachineY);
                _r1 = project.OriginRadiusMm;
                _grid1 = project.OriginGridIndex;
            }
            else if (t1 != null)
            {
                SetText(txtX1, t1.MachineX);
                SetText(txtY1, t1.MachineY);
                _r1 = t1.RadiusMm;
                _grid1 = t1.GridIndex;
            }

            if (t1 != null)
            {
                SetText(txtW1, t1.RoiWMm);
                SetText(txtH1, t1.RoiHMm);
                _offX1 = t1.RoiOffsetXMm;
                _offY1 = t1.RoiOffsetYMm;
            }

            if (t2 != null && string.Equals(t2.Type, MarkTemplate.TypeCircle, StringComparison.OrdinalIgnoreCase))
            {
                SetText(txtX2, t2.MachineX);
                SetText(txtY2, t2.MachineY);
                SetText(txtW2, t2.RoiWMm);
                SetText(txtH2, t2.RoiHMm);
                _r2 = t2.RadiusMm;
                _grid2 = t2.GridIndex;
                _offX2 = t2.RoiOffsetXMm;
                _offY2 = t2.RoiOffsetYMm;
            }
        }

        public void ApplyPicked(int target, double mmX, double mmY, double wMm, double hMm,
            double radiusMm, int gridIndex, double offXMm, double offYMm)
        {
            if (target == 1)
            {
                SetText(txtX1, mmX); SetText(txtY1, mmY);
                SetText(txtW1, wMm); SetText(txtH1, hMm);
                _r1 = radiusMm; _grid1 = gridIndex; _offX1 = offXMm; _offY1 = offYMm;
            }
            else if (target == 2)
            {
                SetText(txtX2, mmX); SetText(txtY2, mmY);
                SetText(txtW2, wMm); SetText(txtH2, hMm);
                _r2 = radiusMm; _grid2 = gridIndex; _offX2 = offXMm; _offY2 = offYMm;
            }

            ShowAfterPick();
        }

        public void ShowAfterPick()
        {
            if (!IsVisible) Show();
            Activate();
        }

        public void ClearInputs()
        {
            foreach (var tb in new[] { txtX1, txtY1, txtW1, txtH1, txtX2, txtY2, txtW2, txtH2 })
                if (tb != null) tb.Text = "";
            _r1 = _r2 = 0;
            _offX1 = _offY1 = _offX2 = _offY2 = 0;
            _grid1 = _grid2 = -1;
        }

        public bool TryReadInput(out Input input, out string error)
        {
            input = new Input();
            error = null;

            string label1 = Loc.T("S.OriginWin.Col1");
            string label2 = Loc.T("S.OriginWin.Col2");

            bool any1 = !IsBlank(txtX1) || !IsBlank(txtY1) || !IsBlank(txtW1) || !IsBlank(txtH1);
            if (!any1)
            {
                error = Loc.T("S.OriginWin.NeedFirst");
                return false;
            }

            double x1, y1, w1 = 0, h1 = 0;
            if (!TryReadNumber(txtX1, out x1) || !TryReadNumber(txtY1, out y1))
            {
                error = Loc.F("S.OriginWin.BadNumber", label1);
                return false;
            }

            if (!TryReadNumber(txtW1, out w1) || !TryReadNumber(txtH1, out h1) || w1 <= 0 || h1 <= 0)
            {
                error = Loc.F("S.OriginWin.BadNumber", label1);
                return false;
            }

            input.Has1 = true;
            input.X1 = x1; input.Y1 = y1; input.W1 = w1; input.H1 = h1;
            input.R1 = _r1; input.Grid1 = _grid1;
            input.OffX1 = _offX1; input.OffY1 = _offY1;

            bool any2 = !IsBlank(txtX2) || !IsBlank(txtY2) || !IsBlank(txtW2) || !IsBlank(txtH2);
            if (any2)
            {
                double x2, y2, w2 = 0, h2 = 0;
                if (!TryReadNumber(txtX2, out x2) || !TryReadNumber(txtY2, out y2))
                {
                    error = Loc.F("S.OriginWin.BadNumber", label2);
                    return false;
                }

                if (!TryReadNumber(txtW2, out w2) || !TryReadNumber(txtH2, out h2) || w2 <= 0 || h2 <= 0)
                {
                    error = Loc.F("S.OriginWin.BadNumber", label2);
                    return false;
                }

                input.Has2 = true;
                input.X2 = x2; input.Y2 = y2; input.W2 = w2; input.H2 = h2;
                input.R2 = _r2; input.Grid2 = _grid2;
                input.OffX2 = _offX2; input.OffY2 = _offY2;
            }

            if (input.R1 <= 0)
            {
                error = Loc.F("S.OriginWin.CircleNeedRadius", label1, 1);
                return false;
            }
            if (input.Has2 && input.R2 <= 0)
            {
                error = Loc.F("S.OriginWin.CircleNeedRadius", label2, 2);
                return false;
            }

            return true;
        }

        private void BtnPick1_Click(object sender, RoutedEventArgs e)
        {
            if (PickRequested != null) PickRequested(new PickRequest { Target = 1 });
        }

        private void BtnPick2_Click(object sender, RoutedEventArgs e)
        {
            if (PickRequested != null) PickRequested(new PickRequest { Target = 2 });
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {

            btnOk.Focus();
            if (OkRequested != null) OkRequested();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (ClearRequested != null) ClearRequested();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnEdge_Click(object sender, RoutedEventArgs e)
        {
            if (EdgeAxisRequested != null) EdgeAxisRequested();
        }

        private static bool IsBlank(System.Windows.Controls.Control c)
        {
            var tb = c as SmartAOI.Core.Controls.LabeledTextBox;
            return tb == null || string.IsNullOrWhiteSpace(tb.Text);
        }

        private static void SetText(SmartAOI.Core.Controls.LabeledTextBox tb, double v)
        {
            if (tb == null) return;
            tb.Text = v.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static bool TryReadNumber(SmartAOI.Core.Controls.LabeledTextBox tb, out double v)
        {
            v = 0;
            if (tb == null || string.IsNullOrWhiteSpace(tb.Text)) return false;
            string s = tb.Text.Trim();
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return true;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v)) return true;
            return false;
        }
    }
}
