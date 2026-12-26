using SmartAOI.Core.Mock;
using SmartAOI.Models;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SmartAOI.Views
{
    public partial class MainWindow
    {
        private void BtnWbTreeAddSuite_Click(object s, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = btnWbAddSuite };
            void Option(string title, WorkbenchNodeKind kind)
            {
                var item = new MenuItem { Header = title };
                item.Click += (sender,args) => Model.AddSuite(title,kind);
                menu.Items.Add(item);
            }
            Option("2D",WorkbenchNodeKind.Suite2D);
            Option("2D • Circle",WorkbenchNodeKind.Suite2DCircleFind);
            Option("2D • Blob",WorkbenchNodeKind.Suite2DBlob);
            Option("3D",WorkbenchNodeKind.Suite3D);
            Option("3D • ROI",WorkbenchNodeKind.Suite3DPlaneRoi);
            menu.IsOpen = true;
        }
        private void BtnWbTreeAddWindow_Click(object s, RoutedEventArgs e) => Model.EditTree("window");
        private void BtnWbTreeDuplicate_Click(object s, RoutedEventArgs e) => Model.EditTree("copy");
        private void BtnWbTreeDelete_Click(object s, RoutedEventArgs e) => Model.EditTree("delete");
        private void BtnWbTreeMoveUp_Click(object s, RoutedEventArgs e) => Model.EditTree("up");
        private void BtnWbTreeMoveDown_Click(object s, RoutedEventArgs e) => Model.EditTree("down");
        private void BtnWbTreePromote_Click(object s, RoutedEventArgs e) => Model.EditTree("promote");
        private void BtnWbTreeDemote_Click(object s, RoutedEventArgs e) => Model.EditTree("demote");
        private async void BtnTestCurrentNode_Click(object s, RoutedEventArgs e) => await Model.RunAsync(single:true,nodeOnly:true);
        private async void BtnTestCurrentMaterial_Click(object s, RoutedEventArgs e) => await Model.RunAsync(material:true);
        private async void BtnTestAllComponents_Click(object s, RoutedEventArgs e) => await Model.RunAsync();
        private void BtnToggleLeftPane_Click(object s, RoutedEventArgs e)
        {
            Model.IsLeftPaneCollapsed = !Model.IsLeftPaneCollapsed;
            Model.Refresh();
        }
        private void BtnFilterAll_Click(object s, RoutedEventArgs e) => Filter(false);
        private void BtnFilterNg_Click(object s, RoutedEventArgs e) => Filter(true);
        private void Filter(bool ng)
        {
            Model.IsFilterNg = ng;
            Model.Regroup();
            Model.Refresh();
        }
        private void BtnJumpNextNg_Click(object s, RoutedEventArgs e)
        {
            var ng = Model.Pins.Where(p => p.InspectStatus == PinInspectStatus.Ng).ToList();
            if (ng.Count == 0) return;
            Model.Select(ng[(ng.IndexOf(Model.Active)+1)%ng.Count]);
            BoardOverlay.Focus(MainImageView,Model);
        }
        private void BtnLearnPattern_Click(object s, RoutedEventArgs e) => OpenTemplate();
        private void BtnOpenMaterialTemplate_Click(object s, RoutedEventArgs e) => OpenTemplate();
        private void BtnOpenRoiTemplate_Click(object s, RoutedEventArgs e) => OpenTemplate();
        private void OpenTemplate()
        {
            if (Model.Active == null || Model.Busy) return;
            var cfg = Model.Recipe.Template;
            var rect = BoardOverlay.Bounds(Model,Model.Active);
            cfg.SeedCx = rect.X+rect.Width/2;
            cfg.SeedCy = rect.Y+rect.Height/2;
            var dialog = new PatternTemplateDialog(cfg,i => FullImageManager.Board,
                Model.BoardWidth/FullImageManager.Width,Model.BoardWidth/FullImageManager.Width);
            if (ShowModal(dialog)) Model.Recipe.Template = dialog.Config;
        }
        private void BtnRestoreAuxRoi_Click(object s, RoutedEventArgs e)
        {
            Model.WbCircleUText = Model.WbCircleVText = Model.WbPlaneUText = Model.WbPlaneVText = "0";
            Model.WbCircleRwText = Model.WbCircleRhText = Model.WbPlaneRwText = Model.WbPlaneRhText = "1";
            Model.Refresh();
        }
        private void BtnBlobDark_Click(object s, RoutedEventArgs e) => SetGray("0","127");
        private void BtnBlobBright_Click(object s, RoutedEventArgs e) => SetGray("128","255");
        private void SetGray(string lower, string upper)
        {
            Model.WbBlobMinGrayText = lower; Model.WbBlobMaxGrayText = upper;
            Model.Refresh();
        }
        private void BtnApply3DParams_Click(object s, RoutedEventArgs e)
        {
            Model.SelectedWorkbenchNode.Parameters[0].Value = Model.Wb3DParamRows[0].Value;
            Model.Wb3DParamsStatus = "✓";
            Model.Refresh();
        }
        private void BtnLoad3DParams_Click(object s, RoutedEventArgs e)
        {
            Model.Wb3DParamRows[0].Value = Model.SelectedWorkbenchNode.Parameters[0].Value;
            Model.Wb3DParamsStatus = "Z";
            Model.Refresh();
        }
        private void BdCanvasPickHud_PreviewKeyDown(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) CancelPick();
        }
        private void SearchHudOptions_Changed(object s, EventArgs e)
        {
            if (IsLoaded && cmbSearchHudSort.SelectedIndex >= 0)
                Model.Recipe.Template.SortMode = (PatternSearchSortMode)cmbSearchHudSort.SelectedIndex;
        }
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (pick != null) CancelPick();
                MainImageView.EndWindowRoiEdit();
            }
            if (!(e.OriginalSource is TextBox) && !Model.IsReadOnlyMode)
            {
                if (e.Key == Key.Delete) DeletePins();
                if (e.Key == Key.M) Move(0,0);
                if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control && Model.Active != null)
                    CopyTo(Model.Active.BoardX, Model.Active.BoardY);
            }
            base.OnPreviewKeyDown(e);
        }
    }
}
