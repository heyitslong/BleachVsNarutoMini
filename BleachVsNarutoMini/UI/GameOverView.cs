using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace BleachVsNarutoMini.UI
{
    public class GameOverView : UserControl
    {
        public event Action? ReplayClicked;
        public event Action? MenuClicked;

        private sealed class ConfettiParticle
        {
            public Rectangle Shape = null!;
            public RotateTransform Rotate = null!;
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double SpinSpeed;
            public double WobblePhase;
        }

        private readonly Canvas _fxCanvas;
        private readonly List<ConfettiParticle> _particles = new();
        private readonly RotateTransform _sunburstRotate = new(0);
        private readonly Random _rng = new();
        private TimeSpan _lastFrame = TimeSpan.Zero;
        private bool _animating;

        /// <param name="winnerName">Tên người thắng chung cuộc (null nếu hòa)</param>
        /// <param name="winnerIndex">1 = P1 thắng, 2 = P2 thắng, 0 = Hòa</param>
        /// <param name="p1Wins">Số hiệp P1 thắng</param>
        /// <param name="p2Wins">Số hiệp P2 thắng</param>
        public GameOverView(string? winnerName, int winnerIndex = 0, int p1Wins = 0, int p2Wins = 0)
        {
            // Bảng màu sặc sỡ tùy theo người chiến thắng
            Color primaryAccent = winnerIndex == 1
                ? Color.FromRgb(0x00, 0xE5, 0xFF)   // Xanh Neon rực rỡ cho P1
                : winnerIndex == 2
                    ? Color.FromRgb(0xFF, 0x52, 0x52) // Đỏ Rực lửa cho P2
                    : Color.FromRgb(0xFF, 0xD5, 0x4F); // Vàng Kim cho Hòa

            Color secondaryAccent = winnerIndex == 1
                ? Color.FromRgb(0x29, 0x79, 0xFF)
                : winnerIndex == 2
                    ? Color.FromRgb(0xFF, 0x91, 0x00)
                    : Color.FromRgb(0xFF, 0x6F, 0x00);

            var root = new Grid
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                ClipToBounds = true,
                Background = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.45),
                    RadiusX = 0.85,
                    RadiusY = 0.85,
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(0xCC, (byte)(primaryAccent.R / 3), (byte)(primaryAccent.G / 3), (byte)(primaryAccent.B / 3)), 0.0),
                        new GradientStop(Color.FromArgb(0xEE, 0x0B, 0x09, 0x12), 1.0)
                    }
                }
            };

            // 1. Vòng hào quang tia sáng xoay phía sau bảng kết quả
            var sunburst = BuildSunburst(primaryAccent, secondaryAccent);
            sunburst.RenderTransformOrigin = new Point(0.5, 0.5);
            sunburst.RenderTransform = _sunburstRotate;
            root.Children.Add(sunburst);

            // 2. Canvas hiệu ứng pháo giấy & hạt sáng bay lấp lánh
            _fxCanvas = new Canvas
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                IsHitTestVisible = false
            };
            InitConfetti(primaryAccent, secondaryAccent);
            root.Children.Add(_fxCanvas);

            // 3. Khung thẻ kết quả trung tâm có hiệu ứng phóng to nảy nhẹ
            var panelScale = new ScaleTransform(0.6, 0.6);
            var panel = new Border
            {
                Width = 450,
                Background = new LinearGradientBrush(
                    Color.FromArgb(0xF5, 0x1B, 0x16, 0x26),
                    Color.FromArgb(0xF5, 0x0F, 0x0C, 0x16),
                    new Point(0, 0), new Point(0, 1)),
                BorderBrush = new LinearGradientBrush(
                    primaryAccent,
                    Color.FromRgb(0xFF, 0xD7, 0x40),
                    new Point(0, 0), new Point(1, 1)),
                BorderThickness = new Thickness(3.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(28, 24, 28, 26),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = panelScale,
                Effect = new DropShadowEffect
                {
                    Color = primaryAccent,
                    BlurRadius = 32,
                    ShadowDepth = 0,
                    Opacity = 0.85
                }
            };

            var content = new StackPanel();

            // Huy hiệu vương miện / cúp vàng ở đỉnh
            var crownBadge = new TextBlock
            {
                Text = winnerName == null ? "⚔️  TRẬN ĐẤU HÒA  ⚔️" : "👑  NHÀ VÔ ĐỊCH ANIMATCH  👑",
                FontFamily = UiKit.DisplayFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0x82)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6),
                Effect = new DropShadowEffect { Color = Color.FromRgb(0xFF, 0x8F, 0x00), BlurRadius = 10, ShadowDepth = 0 }
            };
            content.Children.Add(crownBadge);

            // Chữ tiêu đề lớn rực rỡ
            var titleBrush = new LinearGradientBrush(
                Colors.White,
                primaryAccent,
                new Point(0, 0), new Point(0, 1));
            var title = MenuKit.MakeOutlinedText(
                winnerName == null ? "HÒA NHAU!" : "CHIẾN THẮNG!",
                42,
                titleBrush,
                new SolidColorBrush(Color.FromRgb(0x12, 0x08, 0x18)),
                -7);
            title.Margin = new Thickness(0, 0, 0, 10);
            content.Children.Add(title);

            // Thanh phân cách phát sáng 7 sắc
            var divider = new Border
            {
                Height = 3,
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(12, 0, 12, 14),
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0.5),
                    EndPoint = new Point(1, 0.5),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Colors.Transparent, 0.0),
                        new GradientStop(primaryAccent, 0.25),
                        new GradientStop(Color.FromRgb(0xFF, 0xD7, 0x40), 0.5),
                        new GradientStop(secondaryAccent, 0.75),
                        new GradientStop(Colors.Transparent, 1.0)
                    }
                }
            };
            content.Children.Add(divider);

            // Tên người thắng cuộc
            var winnerText = new TextBlock
            {
                Text = winnerName == null ? "CẢ HAI NGANG TÀI NGANG SỨC!" : winnerName,
                FontFamily = UiKit.DisplayFont,
                FontSize = 22,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xD5, 0x4F)),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14),
                Effect = new DropShadowEffect { Color = primaryAccent, BlurRadius = 12, ShadowDepth = 0, Opacity = 0.9 }
            };
            content.Children.Add(winnerText);

            // Bảng tỷ số chung cuộc (BO3)
            var scorePill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xB0, 0x0A, 0x08, 0x12)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xB3, 0x00)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(22, 6, 22, 6),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 22),
                Child = new TextBlock
                {
                    Text = $"TỶ SỐ CHUNG CUỘC:   {p1Wins}  -  {p2Wins}",
                    FontFamily = UiKit.DisplayFont,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            };
            content.Children.Add(scorePill);

            // Hai nút bấm nổi bật
            var btnReplay = UiKit.MakeButton("🔥  CHƠI LẠI (BO3)", Replay_Click, new Thickness(0, 0, 0, 12), isPrimary: true);
            btnReplay.Height = 44;
            content.Children.Add(btnReplay);

            var btnMenu = UiKit.MakeButton("🏠  VỀ MENU CHÍNH", Menu_Click, new Thickness(0), isPrimary: false);
            btnMenu.Height = 40;
            content.Children.Add(btnMenu);

            panel.Child = content;
            root.Children.Add(panel);

            Content = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = root
            };

            // Kích hoạt animation mở bảng + vòng lặp pháo giấy khi hiển thị
            Loaded += (_, _) =>
            {
                var popAnim = new DoubleAnimation(0.6, 1.0, TimeSpan.FromMilliseconds(420))
                {
                    EasingFunction = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut }
                };
                panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, popAnim);
                panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, popAnim);

                StartFxLoop();
            };

            Unloaded += (_, _) => StopFxLoop();
        }

        private static Grid BuildSunburst(Color c1, Color c2)
        {
            var grid = new Grid
            {
                Width = 900,
                Height = 900,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Opacity = 0.32
            };

            const int rayCount = 16;
            double angleStep = 360.0 / rayCount;

            for (int i = 0; i < rayCount; i++)
            {
                var ray = new Polygon
                {
                    Points = new PointCollection
                    {
                        new Point(450, 450),
                        new Point(415, 0),
                        new Point(485, 0)
                    },
                    Fill = new LinearGradientBrush(
                        i % 2 == 0 ? c1 : c2,
                        Colors.Transparent,
                        new Point(0.5, 1), new Point(0.5, 0)),
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new RotateTransform(i * angleStep, 450, 450)
                };
                grid.Children.Add(ray);
            }

            return grid;
        }

        private void InitConfetti(Color c1, Color c2)
        {
            Color[] palette =
            {
                c1,
                c2,
                Color.FromRgb(0xFF, 0xD7, 0x40), // Vàng kim
                Color.FromRgb(0x69, 0xF0, 0xAE), // Xanh ngọc
                Color.FromRgb(0xEA, 0x80, 0xFC), // Tím hồng
                Colors.White
            };

            for (int i = 0; i < 65; i++)
            {
                var rot = new RotateTransform(_rng.NextDouble() * 360);
                var rect = new Rectangle
                {
                    Width = _rng.Next(6, 13),
                    Height = _rng.Next(4, 9),
                    RadiusX = 1.5,
                    RadiusY = 1.5,
                    Fill = new SolidColorBrush(palette[i % palette.Length]),
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = rot,
                    Opacity = 0.9
                };

                var p = new ConfettiParticle
                {
                    Shape = rect,
                    Rotate = rot,
                    X = _rng.NextDouble() * MapLibrary.Width,
                    Y = _rng.NextDouble() * MapLibrary.Height - MapLibrary.Height,
                    Vx = (_rng.NextDouble() - 0.5) * 65,
                    Vy = _rng.Next(75, 185),
                    SpinSpeed = (_rng.NextDouble() - 0.5) * 320,
                    WobblePhase = _rng.NextDouble() * Math.PI * 2
                };

                Canvas.SetLeft(rect, p.X);
                Canvas.SetTop(rect, p.Y);
                _fxCanvas.Children.Add(rect);
                _particles.Add(p);
            }
        }

        private void StartFxLoop()
        {
            if (_animating) return;
            _lastFrame = TimeSpan.Zero;
            _animating = true;
            CompositionTarget.Rendering += OnFxRendering;
        }

        private void StopFxLoop()
        {
            if (!_animating) return;
            _animating = false;
            CompositionTarget.Rendering -= OnFxRendering;
        }

        private void OnFxRendering(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs)e).RenderingTime;
            if (_lastFrame == TimeSpan.Zero) { _lastFrame = now; return; }
            double dt = Math.Min(0.05, (now - _lastFrame).TotalSeconds);
            _lastFrame = now;
            if (dt <= 0) return;

            // Xoay nhẹ vòng hào quang
            _sunburstRotate.Angle = (_sunburstRotate.Angle + 18.0 * dt) % 360.0;

            // Cập nhật pháo giấy rơi
            foreach (var p in _particles)
            {
                p.WobblePhase += dt * 4.0;
                p.X += (p.Vx + Math.Sin(p.WobblePhase) * 28.0) * dt;
                p.Y += p.Vy * dt;
                p.Rotate.Angle = (p.Rotate.Angle + p.SpinSpeed * dt) % 360.0;

                if (p.Y > MapLibrary.Height + 15)
                {
                    p.Y = -12;
                    p.X = _rng.NextDouble() * MapLibrary.Width;
                }

                Canvas.SetLeft(p.Shape, p.X);
                Canvas.SetTop(p.Shape, p.Y);
            }
        }

        private void Replay_Click(object s, RoutedEventArgs e)
        {
            StopFxLoop();
            ReplayClicked?.Invoke();
        }

        private void Menu_Click(object s, RoutedEventArgs e)
        {
            StopFxLoop();
            MenuClicked?.Invoke();
        }
    }
}