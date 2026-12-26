using System;
using System.Xml.Serialization;

namespace SmartAOI.Models
{
    [Serializable]
    public class ProjectData
    {
        [Newtonsoft.Json.JsonIgnore]
        public System.Collections.Generic.List<HistorySession> History { get; } = new System.Collections.Generic.List<HistorySession>();
        public System.Collections.Generic.Dictionary<string, Core.Mock.DemoRecipe> Recipes { get; set; } = new System.Collections.Generic.Dictionary<string, Core.Mock.DemoRecipe>();
        public string Size => Pins.Count + " ROI";

        public string ProjectName { get; set; } = "新方案";
        public string ProjectPath { get; set; } = "";
        public DateTime CreateTime { get; set; } = DateTime.Now;

        public System.Collections.Generic.List<PinItem> Pins { get; set; }
            = new System.Collections.Generic.List<PinItem>();
        public DateTime ModifyTime { get; set; } = DateTime.Now;
        public string Remark { get; set; } = "";

        public double BoardWidth { get; set; } = 200;
        public double BoardHeight { get; set; } = 200;
        public double FovWidth { get; set; } = 50;
        public double FovHeight { get; set; } = 50;
        public double Overlap { get; set; } = 0.1;

        public bool HasGrabOrigin { get; set; } = false;

        public double GrabOriginX { get; set; } = 0;

        public double GrabOriginY { get; set; } = 0;

        public int SubBoardCount { get; set; } = 0;
        public PinTypeParameter[] PinTypeParams { get; set; } = new PinTypeParameter[0];

        public double BoardFocus { get; set; } = 0;
        public double CameraExposureTime { get; set; } = 10000;

        public bool HasCustomOrigin { get; set; } = false;

        public string OriginType { get; set; } = "";

        public double OriginMachineX { get; set; } = 0;

        public double OriginMachineY { get; set; } = 0;

        public double OriginAxisDeg { get; set; } = 0;

        public string OriginAxisType { get; set; } = "Horizontal";

        public int OriginGridIndex { get; set; } = -1;

        public double OriginRadiusMm { get; set; } = 0;

        public MarkTemplate[] RelocateTemplates { get; set; } = new MarkTemplate[0];

        public MarkTemplate GetRelocateTemplate(string role)
        {
            if (RelocateTemplates == null || string.IsNullOrEmpty(role)) return null;
            for (int i = 0; i < RelocateTemplates.Length; i++)
            {
                var t = RelocateTemplates[i];
                if (t != null && t.Role == role) return t;
            }
            return null;
        }

        public void SetRelocateTemplate(MarkTemplate tpl)
        {
            if (tpl == null || string.IsNullOrEmpty(tpl.Role)) return;

            var list = new System.Collections.Generic.List<MarkTemplate>(
                RelocateTemplates ?? new MarkTemplate[0]);
            int idx = list.FindIndex(x => x != null && x.Role == tpl.Role);
            if (idx >= 0) list[idx] = tpl; else list.Add(tpl);
            RelocateTemplates = list.ToArray();
        }

        public void RemoveRelocateTemplate(string role)
        {
            if (RelocateTemplates == null || string.IsNullOrEmpty(role)) return;

            var list = new System.Collections.Generic.List<MarkTemplate>(RelocateTemplates);
            int removed = list.RemoveAll(x => x == null || x.Role == role);
            if (removed > 0) RelocateTemplates = list.ToArray();
        }

        [XmlIgnore]
        public bool RelocateTemplatesReady
        {
            get
            {
                return GetRelocateTemplate(MarkTemplate.RoleOrigin1) != null
                    && GetRelocateTemplate(MarkTemplate.RoleOrigin1).IsValid
                    && GetRelocateTemplate(MarkTemplate.RoleOrigin2) != null
                    && GetRelocateTemplate(MarkTemplate.RoleOrigin2).IsValid
                    && GetRelocateTemplate(MarkTemplate.RoleMark1) != null
                    && GetRelocateTemplate(MarkTemplate.RoleMark1).IsValid
                    && GetRelocateTemplate(MarkTemplate.RoleMark2) != null
                    && GetRelocateTemplate(MarkTemplate.RoleMark2).IsValid;
            }
        }

        public double LightChannel1 { get; set; } = 128;
        public double LightChannel2 { get; set; } = 128;
        public double LightChannel3 { get; set; } = 128;
        public double LightChannel4 { get; set; } = 128;
        public bool LightOn1 { get; set; } = true;
        public bool LightOn2 { get; set; } = true;
        public bool LightOn3 { get; set; } = true;
        public bool LightOn4 { get; set; } = true;

        public string CurrentSide { get; set; } = "正面";
        public string CurrentTrack { get; set; } = "轨道1";
        public string MainBarcode { get; set; } = "0";
        public string SubBarcode { get; set; } = "0";
        public string CurrentBatch { get; set; } = "0";
        public int BatchCount { get; set; } = 0;

        public double PassRate { get; set; } = 0;
        public double InspectTime { get; set; } = 0;
        public double BoardTime { get; set; } = 0;
        public double FalseRate { get; set; } = 0;
        public double DefectRate { get; set; } = 0;
        public double BatchPassRate { get; set; } = 0;
        public int GoodCount { get; set; } = 0;
        public int NgCount { get; set; } = 0;

        public double YieldRate => (GoodCount + NgCount) > 0
            ? (double)GoodCount / (GoodCount + NgCount) * 100 : 0;
    }
}