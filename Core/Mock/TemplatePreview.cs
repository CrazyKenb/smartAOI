using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SmartAOI.Core.Mock
{
    public sealed class TemplatePixelMask
    {
        private readonly int width, height;
        public byte[] Pixels { get; }
        public int MaskedPixelCount { get; private set; }
        public TemplatePixelMask(int w, int h, IList<MaskStroke> strokes)
        {
            width = w;
            height = h;
            Pixels = new byte[w*h];
            if (strokes == null) return;
            foreach (var stroke in strokes)
            {
                var p = stroke.Points;
                for (int i = 0; i+1 < p.Count; i+=2)
                {
                    var next = new Point(p[i],p[i+1]);
                    PaintSegment(i == 0 ? next : new Point(p[i-2],p[i-1]), next, stroke.Radius);
                }
            }
        }

        public Int32Rect PaintSegment(Point a, Point b, double radius)
        {
            int left = Math.Max(0,(int)(Math.Min(a.X,b.X)-radius));
            int top = Math.Max(0,(int)(Math.Min(a.Y,b.Y)-radius));
            int right = Math.Min(width,(int)(Math.Max(a.X,b.X)+radius)+1);
            int bottom = Math.Min(height,(int)(Math.Max(a.Y,b.Y)+radius)+1);
            if (right <= left || bottom <= top) return Int32Rect.Empty;
            Vector d = b-a;
            for (int y=top; y<bottom; y++)
            for (int x=left; x<right; x++)
            {
                Vector v = new Point(x,y)-a;
                double t = d.LengthSquared == 0 ? 0 : Math.Max(0,Math.Min(1,v*d/d.LengthSquared));
                if ((v-t*d).LengthSquared > radius*radius || Pixels[y*width+x] != 0) continue;
                Pixels[y*width+x] = 1;
                MaskedPixelCount++;
            }
            return new Int32Rect(left,top,right-left,bottom-top);
        }
    }

    public sealed class TemplatePreview
    {
        public byte[] TrainedGray, ThumbGray;
        public int TrainedW, TrainedH, Tw, Th;
        public int ActualSpeedScale, ActualFeatureScale, ActualEdgeThreshold, ActualMinChainLen;
        public List<List<float>> Contours = new List<List<float>>();
        public int OutlineCount => Contours.Count;
        public int EdgePointCount => Contours.Sum(c => c.Count / 2);
        public double Coverage => Math.Min(1, EdgePointCount / 20.0);
        public bool IsWeak => OutlineCount == 0;
        public int ModelSize => EdgePointCount * 8;

        // Draw a geometric preview for each region without training a model.
        public static TemplatePreview Generate(byte[] pixels, int width, int height, PatternTemplateSpec spec)
        {
            var preview = new TemplatePreview
            {
                TrainedGray = pixels, TrainedW = width, TrainedH = height,
                ActualSpeedScale = spec.SpeedScale, ActualFeatureScale = spec.FeatureScale,
                ActualEdgeThreshold = spec.EdgeThreshold, ActualMinChainLen = spec.MinChainLen
            };
            int step = Math.Max(1,Math.Max(width,height)/120);
            preview.Tw = Math.Max(1,width/step);
            preview.Th = Math.Max(1,height/step);
            preview.ThumbGray = new byte[preview.Tw*preview.Th];
            for (int y=0; y<preview.Th; y++)
            for (int x=0; x<preview.Tw; x++)
                preview.ThumbGray[y*preview.Tw+x] = pixels[(y*width+x)*step];
            foreach (var region in spec.Regions)
            {
                float x = (float)region.Cx, y = (float)region.Cy;
                float w = (float)Math.Max(region.W/2,region.Radius);
                float h = (float)Math.Max(region.H/2,region.Radius);
                preview.Contours.Add(new List<float> { x-w,y-h,x+w,y-h,x+w,y+h,x-w,y+h,x-w,y-h });
            }
            return preview;
        }
    }
}
