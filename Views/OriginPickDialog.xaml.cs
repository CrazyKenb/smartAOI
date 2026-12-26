using System.Windows;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{

    public partial class OriginPickDialog : Window
    {

        public enum SecondFeatureKind
        {

            None = 0,

            Circle2 = 1,

            EdgeX = 2,

            EdgeY = 3
        }

        public SecondFeatureKind SecondFeature { get; private set; } = SecondFeatureKind.None;

        public OriginPickDialog()
        {
            InitializeComponent();
        }

        private void BtnAxisCircle_Click(object sender, RoutedEventArgs e)
        {
            SecondFeature = SecondFeatureKind.Circle2;
            Finish();
        }

        private void BtnAxisEdgeX_Click(object sender, RoutedEventArgs e)
        {
            SecondFeature = SecondFeatureKind.EdgeX;
            Finish();
        }

        private void BtnAxisEdgeY_Click(object sender, RoutedEventArgs e)
        {
            SecondFeature = SecondFeatureKind.EdgeY;
            Finish();
        }

        private void Finish()
        {
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            SecondFeature = SecondFeatureKind.None;
            DialogResult = false;
            Close();
        }
    }
}
