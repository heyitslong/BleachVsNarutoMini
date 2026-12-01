using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input; // Tui thêm thư viện này để nhận diện phím bấm
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BleachVsNarutoMini.UI
{
    //  CỬA SỔ CHÍNH (ghép tất cả lại)
    //  Chú thích: [MỚI] = phần thêm vào, [SỬA] = phần sửa nhẹ so với bản cũ
    public class GameWindow : Window
    {
        public Canvas MapLayer { get; private set; }
        public Canvas GameCanvas { get; private set; }
        private Grid _cameraLayer;
        private Canvas _backgroundFxLayer;
        private Rectangle _skillGlow;
        private Rectangle _skillVignette;
        private readonly ScaleTransform _camScale = new(1, 1);
        private readonly TranslateTransform _camTranslate = new(0, 0);
        private double _currentCamZoom = 1.0;
        private double _currentCamX = 0.0;
        private double _currentCamY = 0.0;
        public HudView Hud { get; private set; }
        public MapData CurrentMap { get; private set; }

        // [SỬA] Trước đây là SelectedCharacter, giờ mỗi người chơi chọn nhân vật riêng
        public string SelectedP1 { get; private set; }
        public string SelectedP2 { get; private set; }
        public string SelectedMap { get; private set; }
        public string P1CustomName { get; private set; } = "PLAYER 1";
        public string P2CustomName { get; private set; } = "PLAYER 2";

        // [MỚI] Thời gian một trận (giây)
        public int MatchSeconds { get; set; }

        // [SỬA] Thêm tham số nhân vật của P2: (nhân vật P1, nhân vật P2, đấu trường)
        public event Action<string, string, string> GameStarted;

        public bool DemoMode { get; set; }

        private readonly ContentControl _screenHost;
        private readonly Border _roundAnnouncement;
        private readonly TextBlock _roundAnnouncementText;
        private readonly Grid _koOverlay;
        private readonly Rectangle _koFlash;
        private readonly TextBlock _koText;
        private DispatcherTimer _demoTimer;
        private double _maxHealth = 300;

        // [SỬA] Đổi kiểu sang Fighter để P1/P2 có thể là Naruto hoặc Sasuke tùy lựa chọn
        private Entities.Fighter player1;
        private Entities.Fighter player2;
        private readonly List<Entities.Projectile> _projectiles = new();
        private readonly List<Entities.DustEffect> _effects = new(); // [Phát thêm] Danh sách hiệu ứng bụi đang chạy trên sân

        private TimeSpan _lastRender;
        private bool _running;
        private int _shownHp1 = -1, _shownHp2 = -1;
        private double _shownChakra1 = -1, _shownChakra2 = -1; 
        private double _shownGuard1 = -1, _shownGuard2 = -1;   
        private bool _shownGuardVis1, _shownGuardVis2;
        private double p1Health = 300;
        private double p2Health = 300;

        // [MỚI] Đồng hồ đếm ngược
        private double _timeLeft;
        private int _shownTime = -1;
        private int _p1Wins = 0;
        private int _p2Wins = 0;
        private int _currentRound = 1;

        private bool _isRoundEnding = false;
        private double _roundEndDelayTimer = 0;
        private string? _pendingWinnerName;
        private int _pendingWinnerIndex;
        private RoundEndPhase _roundEndPhase = RoundEndPhase.None;
        private Entities.Fighter? _koFocusTarget;
        // Khoảng 0.4s để camera áp sát, sau đó giữ cận cảnh khoảng 1s.
        private const double KnockoutCloseupDuration = 1.4;
        private const double KnockoutZoomOutDuration = 0.45;
        private const double PostKnockoutActionDuration = 2.0;

        private enum RoundEndPhase
        {
            None,
            KnockoutCloseup,
            ZoomOut,
            Aftermath,
            WinnerAnnouncement
        }

        private bool _p1WasPerformingMajorSkill;
        private bool _p2WasPerformingMajorSkill;
        private Entities.Fighter? _skillFocusOwner;
        private double _skillFocusTimer;
        private double _skillBackgroundFxTimer;
        private const double SpecialSkillFocusDuration = 1.0;
        private const double SpecialSkillBackgroundFxDuration = 1.2;

        // [MỚI] Vị trí xuất phát: người chơi 1 luôn bên trái, người chơi 2 luôn bên phải
        private const double P1StartX = 100;
        private const double P2StartX = 830;

        public GameWindow()
        { 
            DemoMode = false;
            MatchSeconds = 60;              // [MỚI]
            SelectedP1 = "Naruto";          // [SỬA]
            SelectedP2 = "Sasuke";          // [SỬA]
            SelectedMap = "Arena1";
            
            
            InputMethod.SetIsInputMethodEnabled(this, false);
            ResizeMode = ResizeMode.CanResize;
            Title = "Animatch";
            Width = 1280;
            Height = 800;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Brushes.Black;

            var root = new Grid
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                ClipToBounds = true
            };

            MapLayer = new Canvas();
            GameCanvas = new Canvas { Background = Brushes.Transparent, ClipToBounds = true };
            _backgroundFxLayer = new Canvas
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                IsHitTestVisible = false
            };
            _skillGlow = new Rectangle
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                IsHitTestVisible = false,
                Opacity = 0
            };
            _skillVignette = new Rectangle
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                Fill = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.5),
                    RadiusX = 0.72,
                    RadiusY = 0.78,
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Colors.Transparent, 0.35),
                        new GradientStop(Color.FromArgb(0x78, 0x00, 0x00, 0x00), 1.0)
                    }
                },
                IsHitTestVisible = false,
                Opacity = 0
            };
            _backgroundFxLayer.Children.Add(_skillGlow);
            _backgroundFxLayer.Children.Add(_skillVignette);

            var camTransforms = new TransformGroup();
            camTransforms.Children.Add(_camScale);
            camTransforms.Children.Add(_camTranslate);

            _cameraLayer = new Grid
            {
                Width = MapLibrary.Width,
                Height = MapLibrary.Height,
                RenderTransform = camTransforms
            };
            _cameraLayer.Children.Add(MapLayer);
            _cameraLayer.Children.Add(_backgroundFxLayer);
            _cameraLayer.Children.Add(GameCanvas);

            Hud = new HudView { Visibility = Visibility.Collapsed };
            _screenHost = new ContentControl();

            _roundAnnouncementText = new TextBlock
            {
                Text = "",
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.NoWrap
            };

            _roundAnnouncement = new Border
            {
                Width = 900,
                Padding = new Thickness(24, 18, 24, 18),
                Background = new SolidColorBrush(Color.FromArgb(220, 20, 16, 24)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(255, 213, 79)),
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(8),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = new Viewbox
                {
                    Stretch = Stretch.Uniform,
                    MaxHeight = 38,
                    Child = _roundAnnouncementText
                }
            };

            _koFlash = new Rectangle
            {
                Fill = new SolidColorBrush(Color.FromRgb(150, 18, 28)),
                Opacity = 0,
                IsHitTestVisible = false
            };
            _koText = new TextBlock
            {
                Text = "K.O.",
                FontSize = 108,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 225, 115)),
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 22,
                    ShadowDepth = 5,
                    Opacity = 0.9
                },
                IsHitTestVisible = false
            };
            _koOverlay = new Grid
            {
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _koOverlay.Children.Add(_koFlash);
            _koOverlay.Children.Add(_koText);

            root.Children.Add(_cameraLayer);
            root.Children.Add(Hud);
            root.Children.Add(_koOverlay);
            root.Children.Add(_roundAnnouncement);
            root.Children.Add(_screenHost);

            Content = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = root
            };

            CurrentMap = MapLibrary.Get(SelectedMap);
            MapRenderer.Draw(MapLayer, CurrentMap);

            Deactivated += (_, _) => Engine.InputManager.Clear();
            LostKeyboardFocus += (_, _) => Engine.InputManager.Clear();

            ShowMenu();
        }

        // HOẠT ĐỘNG CỦA NHÂN VẬT
        private void StartLoop()
        {
            _lastRender = TimeSpan.Zero;
            if (_running) return;
            CompositionTarget.Rendering += OnRendering;
            _running = true;
        }

        private void StopLoop()
        {
            if (!_running) return;
            CompositionTarget.Rendering -= OnRendering;
            _running = false;
        }
        private void ResetCamera()
        {
            _currentCamZoom = 1.0;
            _currentCamX = 0.0;
            _currentCamY = 0.0;
            _camScale.ScaleX = 1.0;
            _camScale.ScaleY = 1.0;
            _camTranslate.X = 0.0;
            _camTranslate.Y = 0.0;
            _p1WasPerformingMajorSkill = false;
            _p2WasPerformingMajorSkill = false;
            _skillFocusOwner = null;
            _skillFocusTimer = 0;
            _skillBackgroundFxTimer = 0;
            _skillGlow.Opacity = 0;
            _skillVignette.Opacity = 0;
        }

        private void UpdateCamera(double dt)
        {
            if (player1 == null || player2 == null) return;

            const double stageW = MapLibrary.Width;   // 1024
            const double stageH = MapLibrary.Height;  // 640
            const double minZoom = 1.0;               // Xa hết cỡ: hiện toàn bộ sân đấu
            const double maxZoom = 1.32;              // Đứng sát nhau: phóng to 1.32 lần

            // 1. Lấy tâm của 2 nhân vật
            double p1CenterX = player1.X + player1.Width / 2.0;
            double p2CenterX = player2.X + player2.Width / 2.0;
            double p1CenterY = player1.Y + player1.Height / 2.0;
            double p2CenterY = player2.Y + player2.Height / 2.0;

            double distanceX = Math.Abs(p1CenterX - p2CenterX);
            double distanceY = Math.Abs(p1CenterY - p2CenterY);

            // 2. Tính mức Zoom mục tiêu dựa trên khoảng cách 2 người
            // Khoảng cách <= 180px -> phóng to tối đa (1.32x); >= 680px -> thu nhỏ hết cỡ (1.0x)
            double effectiveDist = Math.Max(distanceX, distanceY * 1.4);
            double t = Math.Clamp((effectiveDist - 180.0) / (680.0 - 180.0), 0.0, 1.0);
            double targetZoom = maxZoom - t * (maxZoom - minZoom);

            // 3. Tính điểm tâm camera cần nhìn vào (giữa 2 nhân vật, hơi ưu tiên tầm chân/mặt đất)
            double midX = (p1CenterX + p2CenterX) / 2.0;
            double midY = Math.Min(500.0, (p1CenterY + p2CenterY) / 2.0 + 35.0);

            // Trong cửa sổ phản ứng, đưa camera vào nhân vật vừa mở chiêu.
            if (_roundEndPhase == RoundEndPhase.KnockoutCloseup && _koFocusTarget != null)
            {
                targetZoom = Math.Max(targetZoom, 2.2);
                midX = _koFocusTarget.X + _koFocusTarget.Width / 2.0;
                midY = _koFocusTarget.Y + _koFocusTarget.Height / 2.0;
            }
            else if (_skillFocusTimer > 0 && _skillFocusOwner != null && !_skillFocusOwner.IsDead)
            {
                targetZoom = Math.Max(targetZoom, 1.8);
                midX = _skillFocusOwner.X + _skillFocusOwner.Width / 2.0;
                midY = _skillFocusOwner.Y + _skillFocusOwner.Height / 2.0;
            }

            // Đưa điểm midX, midY về giữa màn hình sau khi nhân tỷ lệ Zoom
            double targetX = (stageW / 2.0) - midX * targetZoom;
            double targetY = (stageH / 2.0) - midY * targetZoom;

            // 4. Khóa rìa camera không bao giờ lòi viền đen ngoài bản đồ
            double minX = stageW - stageW * targetZoom; // <= 0
            double minY = stageH - stageH * targetZoom; // <= 0
            targetX = Math.Clamp(targetX, minX, 0.0);
            targetY = Math.Clamp(targetY, minY, 0.0);

            // 5. Nội suy mượt (Lerp) để camera lia êm khi 2 nhân vật tốc biến hoặc hất tung
            double smooth = 1.0 - Math.Exp(-8.0 * dt);
            _currentCamZoom += (targetZoom - _currentCamZoom) * smooth;
            _currentCamX += (targetX - _currentCamX) * smooth;
            _currentCamY += (targetY - _currentCamY) * smooth;

            _camScale.ScaleX = _currentCamZoom;
            _camScale.ScaleY = _currentCamZoom;
            _camTranslate.X = _currentCamX;
            _camTranslate.Y = _currentCamY;
        }

        private void TriggerMajorSkillFocus(Entities.Fighter caster, string characterId)
        {
            _skillFocusOwner = caster;
            _skillFocusTimer = SpecialSkillFocusDuration;
            _skillBackgroundFxTimer = SpecialSkillBackgroundFxDuration;

            Color accent = string.Equals(characterId, "Sasuke", StringComparison.OrdinalIgnoreCase)
                ? Color.FromRgb(0x72, 0xA5, 0xFF)
                : Color.FromRgb(0xFF, 0x9A, 0x3D);

            double centerX = Math.Clamp((caster.X + caster.Width / 2.0) / MapLibrary.Width, 0.1, 0.9);
            double centerY = Math.Clamp((caster.Y + caster.Height / 2.0) / MapLibrary.Height, 0.1, 0.9);
            _skillGlow.Fill = new RadialGradientBrush
            {
                Center = new Point(centerX, centerY),
                GradientOrigin = new Point(centerX, centerY),
                RadiusX = 0.82,
                RadiusY = 0.82,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x76, accent.R, accent.G, accent.B), 0.0),
                    new GradientStop(Color.FromArgb(0x35, accent.R, accent.G, accent.B), 0.38),
                    new GradientStop(Color.FromArgb(0x00, accent.R, accent.G, accent.B), 0.86)
                }
            };
            _skillGlow.Opacity = 0.68;
            _skillVignette.Opacity = 0.7;
        }

        private void UpdateMajorSkillBackgroundFx(double dt)
        {
            if (_skillFocusTimer > 0)
                _skillFocusTimer = Math.Max(0, _skillFocusTimer - dt);

            if (_skillBackgroundFxTimer <= 0)
            {
                _skillGlow.Opacity = 0;
                _skillVignette.Opacity = 0;
                if (_skillFocusTimer <= 0)
                    _skillFocusOwner = null;
                return;
            }

            _skillBackgroundFxTimer = Math.Max(0, _skillBackgroundFxTimer - dt);
            double fade = _skillBackgroundFxTimer / SpecialSkillBackgroundFxDuration;
            _skillGlow.Opacity = 0.68 * fade;
            _skillVignette.Opacity = 0.7 * fade;

            if (_skillFocusTimer <= 0)
                _skillFocusOwner = null;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs)e).RenderingTime;
            if (_lastRender == TimeSpan.Zero) { _lastRender = now; return; }

            double dt = (now - _lastRender).TotalSeconds;
            if (dt <= 0) return;              // WPF đôi khi báo trùng một khung
            _lastRender = now;
            if (dt > 0.05) dt = 0.05;         // tránh nhân vật "nhảy vọt" khi bị khựng

            if (player1 == null || player2 == null) return;

            // Tạm dừng trận đấu trong lúc hiện thông báo kết quả hiệp.
            if (_isRoundEnding)
            {
                if (_roundEndPhase == RoundEndPhase.KnockoutCloseup)
                {
                    UpdateCamera(dt);
                    _roundEndDelayTimer -= dt;
                    double fade = Math.Clamp(_roundEndDelayTimer / KnockoutCloseupDuration, 0, 1);
                    _koFlash.Opacity = 0.28 * fade;
                    _koText.Opacity = Math.Min(1, (KnockoutCloseupDuration - _roundEndDelayTimer) * 4);
                    if (_roundEndDelayTimer <= 0)
                    {
                        _roundEndPhase = RoundEndPhase.ZoomOut;
                        _roundEndDelayTimer = KnockoutZoomOutDuration;
                    }
                    return;
                }

                if (_roundEndPhase == RoundEndPhase.ZoomOut)
                {
                    UpdateCamera(dt);
                    _roundEndDelayTimer -= dt;
                    if (_roundEndDelayTimer <= 0)
                    {
                        _roundEndPhase = RoundEndPhase.Aftermath;
                        _roundEndDelayTimer = PostKnockoutActionDuration;
                        _isRoundEnding = false;
                        Engine.InputManager.SetInputSuppressed(true);
                        _koOverlay.Visibility = Visibility.Collapsed;
                    }
                    return;
                }

                if (_roundEndPhase == RoundEndPhase.WinnerAnnouncement)
                {
                    _roundEndDelayTimer -= dt;
                    if (_roundEndDelayTimer <= 0)
                    {
                        _isRoundEnding = false;
                        _roundEndPhase = RoundEndPhase.None;
                        Engine.InputManager.SetInputSuppressed(false);
                        Engine.InputManager.Clear();
                        HandleRoundEnd(_pendingWinnerName, _pendingWinnerIndex);
                    }
                    return;
                }
            }

            if (_roundEndPhase == RoundEndPhase.Aftermath)
            {
                _roundEndDelayTimer -= dt;
                if (_roundEndDelayTimer <= 0)
                {
                    _roundEndPhase = RoundEndPhase.WinnerAnnouncement;
                    _isRoundEnding = true;
                    _roundEndDelayTimer = 2.5;
                    _koFocusTarget = null;
                    _roundAnnouncementText.Text = _pendingWinnerName == null
                        ? $"ROUND {_currentRound} — HÒA!"
                        : $"ROUND {_currentRound} — {_pendingWinnerName} THẮNG!";
                    _roundAnnouncement.Visibility = Visibility.Visible;
                    return;
                }
            }

            player1.UpdateLogic(dt);
            player2.UpdateLogic(dt);

            bool p1InMajorSkill = player1.IsPerformingMajorSkill;
            bool p2InMajorSkill = player2.IsPerformingMajorSkill;
            if (p1InMajorSkill && !_p1WasPerformingMajorSkill)
                TriggerMajorSkillFocus(player1, SelectedP1);
            else if (p2InMajorSkill && !_p2WasPerformingMajorSkill)
                TriggerMajorSkillFocus(player2, SelectedP2);

            _p1WasPerformingMajorSkill = p1InMajorSkill;
            _p2WasPerformingMajorSkill = p2InMajorSkill;
            UpdateMajorSkillBackgroundFx(dt);

            player1.TryHit(player2);
            player2.TryHit(player1);
            UpdateCamera(dt);
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var proj = _projectiles[i];
                var target = proj.Owner == player1 ? (Entities.Fighter)player2 : player1;
                proj.Update(dt, target, CurrentMap.Obstacles, MapLibrary.Width);

                if (!proj.IsActive)
                {
                    GameCanvas.Children.Remove(proj.Sprite);
                    _projectiles.RemoveAt(i);
                }
            }

            // [Phát thêm] Cập nhật và tự động xóa hiệu ứng bụi khi chạy hết 7 frame
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.Update(dt);
                if (effect.IsFinished)
                {
                    GameCanvas.Children.Remove(effect.Sprite);
                    _effects.RemoveAt(i);
                }
            }

            // Chỉ cập nhật thanh máu khi máu thật sự đổi
            if (player1.Hp != _shownHp1 || player2.Hp != _shownHp2)
            {
                _shownHp1 = player1.Hp;
                _shownHp2 = player2.Hp;
                UpdateHud(player1.Hp, player2.Hp, _maxHealth);
            }

            // [MỚI] Thanh chakra
            if (Math.Abs(player1.Chakra - _shownChakra1) > 0.1 || Math.Abs(player2.Chakra - _shownChakra2) > 0.1)
            {
                _shownChakra1 = player1.Chakra;
                _shownChakra2 = player2.Chakra;
                UpdateChakra(player1.Chakra, player2.Chakra, player1.MaxChakra);
            }

            if (Math.Abs(player1.Guard - _shownGuard1) > 0.1 || Math.Abs(player2.Guard - _shownGuard2) > 0.1 ||
                player1.ShowGuardBar != _shownGuardVis1 || player2.ShowGuardBar != _shownGuardVis2)
            {
                _shownGuard1 = player1.Guard;
                _shownGuard2 = player2.Guard;
                _shownGuardVis1 = player1.ShowGuardBar;
                _shownGuardVis2 = player2.ShowGuardBar;
                UpdateGuard(player1.Guard, player2.Guard, player1.MaxGuard, player1.ShowGuardBar, player2.ShowGuardBar);
            }


            // [MỚI] Đồng hồ đếm ngược (tính theo dt nên dừng game là đồng hồ dừng theo)
            // [Phát thêm] Chỉ đếm ngược khi có giới hạn thời gian (MatchSeconds > 0), bỏ qua nếu chọn Vô hạn
            if (MatchSeconds > 0)
            {
                _timeLeft -= dt;
                int secs = (int)Math.Ceiling(Math.Max(0, _timeLeft));
                if (secs != _shownTime)
                {
                    _shownTime = secs;
                    Hud.SetTime(secs);
                }
            }

            if (player1.IsDead && player2.IsDead) BeginRoundEnd(null, 0);
            else if (player1.IsDead) BeginRoundEnd(PlayerLabel(2, SelectedP2), 2);
            else if (player2.IsDead) BeginRoundEnd(PlayerLabel(1, SelectedP1), 1);
            else if (MatchSeconds > 0 && _timeLeft <= 0)
            {
                if (player1.Hp > player2.Hp) BeginRoundEnd(PlayerLabel(1, SelectedP1), 1);
                else if (player2.Hp > player1.Hp) BeginRoundEnd(PlayerLabel(2, SelectedP2), 2);
                else BeginRoundEnd(null, 0);
            }

        }

        public void ShowMenu()
        {
            _roundAnnouncement.Visibility = Visibility.Collapsed;
            _koOverlay.Visibility = Visibility.Collapsed;
            StopDemo();
            StopLoop();
            ResetCamera();
            _isRoundEnding = false;
            _roundEndDelayTimer = 0;
            _roundEndPhase = RoundEndPhase.None;
            _koFocusTarget = null;
            BleachVsNarutoMini.Engine.InputManager.SetInputSuppressed(false);
            BleachVsNarutoMini.Engine.InputManager.Clear();
            Hud.Visibility = Visibility.Collapsed;
            GameCanvas.Children.Clear();
            _projectiles.Clear();
            _effects.Clear();

            var titleView = new TitleView();
            titleView.PlayClicked += ShowCharacterSelect;
            _screenHost.Content = titleView;
        }
        public void ShowCharacterSelect()
        {
            var charView = new CharacterSelectView(SelectedP1, SelectedP2, P1CustomName, P2CustomName);
            charView.BackClicked += ShowMenu;
            charView.NextClicked += (p1Id, p2Id, p1Name, p2Name) =>
            {
                SelectedP1 = p1Id;
                SelectedP2 = p2Id;
                P1CustomName = p1Name;
                P2CustomName = p2Name;
                ShowMapSelect();
            };
            _screenHost.Content = charView;
        }
        public void ShowMapSelect()
        {
            var mapView = new MapSelectView(SelectedMap, MatchSeconds);
            mapView.BackClicked += ShowCharacterSelect;
            mapView.StartBattleClicked += (map, seconds) =>
            {
                SelectedMap = map;
                MatchSeconds = seconds;
                StartNewMatch();
            };
            _screenHost.Content = mapView;
        }


        public void StartGame()
        {
            _roundAnnouncement.Visibility = Visibility.Collapsed;
            _koOverlay.Visibility = Visibility.Collapsed;
            StopDemo();
            ResetCamera();
            BleachVsNarutoMini.Engine.InputManager.SetInputSuppressed(false);
            BleachVsNarutoMini.Engine.InputManager.Clear();
            _screenHost.Content = null;
            GameCanvas.Children.Clear();
            _projectiles.Clear();
            _effects.Clear(); // [Phát thêm] Xóa sạch hiệu ứng bụi trước khi bắt đầu trận mới

            CurrentMap = MapLibrary.Get(SelectedMap);
            MapRenderer.Draw(MapLayer, CurrentMap);

            p1Health = _maxHealth;
            p2Health = _maxHealth;

            Hud.Visibility = Visibility.Visible;
            Hud.SetNames($"{P1CustomName} ({CharacterSelectView.DisplayName(SelectedP1)})",
                         $"{P2CustomName} ({CharacterSelectView.DisplayName(SelectedP2)})");   // [SỬA] hiện tên nhân vật
            Hud.SetMatchScore(_p1Wins, _p2Wins, _currentRound);
            UpdateHud(p1Health, p2Health, _maxHealth);
            UpdateChakra(200, 200, 200);                                          // [MỚI] [Phát thêm] Đồng bộ mức Chakra khởi điểm 200
            UpdateGuard(60, 60, 60); // Khởi tạo thanh chống đỡ đầy 60/60

            // [MỚI] Đặt lại đồng hồ và HUD cho trận mới
            _shownHp1 = -1;
            _shownHp2 = -1;
            _shownChakra1 = -1; 
            _shownChakra2 = -1;
            _shownGuard1 = -1;
            _shownGuard2 = -1;
            _isRoundEnding = false;
            _roundEndDelayTimer = 0;
            _roundEndPhase = RoundEndPhase.None;
            _koFocusTarget = null;
            _timeLeft = MatchSeconds;
            _shownTime = MatchSeconds;
            if (MatchSeconds > 0) Hud.SetTime(MatchSeconds);
            else Hud.SetTimeInfinite();      // chế độ vô hạn: hiện ∞

            if (GameStarted != null) GameStarted(SelectedP1, SelectedP2, SelectedMap);   // [SỬA]

            //  ĐƯA NHÂN VẬT LÊN VÕ ĐÀI 
            // [SỬA] Tạo nhân vật theo lựa chọn (xem hàm CreateFighter bên dưới)
            player1 = CreateFighter(SelectedP1);
            player2 = CreateFighter(SelectedP2);
            // [MỚI] Nhân vật nào cũng được: P1 đứng trái + dùng phím P1, P2 đứng phải + dùng phím P2
            player1.AssignPlayer(1, P1StartX);
            player2.AssignPlayer(2, P2StartX);
            player1.DisplayName = P1CustomName; // <--- THÊM: Gán tên cho P1
            player2.DisplayName = P2CustomName; // <--- THÊM: Gán tên cho P2
            player1.Opponent = player2;
            player2.Opponent = player1;
            player1.OnNotEnoughChakra += () => Hud.WarnLowChakra(1);
            player2.OnNotEnoughChakra += () => Hud.WarnLowChakra(2);
            GameCanvas.Children.Add(player1.Sprite);
            GameCanvas.Children.Add(player1.NameTag); // <--- THÊM: Vẽ bảng tên P1 lên võ đài
            GameCanvas.Children.Add(player2.Sprite);
            GameCanvas.Children.Add(player2.NameTag); // <--- THÊM: Vẽ bảng tên P2 lên võ đài
            this.Focus();
            StartLoop();
            if (DemoMode) StartDemo();
        }

        // Tạo nhân vật theo id chọn ở menu. Việc gắn OnSpawnProjectile đặt luôn ở đây.
        // Muốn thêm nhân vật mới: thêm một nhánh ở đây và một dòng trong MainMenuView.Characters.
        private Entities.Fighter CreateFighter(string id)
        {
            if (id == "Sasuke")
            {
                var s = new Entities.Sasuke
                {
                    StageWidth = MapLibrary.Width,
                    Platforms = CurrentMap.Obstacles
                };
                s.OnSpawnProjectile += AddProjectile;
                s.OnSpawnEffect += AddEffect; // [Phát thêm] Lắng nghe hiệu ứng bụi của Sasuke
                return s;
            }

            var n = new Entities.Naruto
            {
                StageWidth = MapLibrary.Width,
                Platforms = CurrentMap.Obstacles
            };
            n.BeastSkill.AttachToCanvas(GameCanvas, MapLibrary.Width, n.GroundY);
            n.OnSpawnProjectile += AddProjectile;
            n.OnSpawnEffect += AddEffect; // [Phát thêm] Lắng nghe hiệu ứng bụi của Naruto
            return n;
        }

        // "PLAYER 1 - Naruto"
        private static string PlayerName(int index, string characterId)
        {
            return "PLAYER " + index + " - " + CharacterSelectView.DisplayName(characterId);
        }

        private string PlayerLabel(int index, string characterId)
        {
            string customName = index == 1 ? P1CustomName : P2CustomName;
            return $"{customName.ToUpper()} ({CharacterSelectView.DisplayName(characterId).ToUpper()})";
        }

        private void AddProjectile(Entities.Projectile proj)
        {
            _projectiles.Add(proj);
            GameCanvas.Children.Add(proj.Sprite);
        }

        // [Phát thêm] Đưa hiệu ứng bụi lên GameCanvas
        private void AddEffect(Entities.DustEffect effect)
        {
            _effects.Add(effect);
            GameCanvas.Children.Add(effect.Sprite);
        }

        private void BeginRoundEnd(string? winnerName, int winnerIndex)
        {
            if (_roundEndPhase != RoundEndPhase.None) return;

            _isRoundEnding = true;
            _pendingWinnerName = winnerName;
            _pendingWinnerIndex = winnerIndex;

            _koFocusTarget = player1.IsDead ? player1 : player2.IsDead ? player2 : null;
            if (_koFocusTarget != null)
            {
                _roundEndPhase = RoundEndPhase.KnockoutCloseup;
                _roundEndDelayTimer = KnockoutCloseupDuration;
                _koFlash.Opacity = 0.28;
                _koText.Opacity = 0;
                _koOverlay.Visibility = Visibility.Visible;
                _roundAnnouncement.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Hết giờ thì không phát hiệu ứng K.O.; hiện thông báo kết quả như trước.
                _roundEndPhase = RoundEndPhase.WinnerAnnouncement;
                _roundEndDelayTimer = 2.5;
                _roundAnnouncementText.Text = winnerName == null
                    ? $"ROUND {_currentRound} — HÒA!"
                    : $"ROUND {_currentRound} — {winnerName} THẮNG!";
                _roundAnnouncement.Visibility = Visibility.Visible;
            }
        }

        // Xử lý kết thúc từng hiệp theo luật BO3 (ai chạm 2 trận thắng trước thì thắng chung cuộc)
        private void HandleRoundEnd(string? winnerName, int winnerIndex)
        {
            StopDemo();
            StopLoop();

            if (winnerIndex == 1)
            {
                _p1Wins++;
                if (_p1Wins < 2)
                {
                    _currentRound++;
                    StartGame();
                    return;
                }
            }
            else if (winnerIndex == 2)
            {
                _p2Wins++;
                if (_p2Wins < 2)
                {
                    _currentRound++;
                    StartGame();
                    return;
                }
            }
            else
            {
                // Hiệp hòa: không cộng điểm cho ai, đánh lại hiệp hiện tại để phân thắng bại
                StartGame();
                return;
            }

            ShowGameOver(winnerName, winnerIndex);
        }

        // Hàm ShowGameOver:
        // [SỬA] winnerName = null nghĩa là HÒA
        private void StartNewMatch()
        {
            _p1Wins = 0;
            _p2Wins = 0;
            _currentRound = 1;
            StartGame();
        }

        

        // [SỬA] winnerName = null nghĩa là HÒA
        public void ShowGameOver(string? winnerName, int winnerIndex = 0)
        {
            StopDemo();
            StopLoop(); // Dừng nhân vật khi có người thắng

            var over = new GameOverView(winnerName, winnerIndex, _p1Wins, _p2Wins);
            over.ReplayClicked += StartNewMatch;
            over.MenuClicked += ShowMenu;
            _screenHost.Content = over;
        }

        public void UpdateHud(double p1Health, double p2Health, double maxHealth = 100)
        {
            _maxHealth = maxHealth;
            Hud.SetHealth(p1Health, p2Health, maxHealth);
        }

        // Cập nhật thanh chakra
        public void UpdateChakra(double p1Chakra, double p2Chakra, double maxChakra = 100)
        {
            Hud.SetChakra(p1Chakra, p2Chakra, maxChakra);
        }
        // [Phát thêm] Cập nhật thanh chống đỡ
        public void UpdateGuard(double p1Guard, double p2Guard, double maxGuard = 60, bool showP1 = false, bool showP2 = false)
        {
            Hud.SetGuard(p1Guard, p2Guard, maxGuard, showP1, showP2);
        }

        private void StartDemo()
        {
            double p1 = _maxHealth;
            double p2 = _maxHealth;

            _demoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _demoTimer.Tick += delegate
            {
                p1 -= 1;
                p2 -= 2;
                UpdateHud(p1, p2, _maxHealth);

                if (p2 <= 0) ShowGameOver("Player 1");
                else if (p1 <= 0) ShowGameOver("Player 2");
            };
            _demoTimer.Start();
        }

        private void StopDemo()
        {
            if (_demoTimer != null)
            {
                _demoTimer.Stop();
                _demoTimer = null;
            }
        }
        [DllImport("imm32.dll")]
        private static extern IntPtr ImmAssociateContext(IntPtr hWnd, IntPtr hIMC);

        private const int WM_CHAR = 0x0102;
        private const int WM_DEADCHAR = 0x0103;
        private const int WM_SYSCHAR = 0x0106;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                // Ngắt hoàn toàn ngữ cảnh bộ gõ (IME/Unikey) gắn vào cửa sổ game
                ImmAssociateContext(hwnd, IntPtr.Zero);
            }
            ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
        }

        protected override void OnClosed(EventArgs e)
        {
            StopLoop();
            StopDemo();
            Engine.InputManager.Clear();
            ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;
            base.OnClosed(e);
        }
        private void OnThreadPreprocessMessage(ref MSG msg, ref bool handled)
        {
            if (!IsActive || Keyboard.FocusedElement is TextBox)
                return;

            int message = msg.message;

            // 1. Nuốt sạch ký tự Unicode do Unikey/EVKey tự động bơm vào (ă, â, ê, ô, ơ, ư, đ...)
            if (message == WM_CHAR || message == WM_DEADCHAR || message == WM_SYSCHAR)
            {
                handled = true;
                return;
            }

            // 2. Chặn phím Backspace ảo do Unikey gửi để xóa chữ khi gõ Telex (s + w -> ư)
            if (message == WM_KEYDOWN || message == WM_KEYUP || message == WM_SYSKEYDOWN || message == WM_SYSKEYUP)
            {
                int vk = msg.wParam.ToInt32();
                int scanCode = (int)((msg.lParam.ToInt64() >> 16) & 0xFF);
                if (vk == 0x08 && scanCode == 0)
                {
                    handled = true;
                }
            }
        }

        private static Key Normalize(KeyEventArgs e)
        {
            var key = e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;

            if (key >= Key.NumPad0 && key <= Key.NumPad9)
                key = key - Key.NumPad0 + Key.D0;

            return key;
        }

        private bool _isFullScreen = false;

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            var key = Normalize(e);

            if (key == Key.F11)
            {
                if (!e.IsRepeat) ToggleFullScreen();
                return;
            }

            BleachVsNarutoMini.Engine.InputManager.KeyDown(key);
        }

        private void ToggleFullScreen()
        {
            _isFullScreen = !_isFullScreen;
            if (_isFullScreen)
            {
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Maximized;
            }
            else
            {
                WindowStyle = WindowStyle.SingleBorderWindow;
                WindowState = WindowState.Normal;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            BleachVsNarutoMini.Engine.InputManager.KeyUp(Normalize(e));
        }
        
    }
}
