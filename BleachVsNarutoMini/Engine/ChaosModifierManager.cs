using System;
using System.Collections.Generic;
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

        // --- 2. Vòng Bo Lửa Thu Hẹp (Fire Arena Ring) ---
        private double _fireRingTimer;
        private double _fireWallWidth;
        public bool IsFireRingActive => _fireRingTimer > 0;
        private double _fireTickAcc;
        private readonly Rectangle _leftFireWall;
        private readonly Rectangle _rightFireWall;

        // --- 3. Ngưng Đọng Thời Gian (Za Warudo - 4s) ---
        private double _timeStopTimer;
        private Fighter? _timeStopCaster;
        private Fighter? _timeStopVictim;
        private int _timeStopStoredDamage;
        private readonly Rectangle _timeStopOverlay;
        private readonly Border _timeStopBadge;
        private readonly TextBlock _timeStopText;
        public bool IsTimeStopActive => _timeStopTimer > 0 && _timeStopVictim != null;

        // --- 4. Ảnh Phân Thân Hội Đồng (Shadow Clones - 10s) ---
        private sealed class CloneSample
        {
            public double Time;
            public double X;
            public double Y;
            public bool FacingRight;
            public ImageSource? Source;
        }
        private sealed class ShadowCloneVisual
        {
            public Image Sprite = null!;
            public ScaleTransform Flip = null!;
            public double Delay;
            public double OffsetX;
            public bool Alive;
            public double AttackCooldown;
        }
        private double _cloneTimer;
        private Fighter? _cloneOwner;
        private double _cloneClock;
        private readonly List<CloneSample> _cloneHistory = new();
        private readonly List<ShadowCloneVisual> _clones = new();
        public bool IsShadowClonesActive => _cloneTimer > 0 && _cloneOwner != null;

        // --- 5. Thiên Thạch Giáng Thế (Meteor Shower - 10s) ---
        private sealed class MeteorHazard
        {
            public double TargetX;
            public double WarningTimer;
            public bool Falling;
            public double X;
            public double Y;
            public Ellipse WarningRing = null!;
            public Ellipse MeteorBall = null!;
        }
        private double _meteorShowerTimer;
        private double _meteorSpawnAcc;
        private readonly List<MeteorHazard> _meteors = new();
        private readonly Rectangle _meteorSkyTint;

        // --- 6. Nhất Kích Tất Sát 1 HP (Sudden Death - 8s) ---
        private double _suddenDeathTimer;
        private int _savedHp1;
        private int _savedHp2;
        private readonly Border _suddenDeathBorder;
        public bool IsSuddenDeathActive => _suddenDeathTimer > 0;

        // --- 7. Thu Nhỏ Tí Hon (Mini Mode - 12s) ---
        private double _miniModeTimer;
        public bool IsMiniModeActive => _miniModeTimer > 0;

        // --- 8. Rối Bóng Đồng Bộ (Puppet Master - 6s) ---
        private double _puppetTimer;
        private Fighter? _puppetMaster;
        private Fighter? _puppetVictim;
        private readonly Line _puppetThread;
        public bool IsPuppetActive => _puppetTimer > 0 && _puppetMaster != null && _puppetVictim != null;

        // --- 9. Phép Thế Thân Khúc Gỗ (Prop Hunt - 12s) ---
        private sealed class LogPropItem
        {
            public FrameworkElement Visual { get; init; } = null!;
            public bool IsRealPlayer { get; init; }
            public double X { get; set; }
            public double Y { get; set; }
            public double Vx { get; set; }
            public double Vy { get; set; }
            public double AiDecisionTimer { get; set; }
            public double WobblePhase { get; set; }
            public bool Destroyed { get; set; }
        }
        private bool _isPropHuntActive;
        private double _propHuntTimer;
        private Fighter? _propHider;
        private Fighter? _propSeeker;
        private int _propHiderStartHp;
        private readonly List<LogPropItem> _propLogs = new();

        private string? _pendingBannerMessage;

        public event Action<DustEffect>? OnSpawnVisualEffect;
        // --- 10. Đèn Đỏ, Đèn Xanh (Red Light, Green Light - 12s) ---
        private enum TrafficPhase { Green, Yellow, Red }
        private double _trafficTimer;
        private double _trafficPhaseTimer;
        private TrafficPhase _trafficPhase;
        private readonly Border _trafficBoard;
        private readonly Ellipse _redBulb;
        private readonly Ellipse _yellowBulb;
        private readonly Ellipse _greenBulb;
        private readonly TextBlock _trafficLabel;
        private double _p1LastTrafficX, _p1LastTrafficY;
        private double _p2LastTrafficX, _p2LastTrafficY;
        private double _p1TrafficPunishCd, _p2TrafficPunishCd;

        // --- 11. Hoán Đổi Không Gian "Boogie Woogie" (10s) ---
        private double _boogieTimer;
        private double _boogieSwapAcc;
        private bool _boogieWarned;
        private readonly Ellipse _p1BoogieRing;
        private readonly Ellipse _p2BoogieRing;

        // --- 12. Hố Đen Hút Trọng Lực (Gravity Vortex - 10s) ---
        private double _vortexTimer;
        private double _vortexAngle;
        private readonly Grid _vortexVisual;
        private readonly RotateTransform _vortexSpin = new(0);
        private double _p1VortexCoreCd, _p2VortexCoreCd;
        // ==================== 10. ĐÈN ĐỎ, ĐÈN XANH ====================
        public void StartRedLightGreenLight(Fighter p1, Fighter p2, double duration = 12.0)
        {
            AttachVisuals();
            _trafficTimer = duration;
            _p1TrafficPunishCd = 0;
            _p2TrafficPunishCd = 0;
            SetTrafficPhase(TrafficPhase.Green, p1, p2);
            _trafficBoard.Visibility = Visibility.Visible;
        }

        private void SetTrafficPhase(TrafficPhase phase, Fighter p1, Fighter p2)
        {
            _trafficPhase = phase;
            _redBulb.Fill = phase == TrafficPhase.Red ? new SolidColorBrush(Color.FromRgb(0xFF, 0x17, 0x44)) : Brushes.DimGray;
            _yellowBulb.Fill = phase == TrafficPhase.Yellow ? new SolidColorBrush(Color.FromRgb(0xFF, 0xEA, 0x00)) : Brushes.DimGray;
            _greenBulb.Fill = phase == TrafficPhase.Green ? new SolidColorBrush(Color.FromRgb(0x00, 0xE6, 0x76)) : Brushes.DimGray;

            if (phase == TrafficPhase.Green)
            {
                _trafficPhaseTimer = 2.0 + Random.Shared.NextDouble() * 1.0;
                _trafficLabel.Text = "ĐÈN XANH — DI CHUYỂN!";
                _trafficLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x69, 0xF0, 0xAE));
            }
            else if (phase == TrafficPhase.Yellow)
            {
                _trafficPhaseTimer = 0.75;
                _trafficLabel.Text = "ĐÈN VÀNG — CHUẨN BỊ DỪNG!";
                _trafficLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xF1, 0x76));
            }
            else
            {
                _trafficPhaseTimer = 1.5 + Random.Shared.NextDouble() * 0.7;
                _trafficLabel.Text = "ĐÈN ĐỎ — ĐỨNG IM!";
                _trafficLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x52, 0x52));
                _p1LastTrafficX = p1.X;
                _p1LastTrafficY = p1.Y;
                _p2LastTrafficX = p2.X;
                _p2LastTrafficY = p2.Y;
            }
        }

        private void CheckTrafficViolation(Fighter f, ref double lastX, ref double lastY, ref double punishCd, ref bool hpChanged)
        {
            if (f.IsDead || punishCd > 0) return;

            bool moved = Math.Abs(f.X - lastX) > 1.8 || Math.Abs(f.Y - lastY) > 1.8;
            bool acting = f.State != FighterState.Idle
                       && f.State != FighterState.Block
                       && f.State != FighterState.Hurt
                       && f.State != FighterState.Knockdown
                       && f.State != FighterState.GetUp;

            if (moved || acting)
            {
                punishCd = 1.25;
                double cx = f.Bounds.Left + f.Bounds.Width / 2.0;
                double cy = f.Bounds.Top + f.Bounds.Height / 2.0;
                SpawnSmokeAt(cx, cy, 160);
                f.TakeDamage(40, stunDuration: 0.75, knockdown: true, sourceX: cx, isUltimate: true);
                hpChanged = true;
                _pendingBannerMessage = $"⚡ {f.DisplayName.ToUpper()} NHÚC NHÍCH LÚC ĐÈN ĐỎ (-40 HP)!";
            }

            lastX = f.X;
            lastY = f.Y;
        }

        // ==================== 11. HOÁN ĐỔI BOOGIE WOOGIE ====================
        public void StartBoogieWoogie(double duration = 10.0)
        {
            AttachVisuals();
            _boogieTimer = duration;
            _boogieSwapAcc = 0;
            _boogieWarned = false;
        }

        // ==================== 12. HỐ ĐEN HÚT TRỌNG LỰC ====================
        public void StartGravityVortex(double duration = 5.5)
        {
            AttachVisuals();
            _vortexTimer = duration;
            _p1VortexCoreCd = 0;
            _p2VortexCoreCd = 0;
            _vortexVisual.Visibility = Visibility.Visible;
        }

        private void ApplyVortexPull(Fighter f, double dt, double centerX, double centerY, ref double coreCd, ref bool hpChanged)
        {
            if (f.IsDead) return;
            if (coreCd > 0) coreCd = Math.Max(0, coreCd - dt);

            double fx = f.Bounds.Left + f.Bounds.Width / 2.0;
            double fy = f.Bounds.Top + f.Bounds.Height / 2.0;
            double dx = centerX - fx;
            double dy = centerY - fy;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist < 38.0 && coreCd <= 0)
            {
                coreCd = 1.25;
                SpawnSmokeAt(centerX, centerY, 150);
                f.TakeDamage(25, stunDuration: 0.65, knockdown: true, sourceX: centerX, isUltimate: true, customKnockbackSpeed: 420);
                hpChanged = true;
                return;
            }

            if (dist > 5.0)
            {
                double pullStrength = Math.Clamp(240.0 + (450.0 - Math.Min(dist, 450.0)) * 0.45, 220.0, 440.0);
                f.PushHorizontally((dx / dist) * pullStrength * dt);
                if (dy < -10)
                    f.PullVertically((dy / dist) * (pullStrength * 0.55) * dt);
            }
        }
        public ChaosModifierManager(Canvas gameCanvas, double stageWidth, double groundY)
        {
            _gameCanvas = gameCanvas;
            _stageWidth = stageWidth;
            _groundY = groundY;

            // Bom hẹn giờ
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

            // Tường lửa
            _leftFireWall = CreateFireWallBrush(fromLeft: true);
            _rightFireWall = CreateFireWallBrush(fromLeft: false);

            // Màn phủ Ngưng đọng thời gian
            _timeStopOverlay = new Rectangle
            {
                Width = _stageWidth,
                Height = 640,
                Fill = new SolidColorBrush(Color.FromArgb(105, 35, 20, 65)),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(_timeStopOverlay, 4);

            _timeStopText = new TextBlock
            {
                Text = "⏱️ NGƯNG ĐỌNG: 0 DAME",
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xEA, 0x70))
            };
            _timeStopBadge = new Border
            {
                Padding = new Thickness(8, 3, 8, 3),
                Background = new SolidColorBrush(Color.FromArgb(220, 45, 20, 80)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xB3, 0x88, 0xFF)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(10),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = _timeStopText
            };
            Panel.SetZIndex(_timeStopBadge, 16);

            // Ánh đỏ bầu trời thiên thạch
            _meteorSkyTint = new Rectangle
            {
                Width = _stageWidth,
                Height = 640,
                Fill = new SolidColorBrush(Color.FromArgb(55, 220, 40, 20)),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(_meteorSkyTint, 2);

            // Viền đỏ Sudden Death 1 HP
            _suddenDeathBorder = new Border
            {
                Width = _stageWidth,
                Height = 640,
                BorderBrush = new SolidColorBrush(Color.FromArgb(210, 255, 23, 68)),
                BorderThickness = new Thickness(8),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(_suddenDeathBorder, 14);

            // Sợi chỉ Chakra điều khiển rối
            _puppetThread = new Line
            {
                Stroke = new SolidColorBrush(Color.FromArgb(220, 213, 0, 249)),
                StrokeThickness = 3,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(_puppetThread, 12);
            // 10. Bảng Đèn Đỏ Đèn Xanh
            _redBulb = new Ellipse { Width = 22, Height = 22, Fill = Brushes.DimGray, Stroke = Brushes.Black, StrokeThickness = 1.5, Margin = new Thickness(4, 0, 4, 0) };
            _yellowBulb = new Ellipse { Width = 22, Height = 22, Fill = Brushes.DimGray, Stroke = Brushes.Black, StrokeThickness = 1.5, Margin = new Thickness(4, 0, 4, 0) };
            _greenBulb = new Ellipse { Width = 22, Height = 22, Fill = Brushes.DimGray, Stroke = Brushes.Black, StrokeThickness = 1.5, Margin = new Thickness(4, 0, 4, 0) };
            _trafficLabel = new TextBlock
            {
                Text = "ĐÈN XANH - CHẠY!",
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.Black,
                Foreground = Brushes.White,
                Margin = new Thickness(8, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var trafficStack = new StackPanel { Orientation = Orientation.Horizontal };
            trafficStack.Children.Add(_redBulb);
            trafficStack.Children.Add(_yellowBulb);
            trafficStack.Children.Add(_greenBulb);
            trafficStack.Children.Add(_trafficLabel);

            _trafficBoard = new Border
            {
                Padding = new Thickness(10, 6, 12, 6),
                Background = new SolidColorBrush(Color.FromArgb(225, 22, 22, 28)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xD5, 0x4F)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(16),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = trafficStack
            };
            Canvas.SetLeft(_trafficBoard, (_stageWidth - 255) / 2.0);
            Canvas.SetTop(_trafficBoard, 118);
            Panel.SetZIndex(_trafficBoard, 18);

            // 11. Vòng sóng báo hiệu Boogie Woogie
            _p1BoogieRing = new Ellipse { Width = 96, Height = 96, Stroke = new SolidColorBrush(Color.FromRgb(0xEA, 0x80, 0xFC)), StrokeThickness = 3.5, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            _p2BoogieRing = new Ellipse { Width = 96, Height = 96, Stroke = new SolidColorBrush(Color.FromRgb(0xEA, 0x80, 0xFC)), StrokeThickness = 3.5, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            Panel.SetZIndex(_p1BoogieRing, 13);
            Panel.SetZIndex(_p2BoogieRing, 13);

            // 12. Hố Đen Hút Trọng Lực
            _vortexVisual = new Grid
            {
                Width = 130,
                Height = 130,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                RenderTransform = _vortexSpin,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            var outerAura = new Ellipse
            {
                Width = 130,
                Height = 130,
                Fill = new RadialGradientBrush
                {
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(230, 12, 4, 24), 0.25),
                        new GradientStop(Color.FromArgb(180, 123, 31, 162), 0.62),
                        new GradientStop(Color.FromArgb(0, 123, 31, 162), 1.0)
                    }
                }
            };
            var swirlRing = new Ellipse
            {
                Width = 86,
                Height = 86,
                Stroke = new SolidColorBrush(Color.FromRgb(0xE0, 0x40, 0xFB)),
                StrokeThickness = 3,
                StrokeDashArray = new DoubleCollection { 5, 3 }
            };
            var blackCore = new Ellipse
            {
                Width = 42,
                Height = 42,
                Fill = Brushes.Black,
                Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0x80, 0xAB)),
                StrokeThickness = 2
            };
            _vortexVisual.Children.Add(outerAura);
            _vortexVisual.Children.Add(swirlRing);
            _vortexVisual.Children.Add(blackCore);
            Canvas.SetLeft(_vortexVisual, (_stageWidth - 130) / 2.0);
            Canvas.SetTop(_vortexVisual, _groundY - 125 - 65);
            Panel.SetZIndex(_vortexVisual, 4);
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
            void Ensure(UIElement el)
            {
                if (!_gameCanvas.Children.Contains(el))
                    _gameCanvas.Children.Add(el);
            }

            Ensure(_meteorSkyTint);
            Ensure(_timeStopOverlay);
            Ensure(_leftFireWall);
            Ensure(_rightFireWall);
            Ensure(_puppetThread);
            Ensure(_suddenDeathBorder);
            Ensure(_bombVisual);
            Ensure(_timeStopBadge);
            Ensure(_vortexVisual);
            Ensure(_p1BoogieRing);
            Ensure(_p2BoogieRing);
            Ensure(_trafficBoard);
        }

        public void Reset()
        {
            _trafficTimer = 0;
            _trafficBoard.Visibility = Visibility.Collapsed;

            _boogieTimer = 0;
            _p1BoogieRing.Visibility = Visibility.Collapsed;
            _p2BoogieRing.Visibility = Visibility.Collapsed;

            _vortexTimer = 0;
            _vortexVisual.Visibility = Visibility.Collapsed;
            _bombHolder = null;
            _bombTimer = 0;
            _bombVisual.Visibility = Visibility.Collapsed;

            _fireRingTimer = 0;
            _fireWallWidth = 0;
            _fireTickAcc = 0;
            _leftFireWall.Visibility = Visibility.Collapsed;
            _rightFireWall.Visibility = Visibility.Collapsed;

            _timeStopTimer = 0;
            _timeStopCaster = null;
            _timeStopVictim = null;
            _timeStopStoredDamage = 0;
            _timeStopOverlay.Visibility = Visibility.Collapsed;
            _timeStopBadge.Visibility = Visibility.Collapsed;

            ClearClones();

            _meteorShowerTimer = 0;
            _meteorSpawnAcc = 0;
            _meteorSkyTint.Visibility = Visibility.Collapsed;
            foreach (var m in _meteors)
            {
                _gameCanvas.Children.Remove(m.WarningRing);
                _gameCanvas.Children.Remove(m.MeteorBall);
            }
            _meteors.Clear();

            _suddenDeathTimer = 0;
            _suddenDeathBorder.Visibility = Visibility.Collapsed;

            _miniModeTimer = 0;

            _puppetTimer = 0;
            _puppetMaster = null;
            _puppetVictim = null;
            _puppetThread.Visibility = Visibility.Collapsed;

            EndPropHunt(restoreVisibility: true, spawnSmoke: false);
            _pendingBannerMessage = null;
        }

        public void StartHotPotatoBomb(Fighter initialHolder, double duration = 12.0)
        {
            AttachVisuals();
            _bombHolder = initialHolder;
            _bombTimer = duration;
            _bombVisual.Visibility = Visibility.Visible;
            UpdateBombVisualPosition();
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

        public void StartTimeStop(Fighter caster, Fighter victim, double duration = 4.0)
        {
            AttachVisuals();
            _timeStopCaster = caster;
            _timeStopVictim = victim;
            _timeStopTimer = duration;
            _timeStopStoredDamage = 0;
            _timeStopOverlay.Visibility = Visibility.Visible;
            _timeStopBadge.Visibility = Visibility.Visible;
            UpdateTimeStopBadge();
        }

        public void AddTimeStopStoredDamage(int amount)
        {
            if (IsTimeStopActive && amount > 0)
            {
                _timeStopStoredDamage += amount;
                UpdateTimeStopBadge();
            }
        }

        public void StartShadowClones(Fighter owner, double duration = 10.0)
        {
            AttachVisuals();
            ClearClones();
            _cloneOwner = owner;
            _cloneTimer = duration;
            _cloneClock = 0;

            double[] delays = { 0.14, 0.28 };
            double[] offsets = { -46, 46 };
            for (int i = 0; i < 2; i++)
            {
                var flip = new ScaleTransform(owner.FacingRight ? 1 : -1, 1);
                var img = new Image
                {
                    Width = owner.Width,
                    Height = owner.Height,
                    Opacity = 0.68,
                    Source = owner.Sprite.Source,
                    RenderTransform = flip,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    IsHitTestVisible = false
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
                Panel.SetZIndex(img, 1);
                _gameCanvas.Children.Add(img);

                _clones.Add(new ShadowCloneVisual
                {
                    Sprite = img,
                    Flip = flip,
                    Delay = delays[i],
                    OffsetX = offsets[i],
                    Alive = true,
                    AttackCooldown = 0
                });
            }
        }

        private void ClearClones()
        {
            foreach (var c in _clones)
                _gameCanvas.Children.Remove(c.Sprite);
            _clones.Clear();
            _cloneHistory.Clear();
            _cloneOwner = null;
            _cloneTimer = 0;
        }

        public void StartMeteorShower(double duration = 10.0)
        { 
            AttachVisuals();
            _meteorShowerTimer = duration;
            _meteorSpawnAcc = 0.55;
            _meteorSkyTint.Visibility = Visibility.Visible;
        }

        public void StartSuddenDeath(Fighter p1, Fighter p2, double duration = 8.0)
        {
            AttachVisuals();
            if (!IsSuddenDeathActive)
            {
                _savedHp1 = p1.Hp;
                _savedHp2 = p2.Hp;
            }
            _suddenDeathTimer = duration;
            _suddenDeathBorder.Visibility = Visibility.Visible;
            p1.SetHpDirect(1);
            p2.SetHpDirect(1);
        }

        public void StartMiniMode(double duration = 12.0)
        {
            _miniModeTimer = duration;
        }

        public void StartPuppetMaster(Fighter master, Fighter victim, double duration = 6.0)
        {
            AttachVisuals();
            _puppetMaster = master;
            _puppetVictim = victim;
            _puppetTimer = duration;
            _puppetThread.Visibility = Visibility.Visible;
        }

        // ==================== 9. PHÉP THẾ THÂN KHÚC GỖ (PROP HUNT) ====================
        public void StartPropHunt(Fighter hider, Fighter seeker, double duration = 12.0)
        {
            EndPropHunt(restoreVisibility: true, spawnSmoke: false);

            _isPropHuntActive = true;
            _propHuntTimer = duration;
            _propHider = hider;
            _propSeeker = seeker;
            _propHiderStartHp = hider.Hp;

            hider.SetPropHiding(true);
            hider.OnPropAmbushTriggered += HandlePropAmbush;

            double realX = hider.Bounds.Left + hider.Bounds.Width / 2.0 - 27;
            double fakeX1 = ClampPropX(realX + (realX < _stageWidth * 0.5 ? 260 : -260));
            double fakeX2 = ClampPropX((realX + fakeX1) * 0.5 + (realX < _stageWidth * 0.5 ? 220 : -220));
            if (Math.Abs(fakeX2 - realX) < 110) fakeX2 = ClampPropX(realX + (realX > 300 ? -180 : 180));
            if (Math.Abs(fakeX2 - fakeX1) < 110) fakeX2 = ClampPropX(fakeX1 + (fakeX1 > 300 ? -160 : 160));

            double groundTopY = _groundY - 58;
            SpawnLogProp(realX, groundTopY, isReal: true);
            SpawnLogProp(fakeX1, groundTopY, isReal: false);
            SpawnLogProp(fakeX2, groundTopY, isReal: false);
        }

        private double ClampPropX(double x) => Math.Clamp(x, 65, _stageWidth - 120);

        private void SpawnLogProp(double x, double y, bool isReal)
        {
            var visual = CreateNinjaLogVisual();
            Canvas.SetLeft(visual, x);
            Canvas.SetTop(visual, y);
            Panel.SetZIndex(visual, 4);
            _gameCanvas.Children.Add(visual);

            _propLogs.Add(new LogPropItem
            {
                Visual = visual,
                IsRealPlayer = isReal,
                X = x,
                Y = y,
                Vx = 0,
                Vy = 0,
                AiDecisionTimer = isReal ? 0 : Random.Shared.NextDouble() * 0.4,
                WobblePhase = Random.Shared.NextDouble() * Math.PI * 2
            });

            SpawnSmokeAt(x + 27, y + 29, 110);
        }

        private static FrameworkElement CreateNinjaLogVisual()
        {
            var root = new Grid { Width = 54, Height = 58, IsHitTestVisible = false };

            var body = new Border
            {
                Width = 46,
                Height = 54,
                CornerRadius = new CornerRadius(10),
                Background = new LinearGradientBrush(
                    Color.FromRgb(0x8D, 0x55, 0x24),
                    Color.FromRgb(0x5C, 0x33, 0x10),
                    0),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x1B, 0x07)),
                BorderThickness = new Thickness(2.5)
            };

            var topCap = new Ellipse
            {
                Width = 42,
                Height = 14,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 0, 0),
                Fill = new SolidColorBrush(Color.FromRgb(0xD7, 0xA8, 0x6E)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x4A, 0x28, 0x0B)),
                StrokeThickness = 1.5
            };

            var rope = new Border
            {
                Height = 8,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromRgb(0xE6, 0xC2, 0x7A)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x6D, 0x4C, 0x1D)),
                BorderThickness = new Thickness(0, 1.5, 0, 1.5)
            };

            var leaf = new Ellipse
            {
                Width = 14,
                Height = 8,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 6, 0),
                Fill = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x1B, 0x5E, 0x20)),
                StrokeThickness = 1.2,
                RenderTransform = new RotateTransform(-25)
            };

            root.Children.Add(body);
            root.Children.Add(topCap);
            root.Children.Add(rope);
            root.Children.Add(leaf);
            return root;
        }

        private void HandlePropAmbush(Fighter hider)
        {
            if (!_isPropHuntActive || _propHider != hider || _propSeeker == null) return;

            var seeker = _propSeeker;
            EndPropHunt(restoreVisibility: true, spawnSmoke: true);

            if (seeker.IsDead) return;

            double hiderCenterX = hider.Bounds.Left + hider.Bounds.Width / 2.0;
            double seekerCenterX = seeker.Bounds.Left + seeker.Bounds.Width / 2.0;
            double distX = Math.Abs(hiderCenterX - seekerCenterX);
            double distY = Math.Abs((hider.Bounds.Top + hider.Bounds.Height / 2.0) - (seeker.Bounds.Top + seeker.Bounds.Height / 2.0));

            if (distX <= 125 && distY <= 95)
            {
                seeker.TakeDamage(65, stunDuration: 0.9, knockdown: true, sourceX: hiderCenterX, isUltimate: true);
                _pendingBannerMessage = $"🪵 ĐÁNH LÉN BẤT NGỜ! {hider.DisplayName.ToUpper()} CHÉM TRÚNG {seeker.DisplayName.ToUpper()} (-65 HP)!";
            }
            else
            {
                _pendingBannerMessage = $"💨 {hider.DisplayName.ToUpper()} HIỆN NGUYÊN HÌNH NHƯNG ĐÁNH HỤT!";
            }
        }

        private void UpdatePropHunt(double dt, IReadOnlyList<Projectile>? projectiles, ref bool hpChanged)
        {
            if (!_isPropHuntActive) return;
            double groundTopY = _groundY - 58;

            if (_propHider == null || _propSeeker == null || _propHider.IsDead || _propSeeker.IsDead)
            {
                EndPropHunt(restoreVisibility: true, spawnSmoke: true);
                return;
            }

            if (_propHider.Hp < _propHiderStartHp)
            {
                EndPropHunt(restoreVisibility: true, spawnSmoke: true);
                _pendingBannerMessage = $"👁️ {_propHider.DisplayName.ToUpper()} BỊ BẮT BÀI VÀ LỘ NGUYÊN HÌNH!";
                return;
            }

            _propHuntTimer -= dt;
            if (_propHuntTimer <= 0)
            {
                EndPropHunt(restoreVisibility: true, spawnSmoke: true);
                _pendingBannerMessage = "🪵 HẾT THỜI GIAN THẾ THÂN KHÚC GỖ!";
                return;
            }

            bool seekerAttacking = _propSeeker.State == FighterState.Attack
                                || _propSeeker.State == FighterState.JumpAttack
                                || _propSeeker.State == FighterState.CrouchAttack
                                || _propSeeker.State == FighterState.Special1
                                || _propSeeker.State == FighterState.Special2
                                || _propSeeker.State == FighterState.Ultimate;

            Rect seekerHitZone = _propSeeker.FacingRight
                ? new Rect(_propSeeker.Bounds.Left, _propSeeker.Bounds.Top - 10, _propSeeker.Bounds.Width + 46, _propSeeker.Bounds.Height + 20)
                : new Rect(_propSeeker.Bounds.Left - 46, _propSeeker.Bounds.Top - 10, _propSeeker.Bounds.Width + 46, _propSeeker.Bounds.Height + 20);

            int remainingFakeLogs = 0;

            for (int i = _propLogs.Count - 1; i >= 0; i--)
            {
                var log = _propLogs[i];
                if (log.Destroyed) continue;

                if (log.IsRealPlayer)
                {
                    log.X = _propHider.Bounds.Left + _propHider.Bounds.Width / 2.0 - 27;
                    log.Y = _propHider.Bounds.Bottom - 58;
                    Canvas.SetLeft(log.Visual, log.X);
                    Canvas.SetTop(log.Visual, log.Y);
                }
                else
                {
                    remainingFakeLogs++;

                    // AI di chuyển & nhảy lung tung cho khúc gỗ giả
                    log.AiDecisionTimer -= dt;
                    if (log.AiDecisionTimer <= 0)
                    {
                        log.AiDecisionTimer = 0.35 + Random.Shared.NextDouble() * 0.65;
                        int action = Random.Shared.Next(5);

                        if (action == 0)
                            log.Vx = -140; // Chạy sang trái
                        else if (action == 1)
                            log.Vx = 140;  // Chạy sang phải
                        else if (action == 2)
                            log.Vx = 0;    // Đứng rình
                        else if (action == 3 && log.Y >= groundTopY - 1)
                        {
                            // Nhảy bật lên + chạy ngang
                            log.Vy = -540;
                            if (Math.Abs(log.Vx) < 10)
                                log.Vx = (Random.Shared.Next(2) == 0 ? -1 : 1) * 145;
                        }
                        else
                        {
                            // Đổi hướng nhanh sang phía đối thủ hoặc ngược lại
                            double seekerCenter = _propSeeker.Bounds.Left + _propSeeker.Bounds.Width / 2.0;
                            double dirToSeeker = seekerCenter >= log.X + 27 ? 1 : -1;
                            double moveDir = Random.Shared.NextDouble() < 0.6 ? dirToSeeker : -dirToSeeker;
                            log.Vx = moveDir * 150;
                        }
                    }

                    // Cập nhật vị trí ngang và bật lại khi chạm 2 mép võ đài
                    log.X += log.Vx * dt;
                    double minX = 65;
                    double maxX = _stageWidth - 120;
                    if (log.X < minX)
                    {
                        log.X = minX;
                        log.Vx = Math.Abs(log.Vx);
                    }
                    else if (log.X > maxX)
                    {
                        log.X = maxX;
                        log.Vx = -Math.Abs(log.Vx);
                    }

                    // Cập nhật trọng lực khi khúc gỗ giả đang nhảy
                    if (log.Y < groundTopY || log.Vy < 0)
                    {
                        log.Vy += 1650 * dt;
                        log.Y += log.Vy * dt;
                        if (log.Y >= groundTopY)
                        {
                            log.Y = groundTopY;
                            log.Vy = 0;
                        }
                    }

                    // Lắc lư thân gỗ khi đang di chuyển hoặc lơ lửng trên không
                    log.WobblePhase += dt * (Math.Abs(log.Vx) > 10 ? 14.0 : 4.0);
                    double tilt = Math.Abs(log.Vx) > 10
                        ? Math.Sin(log.WobblePhase) * 8.0
                        : (Math.Sin(log.WobblePhase) > 0.92 ? Math.Sin(log.WobblePhase * 6) * 4.0 : 0);

                    log.Visual.RenderTransformOrigin = new Point(0.5, 1.0);
                    log.Visual.RenderTransform = new RotateTransform(tilt);
                    Canvas.SetLeft(log.Visual, log.X);
                    Canvas.SetTop(log.Visual, log.Y);

                    Rect logBox = new(log.X + 4, log.Y + 4, 46, 52);
                    bool hitBySeeker = seekerAttacking && seekerHitZone.IntersectsWith(logBox);

                    if (!hitBySeeker && projectiles != null)
                    {
                        foreach (var proj in projectiles)
                        {
                            if (!proj.IsActive) continue;
                            Rect projBox = new(proj.X, proj.Y, proj.Width, proj.Height);
                            if (projBox.IntersectsWith(logBox))
                            {
                                hitBySeeker = true;
                                break;
                            }
                        }
                    }

                    if (hitBySeeker)
                    {
                        log.Destroyed = true;
                        _gameCanvas.Children.Remove(log.Visual);
                        remainingFakeLogs--;

                        SpawnSmokeAt(log.X + 27, log.Y + 29, 150);
                        _propSeeker.TakeDamage(35, stunDuration: 0.75, knockdown: true, sourceX: log.X + 27);
                        hpChanged = true;
                        _pendingBannerMessage = $"💥 CHÉM NHẦM KHÚC GỖ GIẢ! {_propSeeker.DisplayName.ToUpper()} BỊ NỔ (-35 HP)!";
                    }
                }
            }

            if (remainingFakeLogs <= 0 && _isPropHuntActive)
            {
                EndPropHunt(restoreVisibility: true, spawnSmoke: true);
                _pendingBannerMessage = "🪵 CẢ 2 KHÚC GỖ GIẢ ĐÃ NỔ — LỘ DIỆN!";
            }
        }

        private void EndPropHunt(bool restoreVisibility, bool spawnSmoke)
        {
            if (_propHider != null)
            {
                _propHider.OnPropAmbushTriggered -= HandlePropAmbush;
                if (restoreVisibility)
                    _propHider.SetPropHiding(false);
            }

            foreach (var log in _propLogs)
            {
                _gameCanvas.Children.Remove(log.Visual);
                if (!log.Destroyed && spawnSmoke)
                {
                    SpawnSmokeAt(log.X + 27, log.Y + 29, 100);
                }
            }
            _propLogs.Clear();
            _propHider = null;
            _propSeeker = null;
            _isPropHuntActive = false;
            _propHuntTimer = 0;
        }
        public void NotifyFighterHit(Fighter attacker, Fighter victim)
        {
            if (_bombHolder != null && ReferenceEquals(_bombHolder, attacker) && !victim.IsDead)
            {
                _bombHolder = victim;
                UpdateBombVisualPosition();
            }
        }

        public void Update(double dt, Fighter p1, Fighter p2, out bool hpChanged, Action<string>? showBanner = null, IReadOnlyList<Projectile>? projectiles = null)
        {
            hpChanged = false;

            // 1. Bom Hẹn Giờ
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

                        SpawnSmokeAt(victim.Bounds.Left + victim.Bounds.Width / 2.0, victim.Bounds.Top + victim.Bounds.Height / 2.0, 170);
                    }
                }
            }

            // 2. Vòng Bo Lửa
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

            // 3. Ngưng Đọng Thời Gian (4s)
            if (IsTimeStopActive && _timeStopVictim != null)
            {
                if (_timeStopVictim.IsDead)
                {
                    _timeStopTimer = 0;
                    _timeStopOverlay.Visibility = Visibility.Collapsed;
                    _timeStopBadge.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _timeStopTimer -= dt;
                    UpdateTimeStopBadge();

                    if (_timeStopTimer <= 0)
                    {
                        var victim = _timeStopVictim;
                        var caster = _timeStopCaster;
                        int totalDmg = Math.Max(15, _timeStopStoredDamage);

                        _timeStopTimer = 0;
                        _timeStopVictim = null;
                        _timeStopCaster = null;
                        _timeStopStoredDamage = 0;
                        _timeStopOverlay.Visibility = Visibility.Collapsed;
                        _timeStopBadge.Visibility = Visibility.Collapsed;

                        double srcX = caster != null ? (caster.Bounds.Left + caster.Bounds.Width / 2.0) : (victim.Bounds.Left + victim.Bounds.Width / 2.0);
                        victim.IsTimeStopped = false;
                        victim.TakeDamage(totalDmg, stunDuration: 1.0, knockdown: true, sourceX: srcX, isUltimate: true, customKnockbackSpeed: 540);
                        SpawnSmokeAt(victim.Bounds.Left + victim.Bounds.Width / 2.0, victim.Bounds.Top + victim.Bounds.Height / 2.0, 180);
                        hpChanged = true;
                        showBanner?.Invoke($"💥 THỜI GIAN CHẢY LẠI! BÙNG NỔ {totalDmg} SÁT THƯƠNG TÍCH TỤ!");
                    }
                }
            }

            // 4. Ảnh Phân Thân Hội Đồng (10s)
            if (IsShadowClonesActive && _cloneOwner != null)
            {
                if (_cloneOwner.IsDead)
                {
                    ClearClones();
                }
                else
                {
                    _cloneTimer -= dt;
                    _cloneClock += dt;

                    _cloneHistory.Add(new CloneSample
                    {
                        Time = _cloneClock,
                        X = _cloneOwner.X,
                        Y = _cloneOwner.Y,
                        FacingRight = _cloneOwner.FacingRight,
                        Source = _cloneOwner.Sprite.Source
                    });

                    while (_cloneHistory.Count > 0 && _cloneClock - _cloneHistory[0].Time > 0.6)
                        _cloneHistory.RemoveAt(0);

                    var enemy = ReferenceEquals(_cloneOwner, p1) ? p2 : p1;
                    int aliveCount = 0;

                    foreach (var c in _clones)
                    {
                        if (!c.Alive) continue;
                        aliveCount++;
                        if (c.AttackCooldown > 0) c.AttackCooldown = Math.Max(0, c.AttackCooldown - dt);

                        double targetTime = _cloneClock - c.Delay;
                        CloneSample sample = _cloneHistory[0];
                        for (int i = _cloneHistory.Count - 1; i >= 0; i--)
                        {
                            if (_cloneHistory[i].Time <= targetTime)
                            {
                                sample = _cloneHistory[i];
                                break;
                            }
                        }

                        double dir = sample.FacingRight ? 1 : -1;
                        double cx = Math.Clamp(sample.X + c.OffsetX * dir, 10, _stageWidth - _cloneOwner.Width - 10);
                        c.Sprite.Source = sample.Source;
                        c.Flip.ScaleX = sample.FacingRight ? 1 : -1;
                        Canvas.SetLeft(c.Sprite, cx);
                        Canvas.SetTop(c.Sprite, sample.Y);

                        Rect cloneRect = new(cx + _cloneOwner.Width * 0.28, sample.Y + 20, _cloneOwner.Width * 0.44, _cloneOwner.Height - 25);

                        if (_cloneOwner.State == FighterState.Attack && c.AttackCooldown <= 0 && !enemy.IsDead && cloneRect.IntersectsWith(enemy.Bounds))
                        {
                            c.AttackCooldown = 0.45;
                            enemy.TakeDamage(6, stunDuration: 0.25, knockdown: false, sourceX: cx + _cloneOwner.Width / 2.0, lightHit: true);
                            hpChanged = true;
                        }
                        else if ((enemy.State == FighterState.Attack || enemy.State == FighterState.Special1 || enemy.State == FighterState.Special2 || enemy.State == FighterState.Ultimate)
                                 && cloneRect.IntersectsWith(enemy.Bounds))
                        {
                            c.Alive = false;
                            _gameCanvas.Children.Remove(c.Sprite);
                            SpawnSmokeAt(cx + _cloneOwner.Width / 2.0, sample.Y + _cloneOwner.Height / 2.0, 110);
                        }
                    }

                    if (_cloneTimer <= 0 || aliveCount == 0)
                    {
                        foreach (var c in _clones)
                        {
                            if (c.Alive)
                                SpawnSmokeAt(Canvas.GetLeft(c.Sprite) + _cloneOwner.Width / 2.0, Canvas.GetTop(c.Sprite) + _cloneOwner.Height / 2.0, 110);
                        }
                        ClearClones();
                    }
                }
            }

            // 5. Thiên Thạch Giáng Thế (10s) - Tăng dày mật độ
            if (_meteorShowerTimer > 0)
            {
                _meteorShowerTimer = Math.Max(0, _meteorShowerTimer - dt);
                _meteorSpawnAcc += dt;

                if (_meteorShowerTimer > 0.35 && _meteorSpawnAcc >= 0.58)
                {
                    _meteorSpawnAcc = 0;
                    int countThisWave = Random.Shared.NextDouble() < 0.45 ? 2 : 1;
                    for (int k = 0; k < countThisWave; k++)
                    {
                        SpawnMeteorWarning(p1, p2);
                    }
                }
            }

            // Luôn cập nhật cho các thiên thạch đã sinh ra rơi hết xuống đất (kể cả khi đồng hồ 10s vừa hết)
            for (int i = _meteors.Count - 1; i >= 0; i--)
            {
                var m = _meteors[i];
                if (!m.Falling)
                {
                    m.WarningTimer -= dt;
                    double pulse = 0.55 + 0.45 * Math.Sin(m.WarningTimer * 24.0);
                    m.WarningRing.Opacity = pulse;

                    if (m.WarningTimer <= 0)
                    {
                        m.Falling = true;
                        m.X = m.TargetX - 140;
                        m.Y = -60;
                        m.MeteorBall.Visibility = Visibility.Visible;
                    }
                }
                else
                {
                    m.X += 260 * dt;
                    m.Y += 1150 * dt;
                    Canvas.SetLeft(m.MeteorBall, m.X - 24);
                    Canvas.SetTop(m.MeteorBall, m.Y - 24);

                    if (m.Y >= _groundY - 12)
                    {
                        SpawnSmokeAt(m.TargetX, _groundY - 35, 190);
                        CheckMeteorImpact(p1, m.TargetX, ref hpChanged);
                        CheckMeteorImpact(p2, m.TargetX, ref hpChanged);

                        _gameCanvas.Children.Remove(m.WarningRing);
                        _gameCanvas.Children.Remove(m.MeteorBall);
                        _meteors.RemoveAt(i);
                    }
                }
            }

            if (_meteorShowerTimer <= 0 && _meteors.Count == 0 && _meteorSkyTint.Visibility == Visibility.Visible)
            {
                _meteorSkyTint.Visibility = Visibility.Collapsed;
            }

            // 6. Nhất Kích Tất Sát 1 HP (8s)
            if (IsSuddenDeathActive)
            {
                _suddenDeathTimer -= dt;
                bool flash = ((int)(_suddenDeathTimer * 8) % 2) == 0;
                _suddenDeathBorder.Opacity = flash ? 0.9 : 0.35;

                if (p1.IsDead || p2.IsDead)
                {
                    _suddenDeathTimer = 0;
                    _suddenDeathBorder.Visibility = Visibility.Collapsed;
                }
                else if (_suddenDeathTimer <= 0)
                {
                    _suddenDeathTimer = 0;
                    _suddenDeathBorder.Visibility = Visibility.Collapsed;
                    p1.SetHpDirect(_savedHp1);
                    p2.SetHpDirect(_savedHp2);
                    hpChanged = true;
                    showBanner?.Invoke("💓 HẾT 8s SINH TỬ! KHÔI PHỤC LẠI MÁU BAN ĐẦU!");
                }
            }

            // 7. Thu Nhỏ Tí Hon (12s)
            if (_miniModeTimer > 0)
            {
                _miniModeTimer = Math.Max(0, _miniModeTimer - dt);
            }

            // 8. Rối Bóng Đồng Bộ (6s)
            if (IsPuppetActive && _puppetMaster != null && _puppetVictim != null)
            {
                if (_puppetMaster.IsDead || _puppetVictim.IsDead)
                {
                    _puppetTimer = 0;
                    _puppetMaster = null;
                    _puppetVictim = null;
                    _puppetThread.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _puppetTimer -= dt;
                    _puppetThread.X1 = _puppetMaster.Bounds.Left + _puppetMaster.Bounds.Width / 2.0;
                    _puppetThread.Y1 = _puppetMaster.Bounds.Top + _puppetMaster.Bounds.Height * 0.4;
                    _puppetThread.X2 = _puppetVictim.Bounds.Left + _puppetVictim.Bounds.Width / 2.0;
                    _puppetThread.Y2 = _puppetVictim.Bounds.Top + 12;

                    if (_puppetTimer <= 0)
                    {
                        _puppetTimer = 0;
                        _puppetMaster = null;
                        _puppetVictim = null;
                        _puppetThread.Visibility = Visibility.Collapsed;
                        showBanner?.Invoke("🎭 GIẢI TRỪ RỐI BÓNG!");
                    }
                }
            }

            // 9. Phép Thế Thân Khúc Gỗ (12s)
            UpdatePropHunt(dt, projectiles, ref hpChanged);
            // 10. Đèn Đỏ, Đèn Xanh (12s)
            if (_trafficTimer > 0)
            {
                _trafficTimer -= dt;
                _trafficPhaseTimer -= dt;
                if (_p1TrafficPunishCd > 0) _p1TrafficPunishCd = Math.Max(0, _p1TrafficPunishCd - dt);
                if (_p2TrafficPunishCd > 0) _p2TrafficPunishCd = Math.Max(0, _p2TrafficPunishCd - dt);

                if (_trafficTimer <= 0)
                {
                    _trafficTimer = 0;
                    _trafficBoard.Visibility = Visibility.Collapsed;
                }
                else
                {
                    if (_trafficPhaseTimer <= 0)
                    {
                        var next = _trafficPhase == TrafficPhase.Green ? TrafficPhase.Yellow
                                 : _trafficPhase == TrafficPhase.Yellow ? TrafficPhase.Red
                                 : TrafficPhase.Green;
                        SetTrafficPhase(next, p1, p2);
                    }

                    if (_trafficPhase == TrafficPhase.Red)
                    {
                        CheckTrafficViolation(p1, ref _p1LastTrafficX, ref _p1LastTrafficY, ref _p1TrafficPunishCd, ref hpChanged);
                        CheckTrafficViolation(p2, ref _p2LastTrafficX, ref _p2LastTrafficY, ref _p2TrafficPunishCd, ref hpChanged);
                    }
                }
            }

            // 11. Hoán Đổi Không Gian Boogie Woogie (10s)
            if (_boogieTimer > 0)
            {
                _boogieTimer -= dt;
                _boogieSwapAcc += dt;

                if (_boogieTimer <= 0)
                {
                    _boogieTimer = 0;
                    _p1BoogieRing.Visibility = Visibility.Collapsed;
                    _p2BoogieRing.Visibility = Visibility.Collapsed;
                }
                else if (_boogieSwapAcc >= 2.15 && !_boogieWarned)
                {
                    _boogieWarned = true;
                    _p1BoogieRing.Visibility = Visibility.Visible;
                    _p2BoogieRing.Visibility = Visibility.Visible;
                }

                if (_boogieWarned)
                {
                    Canvas.SetLeft(_p1BoogieRing, p1.Bounds.Left + p1.Bounds.Width / 2.0 - 48);
                    Canvas.SetTop(_p1BoogieRing, p1.Bounds.Top + p1.Bounds.Height / 2.0 - 48);
                    Canvas.SetLeft(_p2BoogieRing, p2.Bounds.Left + p2.Bounds.Width / 2.0 - 48);
                    Canvas.SetTop(_p2BoogieRing, p2.Bounds.Top + p2.Bounds.Height / 2.0 - 48);
                }

                if (_boogieSwapAcc >= 2.5 && !p1.IsDead && !p2.IsDead)
                {
                    _boogieSwapAcc = 0;
                    _boogieWarned = false;
                    _p1BoogieRing.Visibility = Visibility.Collapsed;
                    _p2BoogieRing.Visibility = Visibility.Collapsed;

                    double tempX = p1.X;
                    double tempY = p1.Y;
                    bool tempFace = p1.FacingRight;

                    p1.X = p2.X;
                    p1.Y = p2.Y;
                    p1.SetFacingDirection(p2.FacingRight);

                    p2.X = tempX;
                    p2.Y = tempY;
                    p2.SetFacingDirection(tempFace);

                    SpawnSmokeAt(p1.Bounds.Left + p1.Bounds.Width / 2.0, p1.Bounds.Top + p1.Bounds.Height / 2.0, 130);
                    SpawnSmokeAt(p2.Bounds.Left + p2.Bounds.Width / 2.0, p2.Bounds.Top + p2.Bounds.Height / 2.0, 130);
                }
            }

            // 12. Hố Đen Hút Trọng Lực (10s)
            if (_vortexTimer > 0)
            {
                _vortexTimer -= dt;
                _vortexAngle = (_vortexAngle + 240.0 * dt) % 360.0;
                _vortexSpin.Angle = _vortexAngle;

                if (_vortexTimer <= 0)
                {
                    _vortexTimer = 0;
                    _vortexVisual.Visibility = Visibility.Collapsed;
                }
                else
                {
                    double vx = _stageWidth / 2.0;
                    double vy = _groundY - 125.0;
                    ApplyVortexPull(p1, dt, vx, vy, ref _p1VortexCoreCd, ref hpChanged);
                    ApplyVortexPull(p2, dt, vx, vy, ref _p2VortexCoreCd, ref hpChanged);
                }
            }
            if (_pendingBannerMessage != null)
            {
                showBanner?.Invoke(_pendingBannerMessage);
                _pendingBannerMessage = null;
            }
        }

        private void SpawnMeteorWarning(Fighter p1, Fighter p2)
        {
            double targetX;
            int roll = Random.Shared.Next(10);
            if (roll < 3) targetX = p1.Bounds.Left + p1.Bounds.Width / 2.0 + Random.Shared.Next(-55, 56);
            else if (roll < 6) targetX = p2.Bounds.Left + p2.Bounds.Width / 2.0 + Random.Shared.Next(-55, 56);
            else targetX = Random.Shared.Next(80, (int)_stageWidth - 80);

            targetX = Math.Clamp(targetX, 60, _stageWidth - 60);

            var ring = new Ellipse
            {
                Width = 110,
                Height = 24,
                Fill = new SolidColorBrush(Color.FromArgb(110, 255, 23, 68)),
                Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0xEA, 0x00)),
                StrokeThickness = 2.5,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(ring, targetX - 55);
            Canvas.SetTop(ring, _groundY - 12);
            Panel.SetZIndex(ring, 5);

            var ball = new Ellipse
            {
                Width = 48,
                Height = 48,
                Fill = new RadialGradientBrush(Colors.Yellow, Color.FromRgb(0xDD, 0x2C, 0x00)),
                Stroke = Brushes.White,
                StrokeThickness = 2,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            Panel.SetZIndex(ball, 9);

            _gameCanvas.Children.Add(ring);
            _gameCanvas.Children.Add(ball);

            _meteors.Add(new MeteorHazard
            {
                TargetX = targetX,
                WarningTimer = 1.05,
                Falling = false,
                WarningRing = ring,
                MeteorBall = ball
            });
        }

        private static void CheckMeteorImpact(Fighter f, double impactX, ref bool hpChanged)
        {
            if (f.IsDead) return;
            double center = f.Bounds.Left + f.Bounds.Width / 2.0;
            if (Math.Abs(center - impactX) <= 68)
            {
                f.TakeDamage(32, stunDuration: 0.7, knockdown: true, sourceX: impactX, isUltimate: true, customKnockbackSpeed: 320);
                hpChanged = true;
            }
        }

        private void UpdateTimeStopBadge()
        {
            if (_timeStopVictim == null) return;
            int sec = Math.Max(1, (int)Math.Ceiling(_timeStopTimer));
            _timeStopText.Text = $"⏱️ {sec}s | TÍCH DỒN: {_timeStopStoredDamage} DAME";
            double cx = _timeStopVictim.Bounds.Left + _timeStopVictim.Bounds.Width / 2.0;
            Canvas.SetLeft(_timeStopBadge, Math.Clamp(cx - 78, 10, _stageWidth - 170));
            Canvas.SetTop(_timeStopBadge, Math.Max(12, _timeStopVictim.Bounds.Top - 52));
        }

        private void SpawnSmokeAt(double cx, double cy, double size)
        {
            OnSpawnVisualEffect?.Invoke(new DustEffect(
                "Assets/effect/HieuUngNaruto/narutoHUdichchuyen", 1, 4, 0.05,
                cx, cy, size, size,
                isCenterY: true, groundOffsetY: 0, facingRight: true, zIndex: 8,
                followOwner: null, followState: FighterState.Idle, offsetX: 0, offsetY: 0, loop: false));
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
                    f.ChangeHpBy(-9);
                    hpChanged = true;
                }
            }
        }

        private void UpdateBombVisualPosition()
        {
            if (_bombHolder == null) return;

            int sec = Math.Max(1, (int)Math.Ceiling(_bombTimer));
            _bombText.Text = $"💣 {sec}s";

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
        public bool IsVictimOfTimeStop(Fighter f) => IsTimeStopActive && ReferenceEquals(_timeStopVictim, f);
        public Fighter? GetPuppetMasterFor(Fighter f) => (IsPuppetActive && ReferenceEquals(_puppetVictim, f)) ? _puppetMaster : null;

        public IReadOnlyList<(double X, double Y, bool FacingRight)> GetAliveCloneTransformsFor(Fighter f)
        {
            var list = new List<(double, double, bool)>();
            if (!IsShadowClonesActive || !ReferenceEquals(_cloneOwner, f)) return list;

            foreach (var c in _clones)
            {
                if (!c.Alive) continue;
                list.Add((Canvas.GetLeft(c.Sprite), Canvas.GetTop(c.Sprite), c.Flip.ScaleX >= 0));
            }
            return list;
        }
    }
}