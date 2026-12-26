using SmartAOI.Models;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartAOI.Core.Mock
{
    public static class FullImageManager
    {
        public const int Width = 1920, Height = 1200;
        public const double SourcePixelsPerMm = 12;
        public static BitmapSource Board { get; } = Render();

        public static List<PinItem> CreatePins(double width, double height)
        {
            var items = new List<PinItem>();
            void Add(string type, int number, double x, double y, double w, double h)
            {
                int id = items.Count + 1;
                items.Add(new PinItem
                {
                    ComponentId = type + number, PinType = type, ComponentType = type,
                    PanelIndex = 1, SubBoardIndex = 1, GridIndex = 0, SeqNo = id, RoiId = id, Enabled = true,
                    BoardX = width * x / Width, BoardY = height * y / Height,
                    RoiWmm = width * w / Width, RoiHmm = height * h / Height
                });
            }

            Add("U", 1, 700, 565, 440, 440);
            Add("U", 2, 1330, 515, 300, 300);
            for (int i = 0; i < 6; i++)
            {
                Add("R", i + 1, 280, 282 + i * 121, 154, 66);
                Add("C", i + 1, 554 + i * 191, 938, 131, 80);
            }
            for (int i = 0; i < 4; i++) Add("D", i + 1, 1650, 325 + i * 149, 116, 92);
            return items;
        }

        private static BitmapSource Render()
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                Brush Ink(string color) => (Brush)new BrushConverter().ConvertFromString(color);
                var silk = Ink("#CEEAD9");
                var gold = Ink("#EDBD69");
                var tin = new LinearGradientBrush(Color.FromRgb(119,147,147), Colors.WhiteSmoke, 55);
                var dark = Ink("#10252D");
                var hole = Ink("#061B23");
                var trace = new Pen(Ink("#258372"), 4);
                var edge = new Pen(Ink("#469789"), 2);
                var outline = new Pen(silk, 2);
                void Box(double x, double y, double w, double h, Brush fill, Pen pen = null, int r = 3)
                    => dc.DrawRoundedRectangle(fill, pen, new Rect(x-w/2, y-h/2, w, h), r, r);
                void Dot(double x, double y, double r, Brush fill)
                    => dc.DrawEllipse(fill, null, new Point(x, y), r, r);
                void Label(string text, double x, double y, double size)
                    => dc.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface("Consolas"), size, silk, 1), new Point(x, y));

                Box(960,600,1920,1200,hole);
                Box(960,600,1880,1160,new LinearGradientBrush(Color.FromRgb(11,91,78), Color.FromRgb(6,56,58), 60),edge,46);
                Box(960,600,1820,1100,null,edge,35);
                foreach (int x in new[] { 100, 1820 })
                    foreach (int y in new[] { 100, 1100 })
                    {
                        Dot(x,y,43,silk); Dot(x,y,39,gold); Dot(x,y,25,hole);
                    }

                for (int i = 0; i < 47; i++)
                {
                    double x = 255 + 30*i;
                    Box(x,99,22,91,gold);
                    Box(x,122,10,16,hole);
                    Box(x,1090,19,43,gold);
                    double y = 210 + i%9*14;
                    dc.DrawLine(trace,new Point(x,145),new Point(x,y));
                    int shift = i < 25 ? 98 : -98;
                    dc.DrawLine(trace,new Point(x,y),new Point(x+shift,y+98));
                    Dot(x+shift,y+98,7,gold); Dot(x+shift,y+98,4,hole);
                    dc.DrawLine(trace,new Point(x,1069),new Point(x,916));
                }
                for (int i = 0; i < 23; i++)
                {
                    double y = 352+i*18;
                    dc.DrawLine(trace,new Point(280,y),new Point(976,y));
                    dc.DrawLine(trace,new Point(976,y),new Point(1100,y+124));
                    dc.DrawLine(trace,new Point(1100,y+124),new Point(1650,y+124));
                    Dot(1100,y+124,6,gold); Dot(1100,y+124,3,hole);
                }
                foreach (var part in CreatePins(Width, Height))
                {
                    double x = part.BoardX, y = part.BoardY, w = part.RoiWmm, h = part.RoiHmm;
                    Box(x,y,w+18,h+18,null,outline);
                    Label(part.ComponentId,x-w/2-54,y-15,24);
                    if (part.PinType == "U")
                    {
                        for (int side = 0; side < 4; side++)
                        {
                            dc.PushTransform(new RotateTransform(90*side,x,y));
                            for (double j = -w/2+68; j <= w/2-65; j+=16)
                            {
                                Box(x+j,y-w/2+25,10,54,tin);
                                Box(x+j,y-w/2+5,7,13,gold);
                            }
                            dc.Pop();
                        }
                        Box(x,y,w-85,h-85,hole,null,14);
                        Box(x,y,w-103,h-103,dark,edge,9);
                        Dot(x-w/2+80,y-h/2+80,12,silk);
                        Label("SMART",x-66,y-46,43);
                        Label("AOI / 0"+part.SeqNo,x-61,y+16,25);
                    }
                    else
                    {
                        Box(x,y,w-8,h-10,tin);
                        Box(x,y,w-48,h-8,part.PinType=="C" ? Ink("#BF8752") : dark);
                        if (part.PinType=="R") Label("103",x-28,y-17,30);
                        if (part.PinType=="D") Dot(x,y,23,Ink("#A9F490"));
                    }
                }
                Label("SmartAOI   /   DEMO   01",1370,1020,30);
                Label("PCB",140,958,36);
            }
            var image = new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            image.Render(visual);
            image.Freeze();
            return image;
        }
    }
}
