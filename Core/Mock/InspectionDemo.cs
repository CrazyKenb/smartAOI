using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SmartAOI.Core.Mock
{
    public sealed class DemoNode : WorkbenchTreeNode
    {
        public string Method { get; set; } = "Blob";
        public string Shape { get; set; } = "Rectangle";
        public string WinRoiU { get; set; } = "0";
        public string WinRoiV { get; set; } = "0";
        public string WinRoiRh { get; set; } = "0.8";
        public string WinRoiRw { get; set; } = "0.8";
        public string WinAngle { get; set; } = "0";
        public string WinInnerRatio { get; set; } = "0.5";
        public string BlobMinGray { get; set; } = "0";
        public string BlobMaxGray { get; set; } = "127";
        public string Defect { get; set; } = "Offset";
        public List<WorkbenchMetricRow> Limits { get; set; } = new List<WorkbenchMetricRow>();
        public List<ModuleParamRow> Parameters { get; set; } = new List<ModuleParamRow>();
        public static DemoNode Create(string name, int depth, WorkbenchNodeKind kind, string key = "X")
        {
            var node = new DemoNode { Title = name, Depth = depth, Kind = kind, IsExpanded = true, TagText = key };
            node.Limits.Add(new WorkbenchMetricRow
            {
                Key = key, DisplayName = key, IsEnabled = true, MeasuredText = "—",
                LowerText = key == "H" ? "0.85" : "-0.10", UpperText = key == "H" ? "1.15" : "0.10"
            });
            node.Parameters.Add(new ModuleParamRow { Label = "Scale", ModuleName = name, Value = "1" });
            return node;
        }
    }

    public sealed class DemoRecipe
    {
        public List<DemoNode> Nodes { get; set; } = new List<DemoNode>
        {
            DemoNode.Create("PCB",0,WorkbenchNodeKind.Root),
            DemoNode.Create("2D",1,WorkbenchNodeKind.Suite2D),
            DemoNode.Create("Offset X",2,WorkbenchNodeKind.AtomicWindow),
            DemoNode.Create("Offset Y",2,WorkbenchNodeKind.AtomicWindow,"Y"),
            DemoNode.Create("3D",1,WorkbenchNodeKind.Suite3D,"H"),
            DemoNode.Create("Height",2,WorkbenchNodeKind.Suite3DPlaneRoi,"H")
        };
        public bool Invert { get; set; }
        public bool ExpectEmpty { get; set; }
        public PatternSearchConfig Template { get; set; } = new PatternSearchConfig { GridIndex = 0, TileGridIndex = 0 };
    }

    public sealed class InspectionDemo
    {
        private int sample;
        public async Task<PinResult> InspectAsync(PinItem pin, DemoRecipe recipe, DemoNode only, CancellationToken token)
        {
            await Task.Delay(85, token);
            int n = ++sample;
            double dx = n % 5 == 0 ? 0.158 : 0.073 * Math.Sin(n);
            double dy = 0.067 * Math.Cos(n);
            double height = 1 + 0.065 * Math.Sin(n*0.6);
            var result = new PinResult
            {
                ComponentId = pin.ComponentId, PinType = pin.PinType, RoiId = pin.RoiId, PinIndex = pin.SeqNo,
                DetectIndex = pin.PanelIndex, X = pin.BoardX, Y = pin.BoardY, PadX = pin.BoardX + dx, PadY = pin.BoardY + dy,
                DiffX = dx.ToString("F3"), DiffY = dy.ToString("F3"), DiffR = Math.Sqrt(dx*dx+dy*dy).ToString("F3"),
                H = height, PinW = pin.RoiWmm, PinH = pin.RoiHmm, PinAng = pin.AngleDeg
            };
            Evaluate(result, recipe, only);
            pin.LastMeasurement = result;
            pin.InspectStatus = result.Result == "OK" ? PinInspectStatus.Ok : PinInspectStatus.Ng;
            return result;
        }

        public static void Display(PinItem pin, DemoRecipe recipe)
        {
            foreach (var node in recipe.Nodes)
            {
                node.Status = PinInspectStatus.None;
                foreach (var metric in node.Limits)
                {
                    metric.MeasuredText = "—";
                    metric.MeasuredStatus = PinInspectStatus.None;
                }
            }
            if (pin?.LastMeasurement != null && pin.InspectStatus != PinInspectStatus.None)
                Evaluate(pin.LastMeasurement, recipe, null, preview:true);
        }

        private static void Evaluate(PinResult result, DemoRecipe recipe, DemoNode only, bool preview = false)
        {
            double dx = result.PadX - result.X, dy = result.PadY - result.Y, height = result.H;
            var failures = new List<string>();
            var nodes = recipe.Nodes;
            int first = only == null ? 0 : nodes.IndexOf(only);
            int last = first + 1;
            while (last < nodes.Count && nodes[last].Depth > nodes[first].Depth) last++;
            for (int i = first; i < last; i++)
            {
                var node = nodes[i];
                node.Status = PinInspectStatus.None;
                if (!node.IsEnabledItem)
                {
                    while (i+1 < last && nodes[i+1].Depth > node.Depth) nodes[++i].Status = PinInspectStatus.None;
                    continue;
                }
                bool ok = true;
                foreach (var row in node.Limits)
                {
                    double value = row.Key == "H" ? height : row.Key == "Y" ? dy : dx;
                    bool valid = double.TryParse(node.Parameters[0].Value, out double scale) && scale > 0;
                    value *= scale;
                    bool pass = !row.IsEnabled || valid && double.TryParse(row.LowerText, out double low)
                        && double.TryParse(row.UpperText, out double high) && value >= low && value <= high;
                    row.MeasuredText = value.ToString("F3");
                    row.MeasuredStatus = pass ? PinInspectStatus.Ok : PinInspectStatus.Ng;
                    ok &= pass;
                }
                node.Status = ok ? PinInspectStatus.Ok : PinInspectStatus.Ng;
                if (!ok) failures.Add(node.Title);
            }
            bool accepted = (failures.Count == 0 && !recipe.ExpectEmpty) ^ recipe.Invert;
            if (only == null) nodes[0].Status = accepted ? PinInspectStatus.Ok : PinInspectStatus.Ng;
            if (preview) return;
            result.Result = accepted ? "OK" : "NG";
            result.AtomicFailureSummary = string.Join(", ",failures);
        }
    }
}
