using System.Collections.Generic;
using SmartAOI.Core.Utility;

namespace SmartAOI.Models
{

    public class PinTypeParameter : NotificationObject
    {
        private string _label = "A";
        private double _focus;
        private double _xyTolerance;
        private double _idealOffsetX;
        private double _idealOffsetY;
        private double _heightTolerance;
        private double _idealHeight;
        private double _pinWidth;
        private double _widthTolerance;
        private double _pinThickness;
        private double _thicknessTolerance;

        public string Label { get => _label; set => SetProperty(ref _label, value); }
        public double Focus { get => _focus; set => SetProperty(ref _focus, value); }
        public double XyTolerance { get => _xyTolerance; set => SetProperty(ref _xyTolerance, value); }
        public double IdealOffsetX { get => _idealOffsetX; set => SetProperty(ref _idealOffsetX, value); }
        public double IdealOffsetY { get => _idealOffsetY; set => SetProperty(ref _idealOffsetY, value); }
        public double HeightTolerance { get => _heightTolerance; set => SetProperty(ref _heightTolerance, value); }
        public double IdealHeight { get => _idealHeight; set => SetProperty(ref _idealHeight, value); }

        public double PinWidth { get => _pinWidth; set => SetProperty(ref _pinWidth, value); }

        public double WidthTolerance { get => _widthTolerance; set => SetProperty(ref _widthTolerance, value); }

        public double PinThickness { get => _pinThickness; set => SetProperty(ref _pinThickness, value); }

        public double ThicknessTolerance { get => _thicknessTolerance; set => SetProperty(ref _thicknessTolerance, value); }

        public double CircleScoreLower { get; set; } = 60.0;

        public double CircleScoreUpper { get; set; } = 100.0;

        public RuleSet Rules { get; set; }

        private string _algo2D = "";

        public string Algo2D
        {
            get => _algo2D;
            set => SetProperty(ref _algo2D, value);
        }

        private float _searchMinScore = 0.60f;
        private int _searchMaxMatchNum = 50;
        private float _searchAngleStart = -180f;
        private float _searchAngleEnd = 180f;
        private int _searchEdgeThreshold = 0;
        private int _searchMinChainLen = 0;
        private int _searchFeatureScale = 0;
        private int _searchSpeedScale = 0;
        private bool _searchOnlySeedTile = false;
        private bool _searchAutoTune = true;

        public float SearchMinScore { get => _searchMinScore; set => SetProperty(ref _searchMinScore, value); }

        public int SearchMaxMatchNum { get => _searchMaxMatchNum; set => SetProperty(ref _searchMaxMatchNum, value); }

        public float SearchAngleStart { get => _searchAngleStart; set => SetProperty(ref _searchAngleStart, value); }

        public float SearchAngleEnd { get => _searchAngleEnd; set => SetProperty(ref _searchAngleEnd, value); }

        public int SearchEdgeThreshold { get => _searchEdgeThreshold; set => SetProperty(ref _searchEdgeThreshold, value); }

        public int SearchMinChainLen { get => _searchMinChainLen; set => SetProperty(ref _searchMinChainLen, value); }

        public int SearchFeatureScale { get => _searchFeatureScale; set => SetProperty(ref _searchFeatureScale, value); }

        public int SearchSpeedScale { get => _searchSpeedScale; set => SetProperty(ref _searchSpeedScale, value); }

        public bool SearchOnlySeedTile { get => _searchOnlySeedTile; set => SetProperty(ref _searchOnlySeedTile, value); }

        public bool SearchAutoTune { get => _searchAutoTune; set => SetProperty(ref _searchAutoTune, value); }

        public PatternSearchConfig SearchConfig { get; set; }

        public PatternSearchConfig MaterialConfig { get; set; }

    }
}
