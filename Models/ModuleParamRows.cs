using System;
using System.Collections.Generic;
using System.Globalization;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Utility;

namespace SmartAOI.Models
{

    public class ModuleParamRow : NotificationObject
    {
        private string _value;

        public string ModuleName { get; set; }
        public string ModuleType { get; set; }
        public string ParamName { get; set; }
        public string ParamType { get; set; }
        public bool IsChoice { get; set; }
        public List<string> Choices { get; set; }
        public List<WorkbenchChoiceItem> AtomicChoices { get; set; }
        public string Label { get; set; }
        public string Hint { get; set; }

        public bool IsReadOnly { get; set; }

        public string OriginalValue { get; set; }

        public string Value
        {
            get { return _value; }
            set { if (SetProperty(ref _value, value)) RaisePropertyChanged("IsChanged"); }
        }

        public string EditValue
        {
            get => Value;
            set
            {
                Value = value;
                if (IsChanged) RaisePropertyChanged(nameof(EditValue));
            }
        }

        public bool IsChanged
        {
            get
            {
                return !string.Equals((OriginalValue ?? "").Trim(), (_value ?? "").Trim(), StringComparison.Ordinal);
            }
        }

        public void SetValueSilently(string v)
        {
            _value = v;
            RaisePropertyChanged("Value");
            RaisePropertyChanged("IsChanged");
        }
    }
    public class ModuleParam3DRow : NotificationObject
    {
        private string _value;

        public int ModuleIndex { get; set; }
        public string ModuleIndexText { get; set; }
        public string ModuleName { get; set; }
        public string ModuleType { get; set; }
        public string ParamName { get; set; }
        public string ParamType { get; set; }
        public bool IsInput { get; set; }
        public bool IsKv { get; set; }
        public bool IsGlobal { get; set; }
        public bool IsReadOnly { get; set; }
        public bool IsChoice { get; set; }
        public List<string> Choices { get; set; }
        public string Label { get; set; }
        public string Hint { get; set; }
        public string OriginalValue { get; set; }

        public string Value
        {
            get { return _value; }
            set { if (SetProperty(ref _value, value)) RaisePropertyChanged("IsChanged"); }
        }

        public bool IsChanged
        {
            get
            {
                return !string.Equals((OriginalValue ?? "").Trim(), (_value ?? "").Trim(), StringComparison.Ordinal);
            }
        }

        public void SetValueSilently(string v)
        {
            _value = v;
            RaisePropertyChanged("Value");
            RaisePropertyChanged("IsChanged");
        }
    }
}
