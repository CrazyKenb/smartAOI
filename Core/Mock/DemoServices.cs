using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SmartAOI.Core.Utility
{
    public static class Log
    {
        public static readonly Queue<string> Entries = new Queue<string>();
        public static event Action<string> Added;
        public static void Info(string message, string source = null)
        {
            string entry = $"{DateTime.Now:HH:mm:ss} {source} {message}";
            lock (Entries)
            {
                if (Entries.Count == 200) Entries.Dequeue();
                Entries.Enqueue(entry);
            }
            Added?.Invoke(entry);
        }
        public static void Warning(string message, string source = null) => Info(message, source);
        public static void Error(string message, string source = null) => Info(message, source);
        public static void Exception(Exception ex, string source = null) => Error(ex.Message, source);
    }
}

namespace SmartAOI.Core.Mock
{
    public enum PinMoveScope { Selected, SameMaterial, AllPins, AllPinsAndMarkOrigin }

    public sealed class SysParam
    {
        public static SysParam Instance { get; } = new SysParam();
        public SysParamData Data { get; } = new SysParamData();
        public string CurrentTheme { get => Data.CurrentTheme; set => Data.CurrentTheme = value; }
        public string Language { get => Data.Language; set => Data.Language = value; }
        public int LightSourceChannelCount => Data.LightSourceChannelCount;
        public string LightSourceChannel => Data.LightSourceChannel;
        public int LightSourceSpeedFactor => Data.LightSourceSpeedFactor;
    }

    public sealed class VisionParam
    {
        public static VisionParam Instance { get; } = new VisionParam();
        public VisionParamData Data { get; } = new VisionParamData();
    }

    public readonly struct LightChannelState
    {
        public readonly int Brightness;
        public readonly bool On;
        public LightChannelState(int brightness, bool on)
        {
            Brightness = Math.Max(0, Math.Min(255, brightness));
            On = on;
        }
    }

    public sealed class LightSourceController
    {
        public static LightSourceController Instance { get; } = new LightSourceController();
        public double Exposure { get; set; } = 10000;
        public bool IsOpen { get; private set; } = true;
        public string PortName { get; private set; } = "Demo";
        public LightChannelState[] Channels { get; } = Enumerable.Repeat(new LightChannelState(128, true), 4).ToArray();
        public bool Open(string name, int rate) { PortName = name; return IsOpen = true; }
        public void Close() => IsOpen = false;
        public void SetChannelCount(int count) => SysParam.Instance.Data.LightSourceChannelCount = count;
        public void SetAll(params LightChannelState[] states)
        {
            if (IsOpen) Array.Copy(states, Channels, Math.Min(states.Length, Channels.Length));
        }
    }

    public sealed class ProjectManager
    {
        public static ProjectManager Instance { get; } = new ProjectManager();
        public ObservableCollection<ProjectData> Projects { get; } = new ObservableCollection<ProjectData>();
        public ProjectData CurrentProject { get; private set; }
        public string CurrentProjectPath => CurrentProject.ProjectPath;
        public List<HistorySession> History => CurrentProject.History;
        public event Action Changed;
        private ProjectManager() => Create("Demo_PCB_Sample", 160, 100);

        public void Create(string name, double width, double height)
        {
            var settings = SysParam.Instance.Data;
            var project = new ProjectData
            {
                ProjectName = name, BoardWidth = width, BoardHeight = height,
                ProjectPath = "memory/" + name, Remark = "SmartAOI · PCB", SubBoardCount = 1,
                BoardFocus = settings.DefaultBoardFocus,
                LightChannel1 = SysParamData.ClampLight(settings.DefaultLowerLight),
                LightChannel2 = SysParamData.ClampLight(settings.DefaultUpperLight),
                LightChannel3 = SysParamData.ClampLight(settings.DefaultLightCh3),
                LightChannel4 = SysParamData.ClampLight(settings.DefaultLightCh4),
                Pins = FullImageManager.CreatePins(width, height)
            };
            Projects.Add(project);
            Open(project);
        }

        public void Open(ProjectData project)
        {
            CurrentProject = project;
            var lights = LightSourceController.Instance;
            lights.Exposure = project.CameraExposureTime;
            lights.SetAll(new LightChannelState((int)project.LightChannel1,project.LightOn1),
                new LightChannelState((int)project.LightChannel2,project.LightOn2),
                new LightChannelState((int)project.LightChannel3,project.LightOn3),
                new LightChannelState((int)project.LightChannel4,project.LightOn4));
            Changed?.Invoke();
        }

        public void SaveCopy(string name)
        {
            var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<ProjectData>(
                Newtonsoft.Json.JsonConvert.SerializeObject(CurrentProject),
                new Newtonsoft.Json.JsonSerializerSettings { ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace });
            copy.ProjectName = name;
            copy.ProjectPath = "memory/" + name;
            copy.ModifyTime = DateTime.Now;
            Projects.Add(copy);
            Open(copy);
        }
    }
}
