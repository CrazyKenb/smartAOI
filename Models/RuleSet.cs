using System.Collections.Generic;
using System.Xml.Serialization;

namespace SmartAOI.Models
{

    public class RuleSet
    {

        public List<CheckItem> Items { get; set; } = new List<CheckItem>();

        public bool? Invert { get; set; }

        public bool? ExpectEmpty { get; set; }

        [XmlIgnore]
        public bool HasItems
        {
            get { return Items != null && Items.Count > 0; }
        }

        [XmlIgnore]
        public int Count
        {
            get { return Items == null ? 0 : Items.Count; }
        }

        public CheckItem Find(string key)
        {
            if (Items == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != null && Items[i].Key == key) return Items[i];
            }
            return null;
        }

        public RuleSet Clone()
        {
            var copy = new RuleSet { Invert = Invert, ExpectEmpty = ExpectEmpty };
            if (Items != null)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Items[i] != null) copy.Items.Add(Items[i].Clone());
                }
            }
            return copy;
        }
    }
}
