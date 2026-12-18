using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

namespace BleachVsNarutoMini.UI
{


    public class MapData
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Brush Background { get; set; } = Brushes.Transparent;
        public Brush ObstacleFill { get; set; } = Brushes.Transparent;
        public Brush ObstacleBorder { get; set; } = Brushes.Transparent;
        public Point P1Spawn { get; set; }
        public Point P2Spawn { get; set; }
        public List<Rect> Obstacles { get; set; } = new List<Rect>();


        public bool HitsObstacle(Rect body)
        {
            foreach (var o in Obstacles)
                if (body.IntersectsWith(o)) return true;
            return false;
        }
    }

    public static class MapLibrary
    {
        public const double Width = 1024;
        public const double Height = 640;


        public static readonly string[] AllIds = { "Arena1", "Arena2", "Arena3" };

        public static MapData Get(string id)
        {
            return id switch
            {
                "Arena2" => CreateArena2(),
                "Arena3" => CreateArena3(),
                _ => CreateArena1()
            };
        }


        private static MapData CreateArena1()
        {
            var map = new MapData
            {
                Id = "Arena1",
                Name = "Thung lũng Tận Cùng",
                Background = LoadImageBrush("Assets/Images/map/arena1_bg.png",
                            Frozen(Color.FromRgb(0x2B, 0x2B, 0x3C))),
                ObstacleFill = Frozen(Color.FromRgb(0x5C, 0x54, 0x49)),
                ObstacleBorder = Brushes.Black,
                P1Spawn = new Point(100, 300),
                P2Spawn = new Point(830, 300)

            };
            return map;
        }


        private static MapData CreateArena2()
        {
            var map = new MapData
            {
                Id = "Arena2",
                Name = "Rừng Chết",
                Background = LoadImageBrush("Assets/Images/map/arena2_bg.png",
                            Frozen(Color.FromRgb(0x2E, 0x3B, 0x23))),
                ObstacleFill = Frozen(Color.FromRgb(0x4A, 0x3B, 0x2C)),
                ObstacleBorder = Brushes.Black,
                P1Spawn = new Point(100, 300),
                P2Spawn = new Point(830, 300)

            };
            return map;
        }


        private static MapData CreateArena3()
        {
            var map = new MapData
            {
                Id = "Arena3",
                Name = "Học viện Làng Lá",
                Background = LoadImageBrush("Assets/Images/map/arena3_bg.png",
                            Frozen(Color.FromRgb(0x3E, 0x2F, 0x22))),
                ObstacleFill = Frozen(Color.FromRgb(0x6D, 0x4C, 0x3D)),
                ObstacleBorder = Brushes.Black,
                P1Spawn = new Point(100, 300),
                P2Spawn = new Point(830, 300)

            };
            return map;
        }


        private static void AddBorderWalls(List<Rect> list, double t)
        {
            list.Add(new Rect(0, 0, Width, t));
            list.Add(new Rect(0, Height - t, Width, t));
            list.Add(new Rect(0, 0, t, Height));
            list.Add(new Rect(Width - t, 0, t, Height));
        }

        private static Brush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Brush LoadImageBrush(string path, Brush fallback)
        {
            try
            {
                var img = new BitmapImage(new Uri("pack://application:,,,/" + path, UriKind.Absolute));
                img.Freeze();
                var brush = new ImageBrush(img) { Stretch = Stretch.Fill };
                brush.Freeze();
                return brush;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không nạp được ảnh: " + path + "\n\n" + ex.Message);
                return fallback;
            }
        }
    }
}
