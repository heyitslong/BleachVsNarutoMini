using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using BleachVsNarutoMini.Entities;

namespace BleachVsNarutoMini.Engine
{
    public sealed class ChaosModifierManager
    {
        private readonly Canvas _gameCanvas;
        private readonly double _stageWidth;
        private readonly double _groundY;

        // --- 1. Bom Hẹn Giờ (Hot Potato) ---
        private Fighter? _bombHolder;
        private double _bombTimer;
        private readonly Border _bombVisual;
        private readonly TextBlock _bombText;

        // --- 2. Sàn Băng Giá (Ice Floor) ---
        private double _iceTimer;
        private readonly Rectangle _iceOverlay;
        public bool IsIceFloorActive => _iceTimer > 0;

        // --- 3. Vô Hạn Chakra (Mana Overdrive) ---
        private double _overdriveTimer;
        public bool IsManaOverdriveActive => _overdriveTimer > 0;

        // --- 4. Vòng Bo Lửa Thu Hẹp (Fire Arena Ring) ---
        private double _fireRingTimer;
        private double _fireWallWidth;
        private double _chaseTimer;
        private Fighter? _fugitive;
        private Fighter? _hunter;
        public bool IsChaseActive => _chaseTimer > 0 && _fugitive != null && _hunter != null;

        private double _lowGravityTimer;
        private double _gravityScale = 1.0;
        public bool IsLowGravityActive => _lowGravityTimer > 0;
        public double GravityMultiplier => IsLowGravityActive ? _gravityScale : 1.0;

        private double _ricochetTimer;
        public bool IsRicochetActive => _ricochetTimer > 0;

        public bool IsFireRingActive => _fireRingTimer > 0;
        private double _fireTickAcc;
        private readonly Rectangle _leftFireWall;
        private readonly Rectangle _rightFireWall;

        public event Action<DustEffect>? OnSpawnVisualEffect;

        public ChaosModifierManager(Canvas gameCanvas, double stageWidth, double groundY)
        {
            _gameCanvas = gameCanvas;
            _stageWidth = stageWidth;
            _groundY = groundY;

            // Visual quả bom lơ lửng trên đầu người giữ bom
            _bombText = new TextBlock
            {
                Text = "💣 12s",
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"),
                FontSize = 14,
                FontWeight = FontWeights.Black,
                Foreground = Brushes.White
            };
            _bombVisual = new Border
            {
                Padding = new Thickness(8, 3, 8, 3),
                Background = new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xEB, 0x3B)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(12),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = _bombText
            };
            Panel.SetZIndex(_bombVisual, 15);

            // Visual lớp băng phủ trên mặt đất
            _iceOverlay = new Rectangle
            {
                Width = _stageWidth,
                Height = 26,
                Fill = new LinearGradientBrush(
                    Color.FromArgb(190, 129, 212, 250),
                    Color.FromArgb(90, 225, 245, 254),
                    90),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(_iceOverlay, 0);
            Canvas.SetTop(_iceOverlay, _groundY - 6);
            Panel.SetZIndex(_iceOverlay, 1);

            // Visual 2 bức tường lửa ép từ 2 biên vào
            _leftFireWall = CreateFireWallBrush(fromLeft: true);
            _rightFireWall = CreateFireWallBrush(fromLeft: false);
        }

        private static Rectangle CreateFireWallBrush(bool fromLeft)
        {
            var gradient = new LinearGradientBrush
            {
                StartPoint = fromLeft ? new Point(0, 0.5) : new Point(1, 0.5),
                EndPoint = fromLeft ? new Point(1, 0.5) : new Point(0, 0.5),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(220, 255, 61, 0), 0.0),
                    new GradientStop(Color.FromArgb(140, 255, 111, 0), 0.55),
                    new GradientStop(Color.FromArgb(25, 255, 193, 7), 1.0)
                }
            };

            var rect = new Rectangle
            {
                Width = 0,
                Height = 640,
                Fill = gradient,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Canvas.SetTop(rect, 0);
            Panel.SetZIndex(rect, 6);
            return rect;
        }

        public void AttachVisuals()
        {
            if (!_gameCanvas.Children.Contains(_iceOverlay))
                _gameCanvas.Children.Add(_iceOverlay);
            if (!_gameCanvas.Children.Contains(_leftFireWall))
                _gameCanvas.Children.Add(_leftFireWall);
            if (!_gameCanvas.Children.Contains(_rightFireWall))
                _gameCanvas.Children.Add(_rightFireWall);
            if (!_gameCanvas.Children.Contains(_bombVisual))
                _gameCanvas.Children.Add(_bombVisual);
        }

        public void Reset()
        {
            _bombHolder = null;
            _bombTimer = 0;
            _bombVisual.Visibility = Visibility.Collapsed;

            _iceTimer = 0;
            _iceOverlay.Visibility = Visibility.Collapsed;

            _overdriveTimer = 0;

            _fireRingTimer = 0;
            _fireWallWidth = 0;
            _fireTickAcc = 0;
            _leftFireWall.Visibility = Visibility.Collapsed;
            _rightFireWall.Visibility = Visibility.Collapsed;

            _chaseTimer = 0;
            _fugitive = null;
            _hunter = null;

            _lowGravityTimer = 0;
            _gravityScale = 1.0;

            _ricochetTimer = 0;
        }

        // --- CÁC HÀM KÍCH HOẠT TỪ GAMEWINDOW ---

        public void StartHotPotatoBomb(Fighter initialHolder, double duration = 12.0)
        {
            AttachVisuals();
            _bombHolder = initialHolder;
            _bombTimer = duration;
            _bombVisual.Visibility = Visibility.Visible;
            UpdateBombVisualPosition();
        }

        public void StartIceFloor(double duration = 15.0)
        {
            AttachVisuals();
            _iceTimer = duration;
            _iceOverlay.Visibility = Visibility.Visible;
        }

        public void StartManaOverdrive(Fighter p1, Fighter p2, double duration = 10.0)
        {
            _overdriveTimer = duration;
            p1.RefillFullChakra();
            p2.RefillFullChakra();
        }

        public void StartFireArenaRing(double duration = 15.0)
        {
            AttachVisuals();
            _fireRingTimer = duration;
            _fireWallWidth = 40;
            _fireTickAcc = 0;
            _leftFireWall.Visibility = Visibility.Visible;
            _rightFireWall.Visibility = Visibility.Visible;
        }
        public void StartFugitiveChase(Fighter fugitive, Fighter hunter, double duration = 8.0)
        {
            _fugitive = fugitive;
            _hunter = hunter;
            _chaseTimer = duration;
        }

        public void StartLowGravity(double multiplier = 0.45, double duration = 10.0)
        {
            _gravityScale = multiplier;
            _lowGravityTimer = duration;
        }

        public void StartRicochet(double duration = 10.0)
        {
            _ricochetTimer = duration;
        }
        /// <summary>
        /// Gọi mỗi khi có đòn đánh hoặc phi tiêu trúng đích để chuyền quả bom sang đối thủ
        /// </summary>
        public void NotifyFighterHit(Fighter attacker, Fighter victim)
        {
            if (_bombHolder != null && ReferenceEquals(_bombHolder, attacker) && !victim.IsDead)
            {
                _bombHolder = victim;
                UpdateBombVisualPosition();
            }
        }

        /// <summary>
        /// Gọi khi 2 nhân vật hoán đổi nhân vật (SwapPlayersCharacters) để giữ bom đúng người chơi
        /// </summary>
        public void ReplaceFighterReference(Fighter oldFighter, Fighter newFighter)
        {
            if (ReferenceEquals(_bombHolder, oldFighter))
                _bombHolder = newFighter;
            if (ReferenceEquals(_fugitive, oldFighter))
                _fugitive = newFighter;
            if (ReferenceEquals(_hunter, oldFighter))
                _hunter = newFighter;
        }

        public void Update(double dt, Fighter p1, Fighter p2, out bool hpChanged, Action<string>? showBanner = null)
        {
            hpChanged = false;

            // 1. Cập nhật Bom Hẹn Giờ
            if (_bombHolder != null)
            {
                if (_bombHolder.IsDead)
                {
                    _bombHolder = null;
                    _bombVisual.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _bombTimer -= dt;
                    UpdateBombVisualPosition();

                    if (_bombTimer <= 0)
                    {
                        var victim = _bombHolder;
                        _bombHolder = null;
                        _bombVisual.Visibility = Visibility.Collapsed;

                        victim.ChangeHpBy(-70);
                        victim.LaunchUpwardFromExplosion();
                        hpChanged = true;

                        double cx = victim.Bounds.Left + victim.Bounds.Width / 2.0;
                        double cy = victim.Bounds.Top + victim.Bounds.Height / 2.0;
                        OnSpawnVisualEffect?.Invoke(new DustEffect(
                            "Assets/effect/HieuUngNaruto/narutoHUdichchuyen", 1, 4, 0.06,
                            cx, cy, 170, 170,
                            isCenterY: true, groundOffsetY: 0, facingRight: true, zIndex: 8,
                            followOwner: null, followState: FighterState.Idle, offsetX: 0, offsetY: 0, loop: false));
                    }
                }
            }

            // 2. Cập nhật Sàn Băng
            if (_iceTimer > 0)
            {
                _iceTimer = Math.Max(0, _iceTimer - dt);
                if (_iceTimer <= 0)
                    _iceOverlay.Visibility = Visibility.Collapsed;
            }

            // 3. Cập nhật Vô Hạn Chakra
            if (_overdriveTimer > 0)
            {
                _overdriveTimer = Math.Max(0, _overdriveTimer - dt);
                p1.RefillFullChakra();
                p2.RefillFullChakra();
            }

            // 4. Cập nhật Vòng Bo Lửa
            if (_fireRingTimer > 0)
            {
                _fireRingTimer = Math.Max(0, _fireRingTimer - dt);

                double maxWall = (_stageWidth - 364.0) / 2.0;
                _fireWallWidth = Math.Min(maxWall, _fireWallWidth + 65.0 * dt);

                _leftFireWall.Width = _fireWallWidth;
                Canvas.SetLeft(_leftFireWall, 0);

                _rightFireWall.Width = _fireWallWidth;
                Canvas.SetLeft(_rightFireWall, _stageWidth - _fireWallWidth);

                _fireTickAcc += dt;
                bool applyBurnTick = _fireTickAcc >= 0.5;
                if (applyBurnTick) _fireTickAcc = 0;

                ApplyFireWallPushAndBurn(p1, applyBurnTick, ref hpChanged);
                ApplyFireWallPushAndBurn(p2, applyBurnTick, ref hpChanged);

                if (_fireRingTimer <= 0)
                {
                    _leftFireWall.Visibility = Visibility.Collapsed;
                    _rightFireWall.Visibility = Visibility.Collapsed;
                }
            }

            // 5. Cập nhật Giảm Trọng Lực (Low Gravity)
            if (_lowGravityTimer > 0)
            {
                _lowGravityTimer = Math.Max(0, _lowGravityTimer - dt);
                if (_lowGravityTimer <= 0)
                    _gravityScale = 1.0;
            }

            // 6. Cập nhật Đạn Dội Tường (Ricochet)
            if (_ricochetTimer > 0)
            {
                _ricochetTimer = Math.Max(0, _ricochetTimer - dt);
            }

            // 7. Cập nhật Truy Đuổi 8s (chỉ kết thúc khi người chạy bị đánh thường hạ gục hoặc hết 8 giây)
            if (IsChaseActive && _fugitive != null && _hunter != null)
            {
                if (_fugitive.IsDead || _hunter.IsDead)
                {
                    _chaseTimer = 0;
                    _fugitive = null;
                    _hunter = null;
                }
                else
                {
                    _chaseTimer -= dt;
                    if (_chaseTimer <= 0)
                    {
                        string fugitiveName = _fugitive.DisplayName.ToUpper();
                        _chaseTimer = 0;
                        _fugitive = null;
                        _hunter = null;
                        showBanner?.Invoke($"🛡️ {fugitiveName} THOÁT THÂN THÀNH CÔNG!");
                    }
                }
            }
        }

        private void ApplyFireWallPushAndBurn(Fighter f, bool burnTick, ref bool hpChanged)
        {
            if (f.IsDead) return;

            double leftEdge = _fireWallWidth;
            double rightEdge = _stageWidth - _fireWallWidth;
            double bodyCenter = f.Bounds.Left + f.Bounds.Width / 2.0;

            if (bodyCenter < leftEdge || bodyCenter > rightEdge)
            {
                if (burnTick)
                {
                    f.ChangeHpBy(-9); // 9 HP mỗi 0.5s = 18 HP/giây
                    hpChanged = true;
                }
            }
        }

        private void UpdateBombVisualPosition()
        {
            if (_bombHolder == null) return;

            int sec = Math.Max(1, (int)Math.Ceiling(_bombTimer));
            _bombText.Text = $"💣 {sec}s";

            // Nhấp nháy cảnh báo nhanh khi còn dưới 3 giây
            if (_bombTimer <= 3.0)
            {
                bool flash = ((int)(_bombTimer * 10) % 2) == 0;
                _bombVisual.Background = flash
                    ? new SolidColorBrush(Color.FromRgb(0xFF, 0xEB, 0x3B))
                    : new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F));
                _bombText.Foreground = flash ? Brushes.Black : Brushes.White;
            }
            else
            {
                _bombVisual.Background = new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F));
                _bombText.Foreground = Brushes.White;
            }

            double centerX = _bombHolder.Bounds.Left + _bombHolder.Bounds.Width / 2.0;
            Canvas.SetLeft(_bombVisual, centerX - 36);
            Canvas.SetTop(_bombVisual, Math.Max(10, _bombHolder.Bounds.Top - 56));
        }

        public bool IsHoldingBomb(Fighter f) => _bombHolder != null && ReferenceEquals(_bombHolder, f);
        public bool IsFugitive(Fighter f) => IsChaseActive && ReferenceEquals(_fugitive, f);
        public bool IsHunter(Fighter f) => IsChaseActive && ReferenceEquals(_hunter, f);
    }
}