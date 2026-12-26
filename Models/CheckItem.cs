using System;
using System.Xml.Serialization;

namespace SmartAOI.Models
{

    public class CheckItem
    {

        public string Key { get; set; } = "";

        public double? Lower { get; set; }

        public double? Upper { get; set; }

        [XmlIgnore]
        public bool IsEmpty
        {
            get { return !Lower.HasValue && !Upper.HasValue; }
        }

        public CheckItem Clone()
        {
            return new CheckItem { Key = Key, Lower = Lower, Upper = Upper };
        }

        public override string ToString()
        {
            string lo = Lower.HasValue ? Lower.Value.ToString("F3") : "−∞";
            string hi = Upper.HasValue ? Upper.Value.ToString("F3") : "+∞";
            return string.Concat(Key, " [", lo, ", ", hi, "]");
        }
    }
}
