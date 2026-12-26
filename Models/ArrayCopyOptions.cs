using System;
using System.Collections.Generic;

namespace SmartAOI.Models
{
    public enum ArrayCopyMode { InBoard = 0, SubBoard = 1, Panel = 2 }

    public static class ArrayCopyIdentity
    {
        public static string IncrementComponentId(string seedId, int fallbackSeq, int step)
        {
            if (string.IsNullOrWhiteSpace(seedId)) return checked(fallbackSeq + step).ToString();

            int i = seedId.Length;
            while (i > 0 && seedId[i - 1] >= '0' && seedId[i - 1] <= '9') i--;
            if (i == seedId.Length || !long.TryParse(seedId.Substring(i),out var number) || number > long.MaxValue-step)
                return seedId + "-" + step;
            return seedId.Substring(0, i) + checked(number + step);
        }

        public static (int PanelIndex, int SubBoardIndex, int SeqNo, string ComponentId) ResolveTarget(
            ArrayCopyMode mode, int seedPanel, int seedSubBoard, int seedSeq, string seedCompId,
            int cellIndex, int subBoardStep, int inBoardIndex)
        {
            checked
            {
                switch (mode)
                {
                    case ArrayCopyMode.SubBoard:
                        return (seedPanel, seedSubBoard + cellIndex * Math.Max(1, subBoardStep), seedSeq, seedCompId);
                    case ArrayCopyMode.Panel:
                        return (seedPanel + cellIndex, seedSubBoard, seedSeq, seedCompId);
                    case ArrayCopyMode.InBoard:
                        int step = Math.Max(1, inBoardIndex);
                        return (seedPanel, seedSubBoard, seedSeq + step, IncrementComponentId(seedCompId, seedSeq, step));
                    default:
                        throw new ArgumentOutOfRangeException(nameof(mode));
                }
            }
        }

        public static int ComparePinsForTree(PinItem a, PinItem b) =>
            (a.PanelIndex, a.SubBoardIndex, a.SeqNo, a.RoiId)
                .CompareTo((b.PanelIndex, b.SubBoardIndex, b.SeqNo, b.RoiId));
    }

    internal sealed class ArrayRoiIndex
    {
        private const double Radius = 0.5;
        private readonly Dictionary<long, List<(double x, double y)>> _buckets =
            new Dictionary<long, List<(double x, double y)>>();

        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;
        private static int Bucket(double mm) => (int)Math.Floor(mm / Radius);

        public void Add(double x, double y)
        {
            long key = Key(Bucket(x), Bucket(y));
            if (!_buckets.TryGetValue(key, out var points))
                _buckets[key] = points = new List<(double, double)>();
            points.Add((x, y));
        }

        public bool Contains(double x, double y)
        {
            int bx = Bucket(x), by = Bucket(y);
            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (!_buckets.TryGetValue(Key(bx + i, by + j), out var points)) continue;
                foreach (var p in points)
                {
                    double dx = p.x - x, dy = p.y - y;
                    if (dx * dx + dy * dy <= Radius * Radius) return true;
                }
            }
            return false;
        }
    }
}
