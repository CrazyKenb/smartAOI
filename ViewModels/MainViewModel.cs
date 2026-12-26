using SmartAOI.Core.Localization;
using SmartAOI.Core.Mock;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace SmartAOI.ViewModels
{
    public partial class MainViewModel : NotificationObject
    {
        public ProjectData Project => ProjectManager.Instance.CurrentProject;
        public List<PinItem> Pins => Project.Pins;
        public string CurrentProjectName => Project.ProjectName;
        public string CurrentProjectPath => Project.ProjectPath;
        public double BoardWidth => Project.BoardWidth;
        public double BoardHeight => Project.BoardHeight;
        public double FovWidth => Project.FovWidth;
        public double FovHeight => Project.FovHeight;
        public double OverlapRatio => Project.Overlap * 100;
        public string Remark => Project.Remark;
        public int SubBoardCount => Project.SubBoardCount;
        public string CurrentBatch => Project.CurrentBatch;
        public string SideDisplay => "TOP";
        public int GoodCount => Pins.Count(p => p.Enabled && p.InspectStatus == PinInspectStatus.Ok);
        public int NgCount => Pins.Count(p => p.Enabled && p.InspectStatus == PinInspectStatus.Ng);
        public int NgComponentCount => NgCount;
        public double YieldRate => GoodCount * 100.0 / Math.Max(1,GoodCount+NgCount);
        public double PassRate => YieldRate;
        public double InspectTime => Project.InspectTime;
        public int MissCountText => Pins.Count(p => p.Enabled)-GoodCount-NgCount;
        public string MissRateText => (100.0*MissCountText/Math.Max(1,Pins.Count(p => p.Enabled))).ToString("F1")+"%";
        public bool IsEditMode { get; set; }
        public bool IsReadOnlyMode => !IsEditMode || Busy;
        public bool IsProductionMode => !IsEditMode;
        public bool IsProductionRunAllowed => IsVisionFlowReady && Pins.Any(p => p.Enabled) && !DeviceMonitor.Instance.Alarm && MockMotion.Instance.IsConnected;
        public bool IsIsolateCurrentComponent { get; set; }
        public int SelectedTabIndex { get; set; } = 1;
        public int MaterialCount => Pins.Select(p => p.PinType).Distinct().Count();
        public bool IsLeftPaneCollapsed { get; set; }
        public GridLength LeftPaneWidth => new GridLength(!IsEditMode ? 0 : IsLeftPaneCollapsed ? 40 : 244);
        public string LeftPaneTitleText => Loc.T("S.Tab.PinList");
        public string FilterAllText => Loc.F("S.WB.FilterAll",Pins.Count);
        public string FilterNgText => Loc.F("S.WB.FilterNg",NgCount);
        public bool IsFilterNg { get; set; }
        public bool IsFilterAll => !IsFilterNg;
        public bool CanJumpNextNg => NgCount > 0;
        public bool IsVisionFlowReady { get; private set; } = true;
        public void UnloadVisionFlow() { IsVisionFlowReady = false; Refresh(); }
        public void LoadVisionFlowFromCurrentProject() { IsVisionFlowReady = true; Refresh(); }
        public StatusBarModel StatusBar { get; } = new StatusBarModel();
        public string MouseBoardCoordinateText { get; private set; } = "X —   Y —";
        public void MouseAt(double x, double y)
        {
            MouseBoardCoordinateText = $"X {x-Project.OriginMachineX:F2}   Y {y-Project.OriginMachineY:F2} mm";
            RaisePropertyChanged(nameof(MouseBoardCoordinateText));
        }

        public List<FilteredPinGroup> FilteredPinGroups { get; private set; }
        public HashSet<PinItem> Selection { get; } = new HashSet<PinItem>();
        public PinItem Active { get; private set; }
        public event Action Redraw;
        public void Select(PinItem pin, IEnumerable<PinItem> group = null)
        {
            Selection.Clear();
            if (group != null) Selection.UnionWith(group);
            if (pin != null) Selection.Add(pin);
            Active = pin;
            SelectRecipe();
            InspectionDemo.Display(Active, Recipe);
            Refresh();
        }

        public void Regroup()
        {
            FilteredPinGroups = Pins.Where(p => !IsFilterNg || p.InspectStatus == PinInspectStatus.Ng)
                .GroupBy(p => p.PinType).Select(group =>
                {
                    var source = new PinGroup(group.Key);
                    var view = new FilteredPinGroup(source) { DisplayName = $"{group.Key}  ({group.Count()})", TotalCount = group.Count() };
                    foreach (var p in group) { source.Items.Add(p); view.Items.Add(p); }
                    return view;
                }).ToList();
            RaisePropertyChanged(nameof(FilteredPinGroups));
        }

        public void Refresh()
        {
            var monitor = DeviceMonitor.Instance;
            StatusBar.DevState.Set(monitor.State.ToString(),monitor.Alarm ? StatusColors.Alarm : StatusColors.Normal);
            StatusBar.SwitchFlow.Set(IsVisionFlowReady ? "Flow ✓" : "Flow —",IsVisionFlowReady ? StatusColors.Normal : StatusColors.Warning);
            StatusBar.SwitchMark.Set("DEMO",StatusColors.Muted);
            StatusBar.Run.Set(Paused ? "Ⅱ" : $"{GoodCount} OK   {NgCount} NG",StatusColors.Normal);
            StatusBar.Fault.Set(monitor.Alarm ? "ALARM" : "",StatusColors.Alarm);
            Project.GoodCount = GoodCount;
            Project.NgCount = NgCount;
            Project.PassRate = YieldRate;
            RaisePropertyChanged("");
            Redraw?.Invoke();
        }

        private readonly InspectionDemo executor = new InspectionDemo();
        private CancellationTokenSource cancellation;
        public bool Busy => cancellation != null;
        public bool Paused { get; private set; }
        public bool Continuous { get; set; }
        public void Stop() => cancellation?.Cancel();
        public void Pause() { if (Busy) Paused = !Paused; Refresh(); }

        public async Task RunAsync(bool single = false, bool material = false, bool repeat = false, bool nodeOnly = false)
        {
            if (Busy) { if (Paused) Pause(); return; }
            if (!IsProductionRunAllowed) { Log.Warning("Flow offline"); return; }
            var targets = Pins.Where(p => p.Enabled && (!single || p == Active) && (!material || p.PinType == Active?.PinType)).ToList();
            if (targets.Count == 0) return;
            var project = Project;
            var selected = SelectedWorkbenchNode;
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            DeviceMonitor.Instance.SetRunning(true);
            try
            {
                do
                {
                    var watch = Stopwatch.StartNew();
                    var run = new HistoryRun { RunIndex = 1, Time = DateTime.Now };
                    foreach (var p in targets) p.InspectStatus = PinInspectStatus.None;
                    foreach (var p in targets)
                    {
                        while (Paused) await Task.Delay(40, token);
                        var result = await executor.InspectAsync(p, RecipeFor(p), nodeOnly ? selected : null, token);
                        run.Pins.Add(result);
                        if (p != Active && p.PinType == Active?.PinType) InspectionDemo.Display(Active,Recipe);
                        project.InspectTime = watch.Elapsed.TotalSeconds;
                        Refresh();
                    }
                    project.CurrentBatch = (++project.BatchCount).ToString("D4");
                    var session = new HistorySession { SessionId = Guid.NewGuid().ToString("N"), CreatedAt = run.Time, RunCount = 1 };
                    session.Runs.Add(run);
                    project.History.Insert(0,session);
                    if (project.History.Count > 100) project.History.RemoveAt(100);
                    Log.Info($"{project.ProjectName}  #{project.CurrentBatch}  {YieldRate:F1}%");
                    if (repeat && Continuous) await Task.Delay(350,token);
                } while (repeat && Continuous);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { Log.Info("Stop"); }
            finally
            {
                cancellation.Dispose();
                cancellation = null;
                Paused = false;
                DeviceMonitor.Instance.SetRunning(false);
                if (IsFilterNg) Regroup();
                Refresh();
            }
        }
    }
}
