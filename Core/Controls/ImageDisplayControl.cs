
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

using SmartAOI.Core.Localization;
namespace SmartAOI.Core.Controls
{
    public class ImageDisplayControl : TileImageViewer
    {
        public ImageDisplayControl()
        {

            OverlayDraw = ctx =>
            {
                var handler = DrawOverlays;
                if (handler != null) handler(ctx);
            };

            SelectionDraw = ctx =>
            {
                var handler = SelectionDrawOverlays;
                if (handler != null) handler(ctx);
                DrawRoiRubberBand(ctx);
                DrawAuxRoiEditor(ctx);
                DrawWindowRoiEditor(ctx);
                DrawBoxSelect(ctx);
                DrawMeasureLine(ctx);
            };

            TileClicked += OnTileClicked;
            ContextMenuRequested += OnContextMenuRequested;
            ViewChanged += (s, e) =>
            {
                var h = ImagePartChanged;
                if (h != null) h(this, EventArgs.Empty);
            };
        }

        public event Action ViewFovRequested;

        public event Action ExitFovViewRequested;

        public event Action<double, double> MoveToDetectPositionRequested;

        public event Action<double, double> ScanPositionRequested;



        public bool IsPinMode
        {
            get { return ShowPinChannel; }
            set { ShowPinChannel = value; }
        }

        public event EventHandler ImagePartChanged;

        public bool IsFovViewMode { get; set; }

        public bool IsOverlayVisible
        {
            get { return OverlayVisible; }
            set { OverlayVisible = value; }
        }

        public Action<OverlayDrawContext> DrawOverlays { get; set; }

        public Action<OverlayDrawContext> SelectionDrawOverlays { get; set; }

        public void RedrawStitchedImage()
        {
            Redraw();
        }

        public void RefreshOverlay()
        {
            InvalidateOverlay();
        }

        public void ShowSingleImage(System.Windows.Media.Imaging.BitmapSource bitmap)
        {
            int w = (bitmap != null && bitmap.PixelWidth > 0) ? bitmap.PixelWidth : 1;
            int h = (bitmap != null && bitmap.PixelHeight > 0) ? bitmap.PixelHeight : 1;

            SetGrid(1, 1, w, h);
            ClearTiles();
            if (bitmap != null) SetTile(0, bitmap);

            FitToWindow();
            InvalidateOverlay();
        }

        public event Action<double, double, bool> ImageClicked;

        private void OnTileClicked(double row, double col)
        {

            var clicked = ImageClicked;
            if (clicked != null)
            {
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
                clicked(row, col, ctrl);
            }
        }

        public bool IsContextMenuEnabled { get; set; } = true;

        private void OnContextMenuRequested(double row, double col)
        {
            if (!IsContextMenuEnabled) return;

            _menuImageRow = row;
            _menuImageCol = col;

            var menu = BuildContextMenu();

            menu.PlacementTarget = this;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        }

        public event Action<ContextMenu, double, double> ContextMenuBuilding;

        private double _menuImageRow;
        private double _menuImageCol;

        private ContextMenu BuildContextMenu()
        {
            var menu = new ContextMenu();

            if (IsFovViewMode)
            {
                var exitItem = new MenuItem { Header = Loc.T("S.Img.ExitFov") };
                exitItem.Click += (s, args) =>
                {
                    IsFovViewMode = false;
                    ExitFovViewRequested?.Invoke();
                };
                menu.Items.Add(exitItem);
            }
            else
            {
                var fovItem = new MenuItem { Header = Loc.T("S.Img.ViewFov") };
                fovItem.Click += (s, args) => ViewFovRequested?.Invoke();
                menu.Items.Add(fovItem);
            }

            menu.Items.Add(new Separator());

            var moveItem = new MenuItem { Header = Loc.T("S.Img.MoveHere") };
            moveItem.Click += (s, args) => MoveToDetectPositionRequested?.Invoke(_menuImageRow, _menuImageCol);
            menu.Items.Add(moveItem);

            var scanItem = new MenuItem { Header = Loc.T("S.Img.ScanHere") };
            scanItem.Click += (s, args) => ScanPositionRequested?.Invoke(_menuImageRow, _menuImageCol);
            menu.Items.Add(scanItem);

            var building = ContextMenuBuilding;
            if (building != null)
            {
                building(menu, _menuImageRow, _menuImageCol);
            }

            return menu;
        }

    }
}
