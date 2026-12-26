using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SmartAOI.Models
{

    public class HistoryRun
    {
        public int RunIndex { get; set; }
        public DateTime Time { get; set; }
        public List<PinResult> Pins { get; set; } = new List<PinResult>();
    }

    public class HistorySession
    {
        public string SessionId { get; set; }
        public DateTime CreatedAt { get; set; }

        public int RunCount { get; set; }
        public List<HistoryRun> Runs { get; set; } = new List<HistoryRun>();
    }

    public class HistoryRow
    {
        public int Seq { get; set; }
        public string ComponentId { get; set; }
        public string RoiId { get; set; }
        public string Kind { get; set; }
        public string Pos { get; set; }
        public string X { get; set; }
        public string Y { get; set; }
        public string PadX { get; set; }
        public string PadY { get; set; }

        public List<string> Dx { get; set; } = new List<string>();
        public List<string> Dy { get; set; } = new List<string>();
        public List<string> Dr { get; set; } = new List<string>();
        public List<string> H { get; set; } = new List<string>();
        public List<string> PinW { get; set; } = new List<string>();
        public List<string> PinH { get; set; } = new List<string>();
        public List<string> Ang { get; set; } = new List<string>();
        public List<string> Result { get; set; } = new List<string>();
        public List<string> Ocr { get; set; } = new List<string>();
        public List<string> Failure { get; set; } = new List<string>();
    }

    public sealed class RoundColumnDef
    {
        public string Header { get; private set; }
        public string Path { get; private set; }
        public Func<HistoryRow, List<string>> Values { get; private set; }
        public bool Numeric { get; private set; }

        public RoundColumnDef(string header, string path, Func<HistoryRow, List<string>> values, bool numeric)
        {
            Header = header;
            Path = path;
            Values = values;
            Numeric = numeric;
        }
    }

    public static class HistoryTable
    {
        public const string SessionFileName = "Session.json";
        public const string ResultFileName = "DetectResults.json";

        private const string MissingCell = "-";

        public static readonly RoundColumnDef[] RoundColumns =
        {
            new RoundColumnDef("dx",     "Dx",     r => r.Dx,     true),
            new RoundColumnDef("dy",     "Dy",     r => r.Dy,     true),
            new RoundColumnDef("dr",     "Dr",     r => r.Dr,     true),
            new RoundColumnDef("h",      "H",      r => r.H,      true),
            new RoundColumnDef("pinW",   "PinW",   r => r.PinW,   true),
            new RoundColumnDef("pinH",   "PinH",   r => r.PinH,   true),
            new RoundColumnDef("ang",    "Ang",    r => r.Ang,    true),
            new RoundColumnDef("result", "Result", r => r.Result, false),
            new RoundColumnDef("OCR", "Ocr", r => r.Ocr, false),
            new RoundColumnDef("NG detail", "Failure", r => r.Failure, false),
        };

        public static List<HistoryRow> BuildRows(HistorySession session)
        {
            var rows = new List<HistoryRow>();
            if (session == null || session.Runs.Count == 0) return rows;

            var firstByRoi = new Dictionary<int, PinResult>();
            var rounds = new List<Dictionary<int, PinResult>>(session.Runs.Count);
            foreach (var run in session.Runs)
            {
                var byRoi = new Dictionary<int, PinResult>(run.Pins.Count);
                foreach (var pin in run.Pins)
                {
                    if (pin == null || pin.RoiId <= 0 || byRoi.ContainsKey(pin.RoiId)) continue;
                    byRoi.Add(pin.RoiId, pin);
                    if (!firstByRoi.ContainsKey(pin.RoiId)) firstByRoi.Add(pin.RoiId, pin);
                }
                rounds.Add(byRoi);
            }

            int seq = 0;
            foreach (var refPin in firstByRoi.Values.OrderBy(p => p.DetectIndex).ThenBy(p => p.RoiId))
            {
                var row = new HistoryRow
                {
                    Seq = ++seq,
                    ComponentId = refPin.ComponentId,
                    RoiId = refPin.RoiId.ToString(),
                    Kind = string.IsNullOrEmpty(refPin.PinType) ? "A" : refPin.PinType,
                    Pos = $"{refPin.DetectIndex}/{refPin.PinIndex}",
                    X = refPin.X.ToString("F3"),
                    Y = refPin.Y.ToString("F3"),
                    PadX = refPin.PadX.ToString("F3"),
                    PadY = refPin.PadY.ToString("F3"),
                };

                foreach (var round in rounds)
                {
                    if (!round.TryGetValue(refPin.RoiId, out var hit))
                    {
                        AddMissing(row);
                        continue;
                    }
                    row.Dx.Add(Text(hit.DiffX));
                    row.Dy.Add(Text(hit.DiffY));
                    row.Dr.Add(Text(hit.DiffR));
                    row.H.Add(Height(hit));
                    row.PinW.Add(Measure(hit.PinW));
                    row.PinH.Add(Measure(hit.PinH));
                    row.Ang.Add(hit.PinAng.ToString("F2"));
                    row.Result.Add(Outcome(hit));
                    row.Ocr.Add(Text(hit.OcrText));
                    row.Failure.Add(Text(hit.AtomicFailureSummary));
                }

                rows.Add(row);
            }
            return rows;
        }

        private static void AddMissing(HistoryRow row)
        {
            foreach (var def in RoundColumns)
                def.Values(row).Add(MissingCell);
        }

        private static string Text(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? MissingCell : value;
        }

        private static string Height(PinResult pin)
        {
            if (pin == null) return MissingCell;
            return pin.H == 0 ? MissingCell : pin.H.ToString("F3");
        }

        private static string Measure(double value)
        {
            return value == 0 ? MissingCell : value.ToString("F3");
        }

        private static string Outcome(PinResult pin)
        {
            if (pin == null) return MissingCell;
            return string.IsNullOrWhiteSpace(pin.Result) ? MissingCell : pin.Result;
        }

        public static void ExportCsv(HistorySession session, List<HistoryRow> rows, string csvPath,
                                     string projectName, string sessionTitle)
        {
            int runCount = session.Runs.Count;

            using (var sw = new StreamWriter(csvPath, false, new UTF8Encoding(true)))
            {
                sw.WriteLine($"# 方案,{CsvCell(projectName)}");
                sw.WriteLine($"# 会话,{CsvCell(sessionTitle)}");
                sw.WriteLine($"# 轮次,{string.Join("|", session.Runs.Select(r => $"{r.RunIndex}:{r.Time:HH:mm:ss}"))}");

                int mid = runCount > 0 ? runCount / 2 : 0;
                var head = new StringBuilder("#,componentId,roiId,kind,Pos,X,Y,padX,padY");
                foreach (var def in RoundColumns)
                    for (int i = 0; i < runCount; i++)
                        head.Append(',').Append(i == mid ? def.Header : "");
                sw.WriteLine(head.ToString());

                foreach (var r in rows)
                {
                    var line = new StringBuilder(CsvCell(r.Seq.ToString()));
                    foreach (var value in new[] { r.ComponentId, r.RoiId, r.Kind, r.Pos, r.X, r.Y, r.PadX, r.PadY })
                        line.Append(',').Append(CsvCell(value));
                    foreach (var def in RoundColumns)
                    {
                        var values = def.Values(r);
                        for (int i = 0; i < runCount; i++)
                            line.Append(',').Append(CsvCell(At(values, i)));
                    }
                    sw.WriteLine(line.ToString());
                }
            }
        }

        private static readonly char[] CsvSpecial = { ',', '"', '\r', '\n' };

        private static string CsvCell(string value)
        {
            if (value == null) return "";
            return value.IndexOfAny(CsvSpecial) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string At(List<string> values, int index)
        {
            return (values != null && index < values.Count) ? values[index] : MissingCell;
        }
    }
}
