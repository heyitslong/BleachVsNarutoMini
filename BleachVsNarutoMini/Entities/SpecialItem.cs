using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace BleachVsNarutoMini.Entities
{
    public class SpecialItem
    {
        private sealed class SteamParticle
        {
            public Rectangle Shape = null!;
            public double X;
            public double Y;
            public double Vy;
            public double SwayPhase;
            public double Age;
            public double MaxAge;
        }

        private sealed class SparkleParticle
        {
            public Grid StarVisual = null!;
            public double BaseX;
            public double BaseY;
            public double Phase;
            public double Speed;
        }

        public const double ItemWidth = 68;
        public const double ItemHeight = 84;

        private readonly Canvas _fxCanvas;
        private readonly Ellipse _goldenHalo;
        private readonly ScaleTransform _haloScale = new(1, 1);
        private readonly Image _bowlImage;
        private readonly TranslateTransform _bowlBob = new(0, 0);

        private readonly List<SteamParticle> _steams = new();
        private readonly List<SparkleParticle> _sparkles = new();
        private readonly Random _rng = new();

        private double _lifeTimer;
        private double _steamSpawnTimer;

        public Grid RootVisual { get; }
        public double X { get; }
        public double BaseY { get; }
        public bool IsCollected { get; private set; }

        // Vùng va chạm thực tế của tô mì để nhân vật chạm vào
        public Rect Bounds => new(X + 10, BaseY + 26, ItemWidth - 20, ItemHeight - 30);

        public SpecialItem(double x, double y)
        {
            X = x;
            BaseY = y;

            RootVisual = new Grid
            {
                Width = ItemWidth,
                Height = ItemHeight,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(RootVisual, 3);

            // 1. Vòng hào quang vàng tỏa sáng phía sau tô mì
            _goldenHalo = new Ellipse
            {
                Width = 66,
                Height = 56,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 2),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _haloScale,
                Fill = new RadialGradientBrush
                {
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(0xCC, 0xFF, 0xEA, 0x70), 0.0),
                        new GradientStop(Color.FromArgb(0x70, 0xFF, 0xB3, 0x00), 0.55),
                        new GradientStop(Colors.Transparent, 1.0)
                    }
                }
            };
            RootVisual.Children.Add(_goldenHalo);

            // 2. Canvas chứa khói trắng ấm bốc lên và các ngôi sao pixel lấp lánh
            _fxCanvas = new Canvas
            {
                Width = ItemWidth,
                Height = ItemHeight,
                IsHitTestVisible = false
            };
            RootVisual.Children.Add(_fxCanvas);

            // 3. Hình ảnh tô mì Ramen có viền phát sáng màu vàng kim
            _bowlImage = new Image
            {
                Width = 48,
                Height = 48,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 4),
                RenderTransform = _bowlBob,
                Source = LoadOrBuildRamenSprite(),
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(0xFF, 0xD5, 0x4F),
                    BlurRadius = 16,
                    ShadowDepth = 0,
                    Opacity = 0.95
                }
            };
            RenderOptions.SetBitmapScalingMode(_bowlImage, BitmapScalingMode.NearestNeighbor);
            RootVisual.Children.Add(_bowlImage);

            InitSparkles();
            // Tạo sẵn 3 làn khói ngay lúc vừa spawn để không bị trống nhịp đầu
            for (int i = 0; i < 3; i++)
                SpawnSteamPuff(initialAge: i * 0.25);

            Canvas.SetLeft(RootVisual, X);
            Canvas.SetTop(RootVisual, BaseY);
        }

        public void MarkCollected() => IsCollected = true;

        public void Update(double dt)
        {
            if (IsCollected) return;
            _lifeTimer += dt;

            // Nhịp nhấp nhô nhẹ của tô mì + nhịp thở của hào quang vàng
            double bobOffset = Math.Sin(_lifeTimer * 4.5) * 3.5;
            _bowlBob.Y = bobOffset;

            double pulse = 1.0 + Math.Sin(_lifeTimer * 6.0) * 0.14;
            _haloScale.ScaleX = pulse;
            _haloScale.ScaleY = pulse;
            _goldenHalo.Opacity = 0.78 + Math.Sin(_lifeTimer * 6.0) * 0.22;

            // Sinh khói bốc lên từ miệng tô mì mỗi 0.22 giây
            _steamSpawnTimer += dt;
            if (_steamSpawnTimer >= 0.22)
            {
                _steamSpawnTimer = 0;
                SpawnSteamPuff(initialAge: 0);
            }

            // Cập nhật chuyển động khói bốc lên và mờ dần
            for (int i = _steams.Count - 1; i >= 0; i--)
            {
                var p = _steams[i];
                p.Age += dt;
                if (p.Age >= p.MaxAge)
                {
                    _fxCanvas.Children.Remove(p.Shape);
                    _steams.RemoveAt(i);
                    continue;
                }

                p.SwayPhase += dt * 5.0;
                p.Y -= p.Vy * dt;
                double swayX = Math.Sin(p.SwayPhase) * 3.5;
                double lifeRatio = p.Age / p.MaxAge;

                p.Shape.Opacity = (1.0 - lifeRatio) * 0.85;
                Canvas.SetLeft(p.Shape, p.X + swayX);
                Canvas.SetTop(p.Shape, p.Y + bobOffset * 0.4);
            }

            // Cập nhật các ngôi sao pixel lấp lánh xung quanh tô mì
            foreach (var s in _sparkles)
            {
                s.Phase += s.Speed * dt;
                double wave = Math.Sin(s.Phase);
                s.StarVisual.Opacity = Math.Max(0, wave);
                double scale = 0.65 + Math.Max(0, wave) * 0.55;
                s.StarVisual.RenderTransform = new ScaleTransform(scale, scale, 4, 4);
                Canvas.SetTop(s.StarVisual, s.BaseY + bobOffset * 0.5);
            }
        }

        private void SpawnSteamPuff(double initialAge)
        {
            double size = _rng.Next(5, 9);
            var puff = new Rectangle
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Color.FromRgb(0xFF, 0xFA, 0xE0)),
                Opacity = 0.85
            };

            double startX = (ItemWidth / 2.0) + _rng.Next(-11, 10) - size / 2.0;
            double startY = 30.0 - initialAge * 24.0;

            Canvas.SetLeft(puff, startX);
            Canvas.SetTop(puff, startY);
            _fxCanvas.Children.Add(puff);

            _steams.Add(new SteamParticle
            {
                Shape = puff,
                X = startX,
                Y = startY,
                Vy = _rng.Next(22, 34),
                SwayPhase = _rng.NextDouble() * Math.PI * 2,
                Age = initialAge,
                MaxAge = 0.95
            });
        }

        private void InitSparkles()
        {
            Point[] coords =
            {
                new(8, 36),
                new(54, 32),
                new(14, 16),
                new(48, 14),
                new(6, 56),
                new(56, 54)
            };

            for (int i = 0; i < coords.Length; i++)
            {
                // Ngôi sao pixel chữ thập (+) màu vàng sáng giống Option 1
                var star = new Grid { Width = 8, Height = 8 };
                var goldBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xEE, 0x88));
                star.Children.Add(new Rectangle { Width = 8, Height = 2, Fill = goldBrush, VerticalAlignment = VerticalAlignment.Center });
                star.Children.Add(new Rectangle { Width = 2, Height = 8, Fill = goldBrush, HorizontalAlignment = HorizontalAlignment.Center });

                Canvas.SetLeft(star, coords[i].X);
                Canvas.SetTop(star, coords[i].Y);
                _fxCanvas.Children.Add(star);

                _sparkles.Add(new SparkleParticle
                {
                    StarVisual = star,
                    BaseX = coords[i].X,
                    BaseY = coords[i].Y,
                    Phase = i * 1.1,
                    Speed = 4.5 + (i % 3) * 1.2
                });
            }
        }

        private static BitmapSource LoadOrBuildRamenSprite()
        {
            var cached = ImageCache.Get("Items/ramen_special.png");
            // ImageCache trả về ảnh 1x1 nếu chưa có file png trên ổ đĩa
            if (cached.PixelWidth > 1 && cached.PixelHeight > 1)
                return StripSolidBackgroundIfNeeded(cached);

            return CreateFallbackPixelRamen();
        }

        // Tự động xóa nền xanh rêu/nền đặc nếu bạn dùng ảnh chưa tách nền
        private static BitmapSource StripSolidBackgroundIfNeeded(BitmapSource src)
        {
            var fmt = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int w = fmt.PixelWidth;
            int h = fmt.PixelHeight;
            int stride = w * 4;
            byte[] pixels = new byte[h * stride];
            fmt.CopyPixels(pixels, stride, 0);

            byte bgA = pixels[3];
            if (bgA < 200) return src; // Ảnh đã có nền trong suốt sẵn

            byte bgB = pixels[0], bgG = pixels[1], bgR = pixels[2];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                int diff = Math.Abs(pixels[i] - bgB) + Math.Abs(pixels[i + 1] - bgG) + Math.Abs(pixels[i + 2] - bgR);
                if (diff < 45)
                    pixels[i + 3] = 0;
            }

            var clean = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            clean.Freeze();
            return clean;
        }

        // Vẽ sẵn tô mì Ramen pixel-art 16x16 dự phòng để chạy test ngay cả khi chưa thêm file PNG
        private static BitmapSource CreateFallbackPixelRamen()
        {
            string[] map =
            {
                "................",
                "................",
                "................",
                "................",
                "................",
                "................",
                "...KKKKKKKKKK...",
                "..KYYYYYYYYYYK..",
                ".KYYYYGYYYYGYYK.",
                ".KWWWWWWWWWWWWK.",
                ".KWWRWWRWWRWWWK.",
                "..KWWWWWWWWWWK..",
                "...KWWWWWWWWK...",
                "....KKKKKKKK....",
                ".....KWWWWK.....",
                "......KKKK......"
            };

            const int size = 16;
            byte[] pixels = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = map[y][x] switch
                    {
                        'K' => Color.FromRgb(0x18, 0x12, 0x10), // Viền đen pixel
                        'W' => Color.FromRgb(0xFA, 0xF3, 0xE3), // Thân tô trắng ngà
                        'R' => Color.FromRgb(0xE5, 0x39, 0x35), // Họa tiết đỏ trên tô
                        'Y' => Color.FromRgb(0xFF, 0xB3, 0x00), // Sợi mì vàng óng
                        'G' => Color.FromRgb(0x43, 0xA0, 0x47), // Hành lá xanh
                        _ => Colors.Transparent
                    };

                    int idx = (y * size + x) * 4;
                    pixels[idx] = c.B;
                    pixels[idx + 1] = c.G;
                    pixels[idx + 2] = c.R;
                    pixels[idx + 3] = c.A;
                }
            }

            var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
            bmp.Freeze();
            return bmp;
        }
    }
}