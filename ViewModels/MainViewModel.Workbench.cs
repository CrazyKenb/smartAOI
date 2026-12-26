using SmartAOI.Core.Mock;
using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SmartAOI.ViewModels
{
    public partial class MainViewModel
    {
        private readonly DemoRecipe empty = new DemoRecipe();
        private DemoRecipe RecipeFor(PinItem pin)
        {
            if (pin == null) return empty;
            if (!Project.Recipes.TryGetValue(pin.PinType, out var recipe))
                Project.Recipes[pin.PinType] = recipe = new DemoRecipe();
            return recipe;
        }
        public DemoRecipe Recipe => RecipeFor(Active);
        private List<DemoNode> Nodes => Recipe.Nodes;
        private DemoNode current;
        public List<DemoNode> WorkbenchTreeNodes { get; private set; }
        public DemoNode SelectedWorkbenchNode
        {
            get => current;
            set
            {
                if (value == null || current == value || !Nodes.Contains(value)) return;
                if (current != null) current.IsSelected = false;
                current = value;
                current.IsSelected = true;
                Refresh();
            }
        }

        private void SelectRecipe()
        {
            current = Nodes.FirstOrDefault(n => n.Kind == WorkbenchNodeKind.AtomicWindow) ?? Nodes[0];
            RebuildTree();
        }

        private int End(int index)
        {
            int end = index+1;
            while (end < Nodes.Count && Nodes[end].Depth > Nodes[index].Depth) end++;
            return end;
        }

        private void RebuildTree()
        {
            var visible = new List<DemoNode>();
            for (int i=0; i<Nodes.Count; i++)
            {
                var item = Nodes[i];
                item.HasChildren = End(i) > i+1;
                item.IsFixedLeaf = !item.HasChildren;
                item.IndentMargin = new Thickness(13*item.Depth,0,0,0);
                visible.Add(item);
                if (!item.IsExpanded) i = End(i)-1;
            }
            WorkbenchTreeNodes = visible;
            if (!visible.Contains(current)) current = visible[0];
            foreach (var node in Nodes) node.IsSelected = node == current;
        }

        public void ToggleWorkbenchNodeExpand(WorkbenchTreeNode node)
        {
            node.IsExpanded = !node.IsExpanded;
            RebuildTree();
            Refresh();
        }

        public void AddSuite(string name, WorkbenchNodeKind kind)
        {
            if (IsReadOnlyMode || !HasActiveMaterial) return;
            Nodes[0].IsExpanded = true;
            current = DemoNode.Create(name,1,kind,
                kind == WorkbenchNodeKind.Suite3D || kind == WorkbenchNodeKind.Suite3DPlaneRoi ? "H" : "X");
            Nodes.Add(current);
            RebuildTree();
            Refresh();
        }

        public void EditTree(string action)
        {
            if (!HasActiveMaterial || IsReadOnlyMode) return;
            int index = Nodes.IndexOf(current), end = End(index);
            var branch = Nodes.GetRange(index,end-index);
            if (action == "window")
            {
                current.IsExpanded = true;
                current = DemoNode.Create("ROI " + Nodes.Count,current.Depth+1,WorkbenchNodeKind.AtomicWindow);
                Nodes.Insert(end,current);
            }
            else if (index > 0)
            {
                int before = index-1;
                while (before > 0 && Nodes[before].Depth > current.Depth) before--;
                switch (action)
                {
                    case "copy":
                        var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<List<DemoNode>>(
                            Newtonsoft.Json.JsonConvert.SerializeObject(branch));
                        current = copy[0];
                        current.Title += " +";
                        Nodes.InsertRange(end,copy);
                        break;
                    case "delete":
                        Nodes.RemoveRange(index,branch.Count);
                        current = Nodes[index-1];
                        break;
                    case "up" when CanWbTreeMoveUp:
                        Nodes.RemoveRange(index,branch.Count);
                        Nodes.InsertRange(before,branch);
                        break;
                    case "down" when CanWbTreeMoveDown:
                        int after = End(end);
                        Nodes.RemoveRange(index,branch.Count);
                        Nodes.InsertRange(after-branch.Count,branch);
                        break;
                    case "promote" when CanWbTreePromote:
                        while (Nodes[before].Depth >= current.Depth) before--;
                        int insert = End(before);
                        Nodes.RemoveRange(index,branch.Count);
                        foreach (var n in branch) n.Depth--;
                        Nodes.InsertRange(insert-branch.Count,branch);
                        break;
                    case "demote" when CanWbTreeDemote:
                        Nodes[before].IsExpanded = true;
                        foreach (var n in branch) n.Depth++;
                        break;
                }
            }
            RebuildTree();
            Refresh();
        }

        public bool HasActiveMaterial => Active != null;
        public bool IsActiveMaterialBlank => !HasActiveMaterial;
        public bool CanWbTreeAddSuite => HasActiveMaterial && !Busy;
        public bool CanWbTreeAddWindow => CanWbTreeAddSuite;
        public bool CanWbTreeDelete => CanWbTreeAddSuite && current.Depth > 0;
        public bool CanWbTreeDuplicate => CanWbTreeDelete;
        public bool CanWbTreeMoveUp => CanWbTreeDelete && Nodes[Nodes.IndexOf(current)-1].Depth >= current.Depth;
        public bool CanWbTreeMoveDown => CanWbTreeDelete && End(Nodes.IndexOf(current)) < Nodes.Count && Nodes[End(Nodes.IndexOf(current))].Depth == current.Depth;
        public bool CanWbTreePromote => CanWbTreeDelete && current.Depth > 1;
        public bool CanWbTreeDemote => CanWbTreeMoveUp;
        public bool CanTestCurrentNode => CanWbTreeAddSuite && Active.Enabled && current.IsEnabledItem && IsProductionRunAllowed;
        public bool CanTestCurrentMaterial => CanTestCurrentNode;
        public bool CanTestAllComponents => IsProductionRunAllowed && !Busy;
        public bool CanOpenMaterialTemplate => CanWbTreeAddSuite;
        public bool CanOpenRoiTemplate => CanWbTreeAddSuite;
        public string WorkbenchHeaderTitle => Active?.ComponentId ?? "PCB";
        public string WorkbenchTargetPinSummary => Active?.CoordText;
        public PinInspectStatus WorkbenchComponentStatus => Active?.InspectStatus ?? PinInspectStatus.None;
        public string WorkbenchComponentStatusText => Active?.StatusBadgeText;
        public string SelectedNodeTitle => current?.Title;
        public bool IsAtomicWindowSelected => current?.Kind == WorkbenchNodeKind.AtomicWindow;
        public bool IsSuite2DSelected => current?.Kind == WorkbenchNodeKind.Suite2D;
        public bool IsSuite3DSelected => current?.Kind == WorkbenchNodeKind.Suite3D;
        public bool IsPlaneRoiNodeSelected => current?.Kind == WorkbenchNodeKind.Suite3DPlaneRoi;
        public bool IsCircleFindNodeSelected => current?.Kind == WorkbenchNodeKind.Suite2DCircleFind;
        public bool IsBlob2DNodeSelected => current?.Kind == WorkbenchNodeKind.Suite2DBlob;
        public bool ShowSuiteMaterialOptionsSection => !IsAtomicWindowSelected;
        public bool ShowSuiteMetricsSection => !IsAtomicWindowSelected;
        public List<WorkbenchMetricRow> VisibleMetricRows => current?.Limits;
        public List<WorkbenchMetricRow> WbAtomicLimitRows => current?.Limits;
        public List<ModuleParamRow> WbAtomicParamRows => current?.Parameters;
        public List<ModuleParamRow> Wb2DParentParamRows => current?.Parameters;
        public List<ModuleParamRow> Wb2DBlobParamRows => current?.Parameters;
        public List<ModuleParam3DRow> Wb3DParamRows { get; } = new List<ModuleParam3DRow>
            { new ModuleParam3DRow { ModuleName = "3D", Label = "Z", Value = "1.0" } };
        public bool WbInvert { get => Recipe.Invert; set => Recipe.Invert = value; }
        public bool WbExpectEmpty { get => Recipe.ExpectEmpty; set => Recipe.ExpectEmpty = value; }
        public string WbWinDefectType { get => current?.Defect; set => current.Defect = value; }
        public bool WbWinEnabled { get => current?.IsEnabledItem ?? false; set => current.IsEnabledItem = value; }
        public string WbWinMethodId
        {
            get => current?.Method;
            set { if (value != null && current.Method != value) { current.Method = value; Refresh(); } }
        }
        public string WbWinShape
        {
            get => current?.Shape;
            set { if (value != null && current.Shape != value) { current.Shape = value; Refresh(); } }
        }
        public bool CanApplyWb3DParams => CanWbTreeAddSuite;
        public bool HasWbAtomicParams => IsAtomicWindowSelected;
        public bool HasWbWinSearchRoi => IsAtomicWindowSelected;
        public bool IsWbWinAnnulus => WbWinShape == "Ring";
        public bool IsWbBlobWindow => WbWinMethodId == "Blob";
        public bool IsWbPatternWindow => WbWinMethodId == "Pattern";
        public bool IsWbWinRelativeOffset => WbWinMethodId == "Offset";
        public string WbAtomicExecSummary => current?.Limits.FirstOrDefault()?.MeasuredText;
        public bool HasWbValidationMessage => !string.IsNullOrEmpty(WbValidationMessage);
        public string WbValidationMessage { get; set; }
        private static WorkbenchChoiceItem[] Choices(params string[] values) =>
            values.Select(v => new WorkbenchChoiceItem { Display = v, Value = v }).ToArray();
        public WorkbenchChoiceItem[] WbMethodChoices { get; } = Choices("Blob","Pattern","Offset");
        public WorkbenchChoiceItem[] WbShapeChoices { get; } = Choices("Rectangle","Circle","Ring");
        public WorkbenchChoiceItem[] WbOverrideRefChoices { get; } = Choices("X","Y","H");
        public WorkbenchChoiceItem[] WbBlobCenterChoices { get; } = Choices("Center","Centroid");
        public WorkbenchChoiceItem[] WbBlobScoreChoices { get; } = Choices("Area","Contrast");
        public WorkbenchChoiceItem[] WbBlobSelectChoices { get; } = Choices("Max","Min");
        public string[] CircleFindModeChoices { get; } = { "Inner", "Outer" };
        public string[] CircleEdgePolarityChoices { get; } = { "Auto", "Dark", "Bright" };
        public string Wb2DBlobPreviewStatus { get; set; }
        public string Wb2DParamsStatus { get; set; }
        public string Wb3DParamsStatus { get; set; }
        public bool WbBlobAreaEnabled { get; set; }
        public string WbBlobCenterMode { get; set; }
        public bool WbBlobExcludeBorder { get; set; }
        public string WbBlobMaxAreaText { get; set; } = "0";
        public string WbBlobMaxGrayText { get => current?.BlobMaxGray; set => current.BlobMaxGray = value; }
        public string WbBlobMaxSideText { get; set; } = "0";
        public string WbBlobMinAreaText { get; set; } = "0";
        public string WbBlobMinGrayText { get => current?.BlobMinGray; set => current.BlobMinGray = value; }
        public string WbBlobMinSideText { get; set; } = "0";
        public string WbBlobScoreMode { get; set; }
        public string WbBlobSelectMode { get; set; }
        public bool WbBlobSideEnabled { get; set; }
        public string WbCircleEdgePolarity { get; set; }
        public string WbCircleEdgeThreshText { get; set; } = "0";
        public string WbCircleEdgeWidthText { get; set; } = "0";
        public string WbCircleFindMode { get; set; }
        public string WbCircleMaxRText { get; set; } = "0";
        public string WbCircleMinRText { get; set; } = "0";
        public string WbCircleRadNumText { get; set; } = "0";
        public string WbCircleRejectNumText { get; set; } = "0";
        public string WbCircleRhText { get; set; } = "0";
        public string WbCircleRwText { get; set; } = "0";
        public string WbCircleScoreLowerText { get; set; } = "0";
        public string WbCircleScoreMeasuredText { get; set; } = "0";
        public string WbCircleScoreStatus { get; set; }
        public string WbCircleScoreUpperText { get; set; } = "0";
        public string WbCircleStatText { get; set; } = "0";
        public string WbCircleUText { get; set; } = "0";
        public string WbCircleVText { get; set; } = "0";
        public string WbFocusText { get; set; } = "0";
        public string WbIdealOffsetXText { get; set; } = "0";
        public string WbIdealOffsetYText { get; set; } = "0";
        public int WbImageSourceIndex { get; set; }
        public string WbPlaneRhText { get; set; } = "0";
        public string WbPlaneRwText { get; set; } = "0";
        public string WbPlaneUText { get; set; } = "0";
        public string WbPlaneVText { get; set; } = "0";
        public string WbWinAngleText { get => current?.WinAngle; set => current.WinAngle = value; }
        public string WbWinInnerRatioText { get => current?.WinInnerRatio; set => current.WinInnerRatio = value; }
        public string WbWinOverrideRefA { get; set; }
        public string WbWinOverrideRefB { get; set; }
        public string WbWinRelativeRefSummary { get; set; }
        public string WbWinRoiRhText { get => current?.WinRoiRh; set => current.WinRoiRh = value; }
        public string WbWinRoiRwText { get => current?.WinRoiRw; set => current.WinRoiRw = value; }
        public string WbWinRoiUText { get => current?.WinRoiU; set => current.WinRoiU = value; }
        public string WbWinRoiVText { get => current?.WinRoiV; set => current.WinRoiV = value; }
    }
}
