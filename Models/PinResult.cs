namespace SmartAOI.Models
{
    public sealed class PinResult
    {
        public string ComponentId { get; set; }
        public string PinType { get; set; }
        public string Result { get; set; }
        public string DiffX { get; set; }
        public string DiffY { get; set; }
        public string DiffR { get; set; }
        public string OcrText { get; set; }
        public string AtomicFailureSummary { get; set; }
        public int RoiId { get; set; }
        public int PinIndex { get; set; }
        public int DetectIndex { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double PadX { get; set; }
        public double PadY { get; set; }
        public double H { get; set; }
        public double PinW { get; set; }
        public double PinH { get; set; }
        public double PinAng { get; set; }
    }
}
