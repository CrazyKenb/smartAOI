using System;

namespace SmartAOI.Models
{

    internal sealed class CanvasPickSession
    {

        public OriginPick Origin = new OriginPick();

        public MarkPick Mark = new MarkPick();

        public bool IsBusy
        {
            get { return Origin.Active || Mark.Active; }
        }

        public void EndOrigin()
        {
            Origin.Target = 0;
            Origin.ClearPreview();
        }

        public void EndMark()
        {
            Mark.WindowTarget = 0;
            Mark.TemplateStep = 0;
            Mark.SecondPicking = false;
            Mark.ClearPreview();
        }

        public void EndAll()
        {
            EndOrigin();
            EndMark();
        }
    }

    internal sealed class OriginPick
    {

        public int Target;

        public double PreviewRow = double.NaN;
        public double PreviewCol = double.NaN;
        public double PreviewRadiusPx;
        public int PreviewTarget;

        public bool Active
        {
            get { return Target > 0; }
        }

        public void ClearPreview()
        {
            PreviewRow = double.NaN;
            PreviewCol = double.NaN;
            PreviewRadiusPx = 0;
            PreviewTarget = 0;
        }
    }

    internal sealed class MarkPick
    {

        public int WindowTarget;

        public int TemplateStep;

        public bool SecondPicking;

        public double PreviewRow = double.NaN;
        public double PreviewCol = double.NaN;
        public double PreviewRadiusPx;

        public double PreviewRoiRow = double.NaN;
        public double PreviewRoiCol = double.NaN;
        public double PreviewRoiHalfW;
        public double PreviewRoiHalfH;
        public int PreviewTarget;

        public bool Active
        {
            get { return WindowTarget > 0 || TemplateStep > 0 || SecondPicking; }
        }

        public void ClearPreview()
        {
            PreviewRow = double.NaN;
            PreviewCol = double.NaN;
            PreviewRadiusPx = 0;
            PreviewRoiRow = double.NaN;
            PreviewRoiCol = double.NaN;
            PreviewRoiHalfW = 0;
            PreviewRoiHalfH = 0;
            PreviewTarget = 0;
        }
    }
}
