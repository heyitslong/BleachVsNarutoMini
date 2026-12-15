using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using SoundManager = BleachVsNarutoMini.Engine.SoundManager;

namespace BleachVsNarutoMini.UI
{
    // =================================================================
    //  THANH TRƯỢT NHỎ (tự vẽ, cùng tông màu với giao diện game)
    //  Giá trị từ 0.0 đến 1.0. Không nhận tiêu điểm bàn phím nên
    //  bấm vào đây không làm mất phím điều khiển nhân vật.
    // =================================================================
    internal class MiniSlider : Grid
    {
        private const double ThumbSize = 14;

        private readonly Border _fill;
        private readonly Border _thumb;
        private double _value;

        // Chỉ bắn khi NGƯỜI DÙNG kéo (đổi giá trị bằng code thì không bắn)
        public event Action<double>? ValueChanged;
        public event Action? DragCompleted;

        public double Value
        {
            get => _value;
            set
            {
                _value = Math.Clamp(value, 0.0, 1.0);
                UpdateVisual();
            }
        }

        public MiniSlider()
        {
            Width = 150;
            Height = 22;
            Background = Brushes.Transparent;      // để nhận chuột cả ở vùng trống quanh thanh
            Cursor = Cursors.Hand;
            Focusable = false;

            var track = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x33, 0x30)),
                VerticalAlignment = VerticalAlignment.Center
            };

            _fill = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = new LinearGradientBrush(
                    Color.FromRgb(0xF5, 0x7F, 0x17), Color.FromRgb(0xFF, 0xCA, 0x28), 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            _thumb = new Border
            {
                Width = ThumbSize,
                Height = ThumbSize,
                CornerRadius = new CornerRadius(ThumbSize / 2),
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0x82)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x3E, 0x1A, 0x00)),
                BorderThickness = new Thickness(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1, Opacity = 0.7 }
            };

            Children.Add(track);
            Children.Add(_fill);
            Children.Add(_thumb);

            SizeChanged += (s, e) => UpdateVisual();

            MouseLeftButtonDown += (s, e) =>
            {
                CaptureMouse();
                SetFromMouse(e);
                e.Handled = true;
            };
            MouseMove += (s, e) =>
            {
                if (IsMouseCaptured) SetFromMouse(e);
            };
            MouseLeftButtonUp += (s, e) =>
            {
                if (!IsMouseCaptured) return;
                ReleaseMouseCapture();
                if (DragCompleted != null) DragCompleted();
            };
        }

        private void SetFromMouse(MouseEventArgs e)
        {
            double usable = ActualWidth - ThumbSize;
            if (usable <= 0) return;

            double v = (e.GetPosition(this).X - ThumbSize / 2) / usable;
            _value = Math.Clamp(v, 0.0, 1.0);
            UpdateVisual();
            if (ValueChanged != null) ValueChanged(_value);
        }

        private void UpdateVisual()
        {
            double usable = Math.Max(0, ActualWidth - ThumbSize);
            _thumb.Margin = new Thickness(_value * usable, 0, 0, 0);
            _fill.Width = _value * usable + ThumbSize / 2;
        }
    }

    // =================================================================
    //  NÚT CHỈNH ÂM LƯỢNG
    //  Hiện một nút loa nhỏ ở góc màn hình. Bấm vào để mở bảng gồm:
    //  thanh nhạc nền, thanh hiệu ứng và nút tắt/bật tiếng (cũng là phím M).
    // =================================================================
    public class VolumeControl : StackPanel
    {
        // Biểu tượng loa của Windows (Segoe Fluent Icons / Segoe MDL2 Assets)
        private static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        private static readonly Brush Gold = new SolidColorBrush(Color.FromRgb(0xC8, 0x9B, 0x62));
        private static readonly Brush Cream = new SolidColorBrush(Color.FromRgb(0xEB, 0xDF, 0xCE));

        private readonly Border _panel;
        private readonly Border _button;
        private readonly TextBlock _icon;
        private readonly MiniSlider _musicSlider = new MiniSlider();
        private readonly MiniSlider _sfxSlider = new MiniSlider();
        private readonly TextBlock _musicText;
        private readonly TextBlock _sfxText;
        private readonly TextBlock _muteLabel;

        public VolumeControl()
        {
            Orientation = Orientation.Horizontal;
            HorizontalAlignment = HorizontalAlignment.Right;
            VerticalAlignment = VerticalAlignment.Top;
            Margin = new Thickness(12);

            // ----- Bảng chỉnh âm lượng (ẩn lúc đầu) -----
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = "ÂM THANH",
                FontFamily = UiKit.BodyFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = Gold,
                Margin = new Thickness(0, 0, 0, 8)
            });
            content.Children.Add(MakeRow("Nhạc nền", _musicSlider, out _musicText));
            content.Children.Add(MakeRow("Hiệu ứng", _sfxSlider, out _sfxText));

            _muteLabel = new TextBlock
            {
                FontFamily = UiKit.BodyFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = Cream,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var muteButton = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x24, 0x21)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x6E, 0x62, 0x56)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 6, 0, 0),
                Cursor = Cursors.Hand,
                Child = _muteLabel
            };
            muteButton.MouseLeftButtonDown += (s, e) =>
            {
                SoundManager.ToggleMute();
                e.Handled = true;
            };
            content.Children.Add(muteButton);

            _panel = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x12, 0x0E, 0x10)),
                BorderBrush = Gold,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 2, Opacity = 0.7 },
                Child = content
            };

            // ----- Nút loa tròn -----
            _icon = new TextBlock
            {
                FontFamily = IconFont,
                FontSize = 17,
                Foreground = Cream,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _button = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(19),
                Background = new SolidColorBrush(Color.FromArgb(0xCC, 0x12, 0x0E, 0x10)),
                BorderBrush = Gold,
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Top,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 1, Opacity = 0.7 },
                Child = _icon
            };
            _button.MouseEnter += (s, e) =>
                _button.Background = new SolidColorBrush(Color.FromArgb(0xEE, 0x3A, 0x2A, 0x22));
            _button.MouseLeave += (s, e) =>
                _button.Background = new SolidColorBrush(Color.FromArgb(0xCC, 0x12, 0x0E, 0x10));
            _button.MouseLeftButtonDown += (s, e) =>
            {
                _panel.Visibility = _panel.Visibility == Visibility.Visible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
                e.Handled = true;
            };

            Children.Add(_panel);
            Children.Add(_button);

            // ----- Nối với SoundManager -----
            _musicSlider.ValueChanged += v =>
            {
                SoundManager.MusicVolume = v;
                UnmuteIfNeeded(v);
            };
            _sfxSlider.ValueChanged += v =>
            {
                SoundManager.SfxVolume = v;
                UnmuteIfNeeded(v);
            };
            // Thả chuột khỏi thanh hiệu ứng thì phát thử một tiếng để nghe mức âm lượng
            _sfxSlider.DragCompleted += () => SoundManager.PlaySfx("hit_light.wav", 1.0, 150);

            // Phím M hoặc nơi khác đổi âm lượng thì bảng tự cập nhật theo
            SoundManager.Changed += Refresh;
            Refresh();
        }

        // Đặt nút ở góc trên (menu) hoặc góc dưới (đang đánh nhau, tránh đè lên thanh máu)
        public void MoveTo(bool top)
        {
            VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        }

        private static void UnmuteIfNeeded(double v)
        {
            if (SoundManager.IsMuted && v > 0.0) SoundManager.ToggleMute();
        }

        private void Refresh()
        {
            _musicSlider.Value = SoundManager.MusicVolume;
            _sfxSlider.Value = SoundManager.SfxVolume;
            _musicText.Text = Percent(SoundManager.MusicVolume);
            _sfxText.Text = Percent(SoundManager.SfxVolume);

            bool muted = SoundManager.IsMuted;
            _muteLabel.Text = muted ? "BẬT TIẾNG  (M)" : "TẮT TIẾNG  (M)";

            double loudest = Math.Max(SoundManager.MusicVolume, SoundManager.SfxVolume);
            if (muted || loudest < 0.01) _icon.Text = "\uE74F";      // loa gạch chéo
            else if (loudest < 0.34) _icon.Text = "\uE993";           // loa nhỏ
            else if (loudest < 0.67) _icon.Text = "\uE994";           // loa vừa
            else _icon.Text = "\uE995";                               // loa to
        }

        private static string Percent(double v)
        {
            return ((int)Math.Round(v * 100)).ToString() + "%";
        }

        // Một dòng: tên | thanh trượt | số %
        private static StackPanel MakeRow(string label, MiniSlider slider, out TextBlock percent)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 6)
            };

            row.Children.Add(new TextBlock
            {
                Text = label,
                Width = 70,
                FontFamily = UiKit.BodyFont,
                FontSize = 13,
                Foreground = Cream,
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(slider);

            percent = new TextBlock
            {
                Width = 42,
                TextAlignment = TextAlignment.Right,
                FontFamily = UiKit.BodyFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xCA, 0x28)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            row.Children.Add(percent);

            return row;
        }
    }
}