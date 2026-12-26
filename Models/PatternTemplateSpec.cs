using System;
using System.Collections.Generic;
using System.Text;

namespace SmartAOI.Models
{

    public enum TemplateRegionShape
    {

        Rectangle = 0,

        Polygon = 1,

        Circle = 2,
    }

    public class TemplateRegion
    {
        public TemplateRegionShape Shape { get; set; } = TemplateRegionShape.Rectangle;

        public bool IsMask { get; set; }

        public bool Visible { get; set; } = true;

        public double Cx { get; set; }
        public double Cy { get; set; }
        public double W { get; set; }
        public double H { get; set; }

        public double Radius { get; set; }

        public List<double> Points { get; set; }

        public TemplateRegion Clone()
        {
            return new TemplateRegion
            {
                Shape = Shape,
                IsMask = IsMask,
                Visible = Visible,
                Cx = Cx,
                Cy = Cy,
                W = W,
                H = H,
                Radius = Radius,
                Points = Points == null ? null : new List<double>(Points),
            };
        }

        public void GetBounds(out double x0, out double y0, out double x1, out double y1)
        {
            if (Shape == TemplateRegionShape.Polygon && Points != null && Points.Count >= 6)
            {
                x0 = y0 = double.MaxValue;
                x1 = y1 = double.MinValue;
                for (int i = 0; i + 1 < Points.Count; i += 2)
                {
                    double x = Points[i], y = Points[i + 1];
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (y < y0) y0 = y;
                    if (y > y1) y1 = y;
                }
                return;
            }

            if (Shape == TemplateRegionShape.Circle)
            {
                double r = Math.Abs(Radius);
                x0 = Cx - r; x1 = Cx + r;
                y0 = Cy - r; y1 = Cy + r;
                return;
            }

            x0 = Cx - W / 2.0;
            x1 = Cx + W / 2.0;
            y0 = Cy - H / 2.0;
            y1 = Cy + H / 2.0;
        }

        public void GetCenter(out double cx, out double cy)
        {
            double x0, y0, x1, y1;
            GetBounds(out x0, out y0, out x1, out y1);
            cx = (x0 + x1) / 2.0;
            cy = (y0 + y1) / 2.0;
        }

        public bool IsUsable()
        {
            double x0, y0, x1, y1;
            GetBounds(out x0, out y0, out x1, out y1);
            return (x1 - x0) >= 4.0 && (y1 - y0) >= 4.0;
        }
    }

    public class MaskStroke
    {
        public double Radius { get; set; }

        public List<double> Points { get; set; }
    }

    public class PatternTemplateSpec
    {
        public string Name { get; set; } = "";

        public bool Enabled { get; set; } = true;

        public bool ScaleAuto { get; set; } = true;

        public int SpeedScale { get; set; }

        public int FeatureScale { get; set; }

        public bool EdgeAuto { get; set; } = true;
        public int EdgeThreshold { get; set; }

        public bool ChainAuto { get; set; } = true;
        public int MinChainLen { get; set; }

        public double SeedCx { get; set; }
        public double SeedCy { get; set; }

        public bool HasOwnSeed()
        {
            return SeedCx != 0 || SeedCy != 0;
        }

        public List<TemplateRegion> Regions { get; set; } = new List<TemplateRegion>();

        public string TrainImagePath { get; set; }

        public int TrainGridIndex { get; set; } = -1;

        public string ContoursText { get; set; }

        public string MaskStrokesText { get; set; }

        public void AppendMaskStroke(double radius, IList<double> flatPoints)
        {
            if (flatPoints == null || flatPoints.Count < 2) return;

            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(MaskStrokesText)) { sb.Append(MaskStrokesText); sb.Append('|'); }
            sb.Append(radius.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            for (int i = 0; i + 1 < flatPoints.Count; i += 2)
            {
                sb.Append(';');
                sb.Append(flatPoints[i].ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(flatPoints[i + 1].ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            }
            MaskStrokesText = sb.ToString();
        }

        public List<MaskStroke> GetMaskStrokes()
        {
            var list = new List<MaskStroke>();
            if (string.IsNullOrEmpty(MaskStrokesText)) return list;

            string[] parts = MaskStrokesText.Split('|');
            for (int k = 0; k < parts.Length; k++)
            {
                string s = parts[k];
                if (string.IsNullOrEmpty(s)) continue;

                string[] seg = s.Split(';');
                if (seg.Length < 2) continue;

                double r;
                if (!double.TryParse(seg[0], System.Globalization.NumberStyles.Float,
                                     System.Globalization.CultureInfo.InvariantCulture, out r)) continue;

                var st = new MaskStroke { Radius = r < 1.0 ? 1.0 : r, Points = new List<double>() };
                for (int i = 1; i < seg.Length; i++)
                {
                    string[] xy = seg[i].Split(',');
                    if (xy.Length != 2) continue;
                    double vx, vy;
                    if (!double.TryParse(xy[0], System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out vx)) continue;
                    if (!double.TryParse(xy[1], System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out vy)) continue;
                    st.Points.Add(vx);
                    st.Points.Add(vy);
                }
                if (st.Points.Count >= 2) list.Add(st);
            }
            return list;
        }

        public void ClearMaskStrokes()
        {
            MaskStrokesText = null;
        }

        public void SetContours(List<List<float>> contours)
        {
            if (contours == null || contours.Count == 0)
            {
                ContoursText = null;
                return;
            }

            var sb = new StringBuilder();
            for (int k = 0; k < contours.Count; k++)
            {
                List<float> seg = contours[k];
                if (seg == null || seg.Count < 2) continue;

                if (sb.Length > 0) sb.Append('|');
                for (int i = 0; i + 1 < seg.Count; i += 2)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(seg[i].ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                    sb.Append(',');
                    sb.Append(seg[i + 1].ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            ContoursText = sb.Length == 0 ? null : sb.ToString();
        }

        public List<float[]> GetContours()
        {
            if (string.IsNullOrEmpty(ContoursText)) return null;

            var list = new List<float[]>();
            string[] segs = ContoursText.Split('|');
            for (int k = 0; k < segs.Length; k++)
            {
                string s = segs[k];
                if (string.IsNullOrEmpty(s)) continue;

                string[] pts = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var arr = new float[pts.Length * 2];
                int n = 0;
                for (int i = 0; i < pts.Length; i++)
                {
                    string[] xy = pts[i].Split(',');
                    if (xy.Length != 2) continue;
                    double vx, vy;
                    if (!double.TryParse(xy[0], System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out vx)) continue;
                    if (!double.TryParse(xy[1], System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out vy)) continue;
                    arr[n++] = (float)vx;
                    arr[n++] = (float)vy;
                }
                if (n >= 2)
                {
                    var fit = new float[n];
                    Array.Copy(arr, fit, n);
                    list.Add(fit);
                }
            }
            return list.Count == 0 ? null : list;
        }

        public string ModelFile { get; set; }

        public long ModelSize { get; set; }

        public int OutlineCount { get; set; }

        public double Coverage { get; set; }

        public int ThumbW { get; set; }

        public int ThumbH { get; set; }

        public byte[] ThumbBytes { get; set; }

        public int ActualSpeedScale { get; set; }
        public int ActualFeatureScale { get; set; }
        public int ActualEdgeThreshold { get; set; }
        public int ActualMinChainLen { get; set; }

        public bool HasUsableRegion()
        {
            if (Regions == null) return false;
            for (int i = 0; i < Regions.Count; i++)
            {
                TemplateRegion r = Regions[i];
                if (r != null && !r.IsMask && r.IsUsable()) return true;
            }
            return false;
        }

        public bool TryGetAnchor(out double cx, out double cy)
        {
            cx = cy = 0;
            if (Regions == null) return false;
            for (int i = 0; i < Regions.Count; i++)
            {
                TemplateRegion r = Regions[i];
                if (r == null || r.IsMask || !r.IsUsable()) continue;
                r.GetCenter(out cx, out cy);
                return true;
            }
            return false;
        }

        public PatternTemplateSpec Clone()
        {
            var c = new PatternTemplateSpec
            {
                Name = Name,
                Enabled = Enabled,
                SeedCx = SeedCx,
                SeedCy = SeedCy,
                ScaleAuto = ScaleAuto,
                SpeedScale = SpeedScale,
                FeatureScale = FeatureScale,
                EdgeAuto = EdgeAuto,
                EdgeThreshold = EdgeThreshold,
                ChainAuto = ChainAuto,
                MinChainLen = MinChainLen,
                TrainImagePath = TrainImagePath,
                TrainGridIndex = TrainGridIndex,
                ContoursText = ContoursText,
                MaskStrokesText = MaskStrokesText,
                Regions = new List<TemplateRegion>(),
                ModelFile = ModelFile,
                ModelSize = ModelSize,
                OutlineCount = OutlineCount,
                Coverage = Coverage,
                ThumbW = ThumbW,
                ThumbH = ThumbH,
                ThumbBytes = ThumbBytes == null ? null : (byte[])ThumbBytes.Clone(),
                ActualSpeedScale = ActualSpeedScale,
                ActualFeatureScale = ActualFeatureScale,
                ActualEdgeThreshold = ActualEdgeThreshold,
                ActualMinChainLen = ActualMinChainLen,
            };
            if (Regions != null)
            {
                for (int i = 0; i < Regions.Count; i++)
                    if (Regions[i] != null) c.Regions.Add(Regions[i].Clone());
            }
            return c;
        }

        public string DescribeParams()
        {
            var sb = new StringBuilder();
            sb.Append(ScaleAuto
                ? "尺度=自动"
                : string.Format("速度尺度={0} 特征尺度={1}", SpeedScale, FeatureScale));
            sb.Append(EdgeAuto ? "｜阈值=自动" : "｜边缘阈值=" + EdgeThreshold);
            sb.Append(ChainAuto ? "｜链长=自动" : "｜最小链长=" + MinChainLen);
            return sb.ToString();
        }

        public void Translate(double dx, double dy)
        {
            if (Regions != null)
            {
                for (int i = 0; i < Regions.Count; i++)
                {
                    TemplateRegion r = Regions[i];
                    if (r == null) continue;
                    r.Cx += dx;
                    r.Cy += dy;
                    if (r.Points == null) continue;
                    for (int k = 0; k + 1 < r.Points.Count; k += 2)
                    {
                        r.Points[k] += dx;
                        r.Points[k + 1] += dy;
                    }
                }
            }

            if (!string.IsNullOrEmpty(ContoursText) && (dx != 0 || dy != 0))
                ContoursText = OffsetContoursText(ContoursText, dx, dy);

            if (!string.IsNullOrEmpty(MaskStrokesText) && (dx != 0 || dy != 0))
                MaskStrokesText = OffsetMaskStrokesText(MaskStrokesText, dx, dy);
        }

        private static string OffsetMaskStrokesText(string text, double dx, double dy)
        {
            string[] parts = text.Split('|');
            var outp = new StringBuilder(text.Length + 16);

            for (int k = 0; k < parts.Length; k++)
            {
                if (k > 0) outp.Append('|');
                string[] seg = parts[k].Split(';');
                if (seg.Length == 0) continue;
                outp.Append(seg[0]);
                for (int i = 1; i < seg.Length; i++)
                {
                    string[] xy = seg[i].Split(',');
                    double vx, vy;
                    if (xy.Length == 2
                        && double.TryParse(xy[0], System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo.InvariantCulture, out vx)
                        && double.TryParse(xy[1], System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo.InvariantCulture, out vy))
                    {
                        outp.Append(';');
                        outp.Append((vx + dx).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                        outp.Append(',');
                        outp.Append((vy + dy).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        outp.Append(';');
                        outp.Append(seg[i]);
                    }
                }
            }
            return outp.ToString();
        }

        private static string OffsetContoursText(string text, double dx, double dy)
        {
            var outp = new StringBuilder(text.Length + 16);
            string[] segs = text.Split('|');
            for (int k = 0; k < segs.Length; k++)
            {
                if (k > 0) outp.Append('|');
                string[] pts = segs[k].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < pts.Length; i++)
                {
                    if (i > 0) outp.Append(' ');
                    string[] xy = pts[i].Split(',');
                    double vx, vy;
                    if (xy.Length == 2
                        && double.TryParse(xy[0], System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo.InvariantCulture, out vx)
                        && double.TryParse(xy[1], System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo.InvariantCulture, out vy))
                    {
                        outp.Append((vx + dx).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                        outp.Append(',');
                        outp.Append((vy + dy).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        outp.Append(pts[i]);
                    }
                }
            }
            return outp.ToString();
        }
    }

    public enum PatternSearchSortMode
    {

        RowFirst = 0,

        ColFirst = 1,
    }

    public class PatternSearchResultStat
    {
        public string Time { get; set; }

        public int TemplateCount { get; set; }

        public int Tiles { get; set; }
        public int TilesFailed { get; set; }

        public int RawHits { get; set; }

        public int UsableHits { get; set; }

        public int ElapsedMs { get; set; }

        public string ImageSource { get; set; }

        public double TopScore { get; set; }
    }

    public class PatternSearchConfig
    {

        public int GridIndex { get; set; } = -1;

        public int TileGridIndex { get; set; } = -1;

        public string LocalImagePath { get; set; }

        public bool IsLocalImage { get { return GridIndex < 0; } }

        public double SeedCx { get; set; }
        public double SeedCy { get; set; }

        public int TrainImgW { get; set; }

        public int TrainImgH { get; set; }

        public double TrainMmPerPx { get; set; }

        public double SeedBoardX { get; set; }
        public double SeedBoardY { get; set; }

        public List<PatternTemplateSpec> Templates { get; set; } = new List<PatternTemplateSpec>();

        public PatternSearchResultStat LastResult { get; set; }

        public float MinScore { get; set; } = 0.60f;

        public int MaxMatchNum { get; set; } = 50;

        public float AngleStart { get; set; } = -180f;

        public float AngleEnd { get; set; } = 180f;

        public bool AutoTune { get; set; } = true;

        public bool AllSearchMode { get; set; } = true;

        public int MultiPatternOverlap { get; set; } = 30;

        public bool UsePolarity { get; set; } = true;

        public PatternSearchSortMode SortMode { get; set; } = PatternSearchSortMode.RowFirst;

        public bool IsSearchReady()
        {
            return HasUsableTemplate() && TrainImgW > 0 && TrainImgH > 0 && TrainMmPerPx > 0;
        }

        public PatternSearchConfig Clone()
        {
            var c = new PatternSearchConfig
            {
                GridIndex = GridIndex,
                TileGridIndex = TileGridIndex,
                LocalImagePath = LocalImagePath,
                SeedCx = SeedCx,
                SeedCy = SeedCy,
                TrainImgW = TrainImgW,
                TrainImgH = TrainImgH,
                TrainMmPerPx = TrainMmPerPx,
                SeedBoardX = SeedBoardX,
                SeedBoardY = SeedBoardY,
                MinScore = MinScore,
                MaxMatchNum = MaxMatchNum,
                AngleStart = AngleStart,
                AngleEnd = AngleEnd,
                AutoTune = AutoTune,
                AllSearchMode = AllSearchMode,
                MultiPatternOverlap = MultiPatternOverlap,
                UsePolarity = UsePolarity,
                SortMode = SortMode,
                LastResult = LastResult,
                Templates = new List<PatternTemplateSpec>(),
            };
            if (Templates != null)
            {
                for (int i = 0; i < Templates.Count; i++)
                    if (Templates[i] != null) c.Templates.Add(Templates[i].Clone());
            }
            return c;
        }

        public bool HasUsableTemplate()
        {
            if (Templates == null) return false;
            for (int i = 0; i < Templates.Count; i++)
            {
                PatternTemplateSpec t = Templates[i];
                if (t != null && t.Enabled && t.HasUsableRegion()) return true;
            }
            return false;
        }

        public int CountUsable()
        {
            int n = 0;
            if (Templates == null) return 0;
            for (int i = 0; i < Templates.Count; i++)
            {
                PatternTemplateSpec t = Templates[i];
                if (t != null && t.Enabled && t.HasUsableRegion()) n++;
            }
            return n;
        }
    }
}
