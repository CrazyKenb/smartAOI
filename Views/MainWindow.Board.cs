using SmartAOI.Core.Controls;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Mock;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using SmartAOI.ViewModels;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SmartAOI.Views
{
    internal static class BoardOverlay
    {
        public static Rect Bounds(MainViewModel model, PinItem pin)
        {
            double sx = FullImageManager.Width / model.BoardWidth, sy = FullImageManager.Height / model.BoardHeight;
            return new Rect((pin.BoardX-pin.RoiWmm/2)*sx, (pin.BoardY-pin.RoiHmm/2)*sy, pin.RoiWmm*sx,pin.RoiHmm*sy);
        }
        public static void Focus(ImageDisplayControl viewer, MainViewModel model)
        {
            if (model.Active == null) return;
            var r = Bounds(model,model.Active);
            viewer.CenterOn(r.Y+r.Height/2,r.X+r.Width/2,Math.Max(350,r.Height*1.7),Math.Max(550,r.Width*1.7));
        }
        public static void Draw(OverlayDrawContext ctx, MainViewModel model, bool results = true)
        {
            ctx.SetFont("Consolas-25");
            ctx.SetColor("yellow");
            foreach (var mark in model.Project.RelocateTemplates)
            {
                double x = mark.MachineX * FullImageManager.Width / model.BoardWidth;
                double y = mark.MachineY * FullImageManager.Height / model.BoardHeight;
                ctx.DispCircle(y,x,Math.Max(6,mark.RadiusMm * FullImageManager.Width / model.BoardWidth));
                ctx.DispCross(y,x,24,0);
            }
            foreach (var pin in model.Pins)
            {
                bool selected = model.Selection.Contains(pin);
                if (model.IsIsolateCurrentComponent && !selected) continue;
                var r = Bounds(model,pin);
                string color = !pin.Enabled ? "gray" : !results ? "cyan" : pin.InspectStatus == PinInspectStatus.Ng ? "red" :
                    pin.InspectStatus == PinInspectStatus.Ok ? "green" : "cyan";
                ctx.SetColor(color);
                ctx.SetLineWidth(2);
                ctx.DispRectangle1(r.Top,r.Left,r.Bottom,r.Right);
                if (selected)
                {
                    ctx.SetColor("yellow");
                    ctx.DispRectangle1(r.Top-6,r.Left-6,r.Bottom+6,r.Right+6);
                }
                if (selected || pin.InspectStatus != PinInspectStatus.None)
                    ctx.DispText(r.Top-43,r.Left,pin.ComponentId + " " + pin.StatusBadgeText,color,"black");
            }
        }
    }

    public partial class MainWindow
    {
        private MainViewModel Model => _viewModel;
        private double X(double col) => col * Model.BoardWidth / FullImageManager.Width;
        private double Y(double row) => row * Model.BoardHeight / FullImageManager.Height;
        private PinItem Hit(double row,double col) => Model.Pins.LastOrDefault(p =>
            (!Model.IsIsolateCurrentComponent || Model.Selection.Contains(p)) && BoardOverlay.Bounds(Model,p).Contains(col,row));

        private void SetupCanvas()
        {
            var view = MainImageView;
            Model.PropertyChanged += (s,e) =>
            {
                if (view.IsWindowRoiEditMode && string.IsNullOrEmpty(e.PropertyName)) view.EndWindowRoiEdit();
            };
            view.DrawOverlays = context => BoardOverlay.Draw(context,Model);
            view.MousePositionChanged += (r,c) => Model.MouseAt(X(c),Y(r));
            view.ImageClicked += (r,c,ctrl) =>
            {
                var pin = Hit(r,c);
                if (pin == null) return;
                var keep = ctrl ? Model.Selection.ToArray() : null;
                Model.Select(pin,keep);
            };
            view.BoxSelected += (r1,c1,r2,c2) =>
            {
                var rect = new Rect(new Point(c1,r1),new Point(c2,r2));
                var pins = Model.Pins.Where(p => rect.IntersectsWith(BoardOverlay.Bounds(Model,p))).ToArray();
                if (pins.Length > 0) Model.Select(pins[0],pins);
            };
            view.CanDragSelectedAt = (r,c) => !Model.IsReadOnlyMode && Model.Selection.Contains(Hit(r,c));
            view.SelectedDragCompleted += (dr,dc) => Move(X(dc),Y(dr));
            view.RoiCompleted += (r1,c1,r2,c2) =>
            {
                var callback = pick;
                CancelPick();
                if (callback != null && Math.Abs(c1-c2)>1 && Math.Abs(r1-r2)>1)
                    callback(X((c1+c2)/2),Y((r1+r2)/2),X(Math.Abs(c1-c2)),Y(Math.Abs(r1-r2)));
            };
            view.RoiCancelled += CancelPick;
            view.WindowRoiCommitted += (u,v,w,h,angle,inner) =>
            {
                Model.WbWinRoiUText = u.ToString("F3");
                Model.WbWinRoiVText = v.ToString("F3");
                Model.WbWinRoiRwText = w.ToString("F3");
                Model.WbWinRoiRhText = h.ToString("F3");
                Model.WbWinAngleText = angle.ToString("F1");
                Model.WbWinInnerRatioText = inner.ToString("F2");
                view.EndWindowRoiEdit();
                Model.Refresh();
            };
            view.WindowRoiEditCancelled += view.EndWindowRoiEdit;
            view.MeasureModeChanged += OnMeasureModeChanged;
            view.MeasureCompleted += (r1,c1,r2,c2) => Log.Info($"{Math.Sqrt(Math.Pow(X(c1-c2),2)+Math.Pow(Y(r1-r2),2)):F3} mm");
            view.ContextMenuBuilding += CanvasMenu;
            view.ViewFovRequested += () => { BoardOverlay.Focus(view,Model); view.IsFovViewMode = true; };
            view.ExitFovViewRequested += () => { view.FitToWindow(); view.IsFovViewMode = false; };
            view.MoveToDetectPositionRequested += async (r,c) => await MockMotion.Instance.MoveToAndWaitOK(X(c),Y(r));
            view.ScanPositionRequested += async (r,c) => { Model.Select(Hit(r,c) ?? Model.Active); await Model.RunAsync(single:true); };
            view.ShowSingleImage(FullImageManager.Board);
        }

        private Action<double,double,double,double> pick;
        private void Pick(Action<double,double,double,double> action)
        {
            MainImageView.EndWindowRoiEdit();
            pick = action;
            txtCanvasPickHudPrompt.Text = Loc.T("S.Demo.Draw");
            bdCanvasPickHud.Visibility = Visibility.Visible;
            MainImageView.IsInMeasureMode = false;
            MainImageView.IsRoiPickMode = true;
            MainImageView.Focus();
        }
        private void CancelPick()
        {
            if (pick != null)
            {
                foreach (Window child in OwnedWindows)
                    if (!child.IsVisible && (child is EditMarkWindow || child is CustomOriginWindow)) child.Show();
            }
            pick = null;
            bdCanvasPickHud.Visibility = Visibility.Collapsed;
            MainImageView.IsRoiPickMode = false;
            MainImageView.ClearRoi();
        }

        private void CanvasMenu(ContextMenu menu, double row, double col)
        {
            var hit = Hit(row,col);
            if (hit != null && !Model.Selection.Contains(hit)) Model.Select(hit);
            void Add(string key, Action action)
            {
                var item = new MenuItem { Header = Loc.T(key) };
                item.Click += (s,e) => action();
                menu.Items.Add(item);
            }
            menu.Items.Add(new Separator());
            Add("S.Sub.toggle_edit", () => { if (!Model.IsEditMode) ToggleEdit(); });
            if (Model.IsReadOnlyMode) return;
            Add("S.Sub.add_pin", AddPin);
            if (Model.Active == null) return;
            if (Model.IsAtomicWindowSelected) Add("S.Demo.Region", EditRegion);
            Add("S.Demo.Move", () => Move(0,0));
            Add("S.Demo.Copy", () => CopyTo(X(col),Y(row)));
            Add("S.PinArray.Title", ArrayCopy);
            Add("S.Demo.Draw", () => Pick((x,y,w,h) =>
            {
                var p = Model.Active;
                if (p == null) return;
                p.BoardX = x; p.BoardY = y; p.RoiWmm = w; p.RoiHmm = h;
                p.InspectStatus = PinInspectStatus.None;
                Model.Refresh();
            }));
            Add("S.Sub.delete_pin", DeletePins);
        }

        private void EditRegion()
        {
            var r = BoardOverlay.Bounds(Model, Model.Active);
            var kind = Model.WbWinShape == "Ring" ? Core.Inspection.RoiShapeKind.Annulus :
                Model.WbWinShape == "Circle" ? Core.Inspection.RoiShapeKind.Circle : Core.Inspection.RoiShapeKind.Rect;
            double Number(string text, double fallback) =>
                double.TryParse(text,out var v) && Math.Abs(v) < 1000 ? v : fallback;
            MainImageView.BeginWindowRoiEdit(kind, r.Top+r.Height/2, r.Left+r.Width/2, r.Width,r.Height,
                Number(Model.WbWinRoiUText,0), Number(Model.WbWinRoiVText,0),
                Number(Model.WbWinRoiRwText,0.8), Number(Model.WbWinRoiRhText,0.8),
                Number(Model.WbWinAngleText,0), Number(Model.WbWinInnerRatioText,0.5));
        }

        private int NextId => Model.Pins.Select(p => p.RoiId).DefaultIfEmpty().Max()+1;
        private void AddPin()
        {
            if (Model.Busy) return;
            if (!Model.IsEditMode) ToggleEdit();
            var dialog = new AddPinWindow(Model.Pins.Select(p => p.PinType).Distinct(),Model.Active?.PinType,(type,panel,sub) => NextId);
            if (!ShowModal(dialog)) return;
            Pick((x,y,w,h) =>
            {
                var pin = new PinItem
                {
                    ComponentId = dialog.ComponentId, PinType = dialog.PinType, ComponentType = dialog.ComponentType,
                    PanelIndex = dialog.PanelIndex, SubBoardIndex = dialog.SubBoardIndex, AngleDeg = dialog.AngleDeg,
                    BoardX = x, BoardY = y, RoiWmm = w, RoiHmm = h, Enabled = true, GridIndex = 0, SeqNo = NextId, RoiId = NextId
                };
                Model.Pins.Add(pin);
                PinsChanged(pin);
                if (dialog.CopyToSubBoard) ArrayCopy();
            });
        }

        private void PinsChanged(PinItem pin)
        {
            Model.Regroup();
            Model.Select(pin);
            UpdateViewToolbar();
        }
        private void CopyTo(double x, double y)
        {
            if (Model.Active == null || Model.IsReadOnlyMode) return;
            var p = Model.Active.Copy(NextId);
            if (BoardOverlay.Bounds(Model,p).Contains(x*FullImageManager.Width/Model.BoardWidth,y*FullImageManager.Height/Model.BoardHeight))
                x = p.BoardX + p.RoiWmm + 1 < Model.BoardWidth ? p.BoardX+p.RoiWmm+1 : p.BoardX-p.RoiWmm-1;
            p.BoardX = Math.Max(0, Math.Min(x,Model.BoardWidth));
            p.BoardY = Math.Max(0, Math.Min(y,Model.BoardHeight));
            p.SeqNo = p.RoiId;
            p.ComponentId = p.PinType + p.RoiId;
            Model.Pins.Add(p);
            PinsChanged(p);
        }
        private void ArrayCopy()
        {
            var seed = Model.Active;
            if (seed == null || Model.IsReadOnlyMode) return;
            var dialog = new ArrayCopyDialog(seed.PinType,seed.ComponentId,Model.Selection.Count);
            if (!ShowModal(dialog)) return;
            if ((long)dialog.Rows*dialog.Cols*Model.Selection.Count > 2000) { Log.Warning("Max 2000 ROI"); return; }
            double angle = -dialog.AngleDeg*Math.PI/180;
            int id = NextId;
            foreach (var p in Model.Selection)
            for (int y=0; y<dialog.Rows; y++)
            for (int x=0; x<dialog.Cols; x++)
            {
                int cell = y*dialog.Cols+x;
                if (cell == 0) continue;
                var copy = p.Copy(id);
                copy.BoardX += dialog.PitchX*x*Math.Cos(angle)-dialog.PitchY*y*Math.Sin(angle);
                copy.BoardY += dialog.PitchY*y*Math.Cos(angle)+dialog.PitchX*x*Math.Sin(angle);
                if (copy.BoardX<0 || copy.BoardX>Model.BoardWidth || copy.BoardY<0 || copy.BoardY>Model.BoardHeight ||
                    Model.Pins.Any(other => Math.Abs(copy.BoardX-other.BoardX)<0.01 && Math.Abs(copy.BoardY-other.BoardY)<0.01)) continue;
                var identity = ArrayCopyIdentity.ResolveTarget(dialog.CopyMode,p.PanelIndex,p.SubBoardIndex,p.SeqNo,p.ComponentId,cell,dialog.SubBoardStep,cell);
                copy.ComponentId = identity.ComponentId;
                if (Model.Pins.Any(existing => existing.PanelIndex == identity.PanelIndex &&
                    existing.SubBoardIndex == identity.SubBoardIndex && existing.ComponentId == copy.ComponentId))
                    copy.ComponentId = p.PinType + id;
                copy.PanelIndex = identity.PanelIndex;
                copy.SubBoardIndex = identity.SubBoardIndex; copy.SeqNo = identity.SeqNo;
                id++;
                Model.Pins.Add(copy);
            }
            PinsChanged(seed);
        }

        private void Move(double dx, double dy)
        {
            if (Model.IsReadOnlyMode || Model.Active == null) return;
            var dialog = new MovePinDialog(dx,dy,Model.Selection.Count);
            if (!ShowModal(dialog)) return;
            var pins = Model.Pins.Where(p => dialog.MoveScope == PinMoveScope.Selected ? Model.Selection.Contains(p) :
                dialog.MoveScope != PinMoveScope.SameMaterial || p.PinType == Model.Active.PinType).ToList();
            dx = dialog.DeltaXMm; dy = dialog.DeltaYMm;
            if (pins.Any(p => p.BoardX+dx < 0 || p.BoardY+dy < 0 || p.BoardX+dx > Model.BoardWidth || p.BoardY+dy > Model.BoardHeight))
            { Log.Warning("ROI ∉ PCB"); return; }
            foreach (var p in pins)
            {
                p.BoardX += dx;
                p.BoardY += dy;
                p.InspectStatus = PinInspectStatus.None;
            }
            if (dialog.MoveScope == PinMoveScope.AllPinsAndMarkOrigin)
            {
                Model.Project.OriginMachineX += dx; Model.Project.OriginMachineY += dy;
                foreach (var mark in Model.Project.RelocateTemplates) { mark.MachineX += dx; mark.MachineY += dy; }
            }
            Model.Refresh();
        }

        private void DeletePins()
        {
            if (Model.Busy || Model.Active == null) return;
            if (MessageBox.Show(this,Loc.T("S.Sub.delete_pin")+" × "+Model.Selection.Count+" ?", "SmartAOI",MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            Model.Pins.RemoveAll(Model.Selection.Contains);
            PinsChanged(Model.Pins.FirstOrDefault());
        }
        private void ShowMaterial(int index)
        {
            var type = Model.Pins.Select(p => p.PinType).Distinct().ElementAtOrDefault(index);
            var pins = Model.Pins.Where(p => p.PinType == type).ToArray();
            Model.Select(pins.FirstOrDefault(),pins);
            BoardOverlay.Focus(MainImageView,Model);
        }

        private void TvPinList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var item = e.OriginalSource as DependencyObject;
            while (item is Visual && !(item is TreeViewItem)) item = VisualTreeHelper.GetParent(item);
            if (item is TreeViewItem node) node.IsSelected = true;
        }
        private void TvPinList_SelectedItemChanged(object s, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is PinItem p) { Model.Select(p); MainImageView.PanToImagePoint(p.BoardY/Model.BoardHeight*1200,p.BoardX/Model.BoardWidth*1920); }
            if (e.NewValue is FilteredPinGroup group) Model.Select(group.Items.FirstOrDefault(),group.Items);
        }
        private void TvPinList_SelAll_Click(object s, RoutedEventArgs e) => Model.Select(Model.Pins.FirstOrDefault(),Model.Pins);
        private void TvPinList_SelClear_Click(object s, RoutedEventArgs e) => Model.Select(null);
        private void TvPinList_SelSameType_Click(object s, RoutedEventArgs e) => Model.Select(Model.Active, Model.Pins.Where(p => p.PinType == Model.Active?.PinType));
        private void TvPinList_ArrayCopy_Click(object s, RoutedEventArgs e) => ArrayCopy();
        private void TvPinList_Delete_Click(object s, RoutedEventArgs e) => DeletePins();
        private void TvPinList_StopInspect_Click(object s, RoutedEventArgs e) => SetEnabled(false);
        private void TvPinList_ResumeInspect_Click(object s, RoutedEventArgs e) => SetEnabled(true);
        private void SetEnabled(bool enabled)
        {
            if (Model.Busy) return;
            foreach (var pin in Model.Selection) { pin.Enabled = enabled; pin.InspectStatus = PinInspectStatus.None; }
            Model.Regroup();
            Model.Refresh();
        }
        private void TvPinList_GroupRule_Click(object s, RoutedEventArgs e)
        {
            if (!Model.Busy && Model.Active != null && ShowModal(new PinRuleDialog(Model.Recipe))) Model.Refresh();
        }
        private void TvPinList_Group3DParams_Click(object s, RoutedEventArgs e)
        {
            if (!Model.IsEditMode) ToggleEdit();
            Model.SelectedWorkbenchNode = Model.Recipe.Nodes.FirstOrDefault(n => n.Kind == WorkbenchNodeKind.Suite3D);
        }
        private void TvPinList_PatternSearch_Click(object s, RoutedEventArgs e) => OpenTemplate();
    }
}
