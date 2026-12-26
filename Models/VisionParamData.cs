using System;

namespace SmartAOI.Models
{

    public class VisionParamData
    {

        public bool CircleOverrideEnable { get; set; } = false;

        public int CircleEdgeThresh { get; set; } = 5;

        public int CircleEdgePolarity { get; set; } = 1;

        public int CircleEdgeWidth { get; set; } = 2;

        public int CircleProLength { get; set; } = 5;

        public int CircleRadNum { get; set; } = 30;

        public int CircleFitFun { get; set; } = 2;

        public int CircleRejectDist { get; set; } = 5;

        public int CircleRejectNum { get; set; } = 0;

        public bool CircleRadiusLimitEnable { get; set; } = false;

        public int CircleParamRev { get; set; } = 1;

        public void ResetCircleToDefault()
        {

            CircleOverrideEnable = false;
            CircleEdgeThresh = 5;
            CircleEdgePolarity = 1;
            CircleEdgeWidth = 2;
            CircleProLength = 5;
            CircleRadNum = 30;
            CircleFitFun = 2;
            CircleRejectDist = 5;
            CircleRejectNum = 0;
            CircleRadiusLimitEnable = false;
            CircleParamRev = 1;
        }
    }
}
