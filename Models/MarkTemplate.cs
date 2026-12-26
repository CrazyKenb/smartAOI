using System;
using System.Xml.Serialization;

namespace SmartAOI.Models
{

    [Serializable]
    public class MarkTemplate
    {

        public const string RoleOrigin1 = "Origin1";

        public const string RoleOrigin2 = "Origin2";

        public const string RoleMark1 = "Mark1";

        public const string RoleMark2 = "Mark2";

        public const string TypeCircle = "Circle";

        public const string TypeEdge = "Edge";

        public const string AxisX = "X";

        public const string AxisY = "Y";

        public string Role { get; set; } = "";

        public string Type { get; set; } = TypeCircle;

        public string AxisRole { get; set; } = "";

        public double MachineX { get; set; } = 0;

        public double MachineY { get; set; } = 0;

        public double RadiusMm { get; set; } = 0;

        public int GridIndex { get; set; } = -1;

        public double RoiOffsetXMm { get; set; } = 0;

        public double RoiOffsetYMm { get; set; } = 0;

        public double RoiWMm { get; set; } = 0;

        public double RoiHMm { get; set; } = 0;

        [XmlIgnore]
        public bool IsValid
        {
            get
            {
                if (string.IsNullOrEmpty(Role) || RoiWMm <= 0 || RoiHMm <= 0) return false;
                if (Type == TypeCircle) return RadiusMm > 0;
                if (Type == TypeEdge)
                    return string.Equals(AxisRole, AxisX, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(AxisRole, AxisY, StringComparison.OrdinalIgnoreCase);
                return false;
            }
        }

        public MarkTemplate Clone()
        {
            return (MarkTemplate)MemberwiseClone();
        }
    }
}
