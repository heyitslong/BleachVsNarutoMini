using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using InputManager = BleachVsNarutoMini.Engine.InputManager;

namespace BleachVsNarutoMini.Entities
{
    public enum BeastSkillPhase
    {
        None,
        IntroDashEffect,    // narutoHUdichchuyen 1..4
        Charging1To40,      // Gồng chậm frame 1 -> 40
        HoldFrame40,        // Dừng 1s ở frame 40
        PrepareBeam41To45,  // 41 -> 42 đồng thời 43 -> 45 (cách trước mặt Naruto)
        FiringSmallBeam,    // Giữ 42 + 45, bắn tia nhỏ lặp 46 -> 51 (gây sát thương nhỏ)
        WaitBeforeBigBeam,  // Tắt 45 & tia nhỏ, giữ 42 chờ trước khi tung chưởng lớn
        BeamBurst52To60,    // Giữ 42, phóng chưởng cuối siêu to 52 -> 60 (trừ sát thương lớn ngay khi trúng)
        Recovering          // Dọn hiệu ứng & kết thúc chiêu
    }

    public class TailedBeastBeamSkill
    {
        private double _lastTriggerTime = -999;
        private readonly Naruto _owner;
        private readonly FighterConfig _cfg;

        private readonly Image _beastSprite = new() { Stretch = Stretch.Uniform, IsHitTestVisible = false };
        private readonly Image _muzzleBurstSprite = new() { Stretch = Stretch.Uniform, IsHitTestVisible = false }; // 43..45
        private readonly Image _beamSprite = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };           // 46..60
        private readonly Image _introFxSprite = new() { Stretch = Stretch.Uniform, IsHitTestVisible = false };     // narutoHUdichchuyen

        private Canvas? _canvas;
        private double _stageWidth = 1024;
        private double _groundY = 565;

        public BeastSkillPhase Phase { get; private set; } = BeastSkillPhase.None;
        public bool IsActive => Phase != BeastSkillPhase.None;

        private double _phaseTimer;
        private double _animTimer;
        private int _currentFrame = 1;
        private int _muzzleFrame = 43;
        private int _beamFrame = 46;

        // Thông số tỉ lệ & thời gian (Tổng thời gian chưởng = 1.10 + 0.45 + 2.45 = 4.0s)
        private const double BeastSpriteScale = 1.95;       // Phóng to đồng đều Cửu Vĩ, giữ nguyên tỉ lệ không méo
        private const double MuzzleSpriteScale = 1.85;      // Phóng to đồng đều hiệu ứng đầu nòng 43..45
        private const double MuzzleGapFromBeast = 14.0;     // Khoảng cách giữa Naruto (41-42) và hiệu ứng (43-45)
        private const double MouthHeightRatio = 0.50;       // Tâm dọc của mồm Cửu Vĩ
        private const double BigBeamStartHeight = 200.0;    // Chiều cao mở đầu tia lớn
        private const double BigBeamMaxHeight = 310.0;      // Chiều cao tối đa tia lớn
        private const double SmallBeamVerticalOffset = 25.0; // Giữ tâm tia nhỏ thẳng với frame 45 sau khi cắt vùng trong suốt
        private const double SmallBeamHeight = 64.0;        // Tia nhỏ dày và dễ thấy hơn
        private const int SmallBeamSourceCropHeight = 32;   // Bỏ bớt padding trong suốt quanh dải tia 46..51
        private const double SmallBeamOverlapRatio = 0.48;  // Độ lồng sâu của tia 46..51 vào trong frame 45 để che phần đuôi chuyển động
        private const double SmallBeamDuration = 1.10;      // Thời gian bắn tia nhỏ (46..51)
        private const double WaitBeforeBigDuration = 0.45;  // Thời gian chờ giữa tia nhỏ và chưởng lớn
        private const double BigBeamDuration = 2.45;        // Thời gian phóng chưởng cuối siêu to (52..60)
        private const double SmallBeamDamageRatio = 0.30;   // Tia nhỏ gây 30% sát thương, tia lớn gây 70% còn lại

        private bool _facingRight = true;
        private bool _smallBeamHit;
        private bool _bigBeamHit;
        private double _lastSTime = -10;

        public TailedBeastBeamSkill(Naruto owner, FighterConfig cfg)
        {
            _owner = owner;
            _cfg = cfg;

            _beastSprite.Visibility = Visibility.Collapsed;
            _muzzleBurstSprite.Visibility = Visibility.Collapsed;
            _beamSprite.Visibility = Visibility.Collapsed;
            _introFxSprite.Visibility = Visibility.Collapsed;

            RenderOptions.SetBitmapScalingMode(_beastSprite, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetBitmapScalingMode(_muzzleBurstSprite, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetBitmapScalingMode(_beamSprite, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetBitmapScalingMode(_introFxSprite, BitmapScalingMode.NearestNeighbor);

            Panel.SetZIndex(_introFxSprite, 2);
            Panel.SetZIndex(_beastSprite, 3);
            Panel.SetZIndex(_beamSprite, 4);
            Panel.SetZIndex(_muzzleBurstSprite, 5);
        }

        public void AttachToCanvas(Canvas canvas, double stageWidth, double groundY = 565)
        {
            _canvas = canvas;
            _stageWidth = stageWidth > 0 ? stageWidth : 1024;
            _groundY = groundY;

            if (!_canvas.Children.Contains(_introFxSprite)) _canvas.Children.Add(_introFxSprite);
            if (!_canvas.Children.Contains(_beastSprite)) _canvas.Children.Add(_beastSprite);
            if (!_canvas.Children.Contains(_beamSprite)) _canvas.Children.Add(_beamSprite);
            if (!_canvas.Children.Contains(_muzzleBurstSprite)) _canvas.Children.Add(_muzzleBurstSprite);
        }

        private static bool IsDown(Key key) =>
            key != Key.None && (InputManager.IsKeyDown(key) || Keyboard.IsKeyDown(key));

        public bool TryTriggerFromInput(Key keyS, Key keyU, bool facingRight, double totalSeconds)
        {
            if (totalSeconds - _lastTriggerTime < _cfg.BeastBeamCooldown)
                return false;
            if (_owner.IsKeyboardLocked)
            {
                _lastSTime = -10;
                return false;
            }

            bool blockPressed = IsDown(keyS) || IsDown(_owner.BlockKey);
            bool throwPressed = IsDown(keyU) || IsDown(_owner.ThrowKey) || IsDown(_owner.ThrowAltKey);

            if (blockPressed)
                _lastSTime = totalSeconds;

            if (IsActive || _owner.IsDead || string.IsNullOrEmpty(_cfg.BeastPrefix))
                return false;

            if (_owner.State != FighterState.Idle &&
                _owner.State != FighterState.Run &&
                _owner.State != FighterState.Block)
                return false;

            bool sHeldOrRecent = blockPressed || (totalSeconds - _lastSTime <= 0.15);
            if (sHeldOrRecent && throwPressed)
            {
                if (!_owner.ConsumeChakra(_cfg.BeastBeamChakraCost))
                {
                    _owner.NotifyLowChakra();
                    return false;
                }

                StartSkill(_owner.FacingRight);
                _lastTriggerTime = totalSeconds;
                return true;
            }
            return false;
        }

        public void StartSkill(bool facingRight)
        {
            _facingRight = facingRight;
            _owner.SetFacing(facingRight);
            _owner.EnterBeastBeamState();

            Phase = BeastSkillPhase.IntroDashEffect;
            _phaseTimer = 0;
            _animTimer = 0;
            _currentFrame = 1;
            _muzzleFrame = 43;
            _beamFrame = 46;
            _smallBeamHit = false;
            _bigBeamHit = false;

            _introFxSprite.Source = ImageCache.Get("Assets/effect/HieuUngNaruto/narutoHUdichchuyen1.png");
            _introFxSprite.Width = 110;
            _introFxSprite.Height = 110;
            _introFxSprite.Visibility = Visibility.Visible;

            _beastSprite.Visibility = Visibility.Collapsed;
            _muzzleBurstSprite.Visibility = Visibility.Collapsed;
            _beamSprite.Visibility = Visibility.Collapsed;
        }

        public bool Update(double dt, Fighter? target)
        {
            if (!IsActive) return false;
            if (_owner.IsDead)
            {
                HideAll();
                Phase = BeastSkillPhase.None;
                return false;
            }

            _phaseTimer += dt;
            _animTimer += dt;

            Rect narutoBounds = _owner.Bounds;
            double ownerCenterX = narutoBounds.Left + narutoBounds.Width / 2.0;

            switch (Phase)
            {
                case BeastSkillPhase.IntroDashEffect:
                    {
                        PositionOnBounds(narutoBounds, _introFxSprite, _introFxSprite.Width, _introFxSprite.Height, offsetY: 10);
                        if (_animTimer >= 0.06)
                        {
                            _animTimer -= 0.06;
                            _currentFrame++;
                            if (_currentFrame > 4)
                            {
                                _introFxSprite.Visibility = Visibility.Collapsed;
                                _owner.Sprite.Visibility = Visibility.Collapsed;
                                Phase = BeastSkillPhase.Charging1To40;
                                _phaseTimer = 0;
                                _animTimer = 0;
                                _currentFrame = 1;
                                ShowBeastFrame(1, narutoBounds);
                            }
                            else
                            {
                                _introFxSprite.Source = ImageCache.Get($"Assets/effect/HieuUngNaruto/narutoHUdichchuyen{_currentFrame}.png");
                            }
                        }
                        break;
                    }

                case BeastSkillPhase.Charging1To40:
                    {
                        ShowBeastFrame(_currentFrame, narutoBounds);
                        if (_animTimer >= 0.085)
                        {
                            _animTimer -= 0.085;
                            if (_currentFrame < 40)
                            {
                                _currentFrame++;
                                ShowBeastFrame(_currentFrame, narutoBounds);
                            }
                            else
                            {
                                Phase = BeastSkillPhase.HoldFrame40;
                                _phaseTimer = 0;
                                _animTimer = 0;
                                ShowBeastFrame(40, narutoBounds);
                            }
                        }
                        break;
                    }

                case BeastSkillPhase.HoldFrame40:
                    {
                        ShowBeastFrame(40, narutoBounds);
                        if (_phaseTimer >= 1.0)
                        {
                            Phase = BeastSkillPhase.PrepareBeam41To45;
                            _phaseTimer = 0;
                            _animTimer = 0;
                            _currentFrame = 41;
                            _muzzleFrame = 43;
                            _beamSprite.Visibility = Visibility.Collapsed;

                            ShowBeastAndMuzzle(41, 43, narutoBounds);
                        }
                        break;
                    }

                case BeastSkillPhase.PrepareBeam41To45:
                    {
                        if (_animTimer >= 0.075)
                        {
                            _animTimer -= 0.075;
                            if (_muzzleFrame < 45)
                            {
                                _muzzleFrame++;
                                if (_muzzleFrame >= 45)
                                    _currentFrame = 42;
                            }
                            else
                            {
                                Phase = BeastSkillPhase.FiringSmallBeam;
                                _phaseTimer = 0;
                                _animTimer = 0;
                                _currentFrame = 42;
                                _muzzleFrame = 45;
                                _beamFrame = 46;

                                var layout = ShowBeastAndMuzzle(42, 45, narutoBounds);
                                ShowSmallBeamFrame(46, layout);
                                TryHitSmallBeam(layout, ownerCenterX, target);
                                break;
                            }
                        }

                        var curLayout = ShowBeastAndMuzzle(_currentFrame, _muzzleFrame, narutoBounds);
                        if (_muzzleFrame == 45)
                            TryHitSmallBeam(curLayout, ownerCenterX, target);
                        break;
                    }

                case BeastSkillPhase.FiringSmallBeam:
                    {
                        if (_phaseTimer >= SmallBeamDuration)
                        {
                            _muzzleBurstSprite.Visibility = Visibility.Collapsed;
                            _beamSprite.Visibility = Visibility.Collapsed;

                            Phase = BeastSkillPhase.WaitBeforeBigBeam;
                            _phaseTimer = 0;
                            _animTimer = 0;
                            ShowBeastFrame(42, narutoBounds);
                            break;
                        }

                        while (_animTimer >= 0.07)
                        {
                            _animTimer -= 0.07;
                            _beamFrame++;
                            if (_beamFrame > 51) _beamFrame = 46;
                        }

                        var layout = ShowBeastAndMuzzle(42, 45, narutoBounds);
                        ShowSmallBeamFrame(_beamFrame, layout);
                        TryHitSmallBeam(layout, ownerCenterX, target);
                        break;
                    }

                case BeastSkillPhase.WaitBeforeBigBeam:
                    {
                        // Tắt khối năng lượng đầu nòng cho tia 2 không có cầu
                        _muzzleBurstSprite.Visibility = Visibility.Collapsed;
                        _beamSprite.Visibility = Visibility.Collapsed;
                        ShowBeastFrame(42, narutoBounds);

                        if (_phaseTimer >= WaitBeforeBigDuration)
                        {
                            Phase = BeastSkillPhase.BeamBurst52To60;
                            _phaseTimer = 0;
                            _animTimer = 0;
                            _beamFrame = 52;

                            Rect beastRect = ShowBeastFrame(42, narutoBounds);
                            double burstHeight = BigBeamStartHeight;
                            ShowBigBeamFrame(52, beastRect, burstHeight);
                            TryHitBigBeam(beastRect, ownerCenterX, target, burstHeight);
                        }
                        break;
                    }

                case BeastSkillPhase.BeamBurst52To60:
                    {
                        _muzzleBurstSprite.Visibility = Visibility.Collapsed;

                        if (_phaseTimer >= BigBeamDuration)
                        {
                            _beamSprite.Visibility = Visibility.Collapsed;
                            ShowBeastFrame(42, narutoBounds);
                            Phase = BeastSkillPhase.Recovering;
                            _phaseTimer = 0;
                            if (target != null && !target.IsDead && target.State != FighterState.Knockdown)
                                target.KnockdownAndQuickGetUp(ownerCenterX, lieDuration: 0.35, knockbackSpeed: 420);
                            break;
                        }

                        while (_animTimer >= 0.065)
                        {
                            _animTimer -= 0.065;
                            _beamFrame++;
                            if (_beamFrame > 60) _beamFrame = 53;
                        }

                        double growT = Math.Clamp(_phaseTimer / 0.25, 0.0, 1.0);
                        double burstHeight = _beamFrame == 52
                            ? BigBeamStartHeight
                            : BigBeamStartHeight + growT * (BigBeamMaxHeight - BigBeamStartHeight);

                        Rect beastRect = ShowBeastFrame(42, narutoBounds);
                        ShowBigBeamFrame(_beamFrame, beastRect, burstHeight);
                        TryHitBigBeam(beastRect, ownerCenterX, target, burstHeight);
                        break;
                    }

                case BeastSkillPhase.Recovering:
                    {
                        ShowBeastFrame(42, narutoBounds);
                        if (_phaseTimer >= 0.2)
                        {
                            HideAll();
                            Phase = BeastSkillPhase.None;
                        }
                        break;
                    }
            }

            return true;
        }

        private readonly record struct BeamAnchorLayout(
            double MuzzleLeft,
            double MuzzleRight,
            double MuzzleCenterX,
            double MuzzleCenterY,
            double MuzzleWidth,
            double MuzzleHeight);

        private Rect ShowBeastFrame(int frame, Rect narutoBounds)
        {
            BitmapSource bmp = ImageCache.Get($"{_cfg.BeastPrefix}{frame}.png");
            _beastSprite.Source = bmp;

            double rawW = bmp.PixelWidth > 0 ? bmp.PixelWidth : 78;
            double rawH = bmp.PixelHeight > 0 ? bmp.PixelHeight : 60;
            double w = rawW * BeastSpriteScale;
            double h = rawH * BeastSpriteScale;

            _beastSprite.Width = w;
            _beastSprite.Height = h;
            _beastSprite.Visibility = Visibility.Visible;

            ApplyFlip(_beastSprite, _facingRight);

            double ownerCenterX = narutoBounds.Left + narutoBounds.Width / 2.0;
            double left = Math.Clamp(ownerCenterX - w / 2.0, 0, Math.Max(0, _stageWidth - w));
            double top = _groundY - h;

            Canvas.SetLeft(_beastSprite, left);
            Canvas.SetTop(_beastSprite, top);

            return new Rect(left, top, w, h);
        }

        private BeamAnchorLayout ShowBeastAndMuzzle(int beastFrame, int muzzleFrame, Rect narutoBounds)
        {
            Rect beastRect = ShowBeastFrame(beastFrame, narutoBounds);

            BitmapSource muzzleBmp = ImageCache.Get($"{_cfg.BeastPrefix}{muzzleFrame}.png");
            _muzzleBurstSprite.Source = muzzleBmp;

            double rawMw = muzzleBmp.PixelWidth > 0 ? muzzleBmp.PixelWidth : 50;
            double rawMh = muzzleBmp.PixelHeight > 0 ? muzzleBmp.PixelHeight : 46;
            double mw = rawMw * MuzzleSpriteScale;
            double mh = rawMh * MuzzleSpriteScale;

            _muzzleBurstSprite.Width = mw;
            _muzzleBurstSprite.Height = mh;
            _muzzleBurstSprite.Visibility = Visibility.Visible;

            ApplyFlip(_muzzleBurstSprite, _facingRight);

            double mouthY = beastRect.Top + beastRect.Height * MouthHeightRatio;
            double muzzleLeft = _facingRight
                ? beastRect.Right - 14.0 + MuzzleGapFromBeast
                : beastRect.Left + 14.0 - MuzzleGapFromBeast - mw;

            double muzzleTop = mouthY - mh / 2.0;
            double muzzleCenterX = muzzleLeft + mw / 2.0;
            double muzzleCenterY = muzzleTop + mh / 2.0;

            Canvas.SetLeft(_muzzleBurstSprite, muzzleLeft);
            Canvas.SetTop(_muzzleBurstSprite, muzzleTop);

            return new BeamAnchorLayout(muzzleLeft, muzzleLeft + mw, muzzleCenterX, muzzleCenterY, mw, mh);
        }

        // Tia bé nằm đúng chính giữa khối năng lượng/quả cầu
        private void GetSmallBeamRect(BeamAnchorLayout layout, out double startX, out double beamWidth, out double finalHeight, out double topY)
        {
            double tuck = layout.MuzzleWidth * SmallBeamOverlapRatio;

            if (_facingRight)
            {
                startX = layout.MuzzleCenterX - tuck * 0.35;
                beamWidth = Math.Max(40, _stageWidth - startX);
            }
            else
            {
                double endX = layout.MuzzleCenterX + tuck * 0.35;
                startX = 0;
                beamWidth = Math.Max(40, endX);
            }

            finalHeight = SmallBeamHeight;
            topY = layout.MuzzleCenterY - finalHeight / 2.0 + SmallBeamVerticalOffset;
        }

        private void ShowSmallBeamFrame(int frame, BeamAnchorLayout layout)
        {
            BitmapSource beamFrame = ImageCache.Get($"{_cfg.BeastPrefix}{frame}.png");
            int cropHeight = Math.Min(SmallBeamSourceCropHeight, beamFrame.PixelHeight);
            int cropTop = beamFrame.PixelHeight - cropHeight;
            var croppedBeam = new CroppedBitmap(
                beamFrame,
                new Int32Rect(0, cropTop, beamFrame.PixelWidth, cropHeight));
            if (croppedBeam.CanFreeze) croppedBeam.Freeze();
            _beamSprite.Source = croppedBeam;

            GetSmallBeamRect(layout, out double startX, out double beamWidth, out double finalHeight, out double topY);

            _beamSprite.Width = beamWidth;
            _beamSprite.Height = finalHeight;
            _beamSprite.Visibility = Visibility.Visible;

            ApplyFlip(_beamSprite, _facingRight);
            Canvas.SetLeft(_beamSprite, startX);
            Canvas.SetTop(_beamSprite, topY);
        }

        // Tia thứ hai không có cầu, nằm đúng chính giữa mồm Cửu Vĩ/Naruto
        private void GetBigBeamRect(Rect beastRect, double beamHeight, out double startX, out double beamWidth, out double finalHeight, out double topY)
        {
            double mouthCenterY = beastRect.Top + beastRect.Height * MouthHeightRatio;

            if (_facingRight)
            {
                startX = beastRect.Right - 14.0;
                beamWidth = Math.Max(40, _stageWidth - startX);
            }
            else
            {
                double endX = beastRect.Left + 14.0;
                startX = 0;
                beamWidth = Math.Max(40, endX);
            }

            finalHeight = beamHeight;
            topY = mouthCenterY - finalHeight / 2.0;
        }

        private void ShowBigBeamFrame(int frame, Rect beastRect, double beamHeight)
        {
            _beamSprite.Source = ImageCache.Get($"{_cfg.BeastPrefix}{frame}.png");

            GetBigBeamRect(beastRect, beamHeight, out double startX, out double beamWidth, out double finalHeight, out double topY);

            _beamSprite.Width = beamWidth;
            _beamSprite.Height = finalHeight;
            _beamSprite.Visibility = Visibility.Visible;

            ApplyFlip(_beamSprite, _facingRight);
            Canvas.SetLeft(_beamSprite, startX);
            Canvas.SetTop(_beamSprite, topY);
        }

        private void TryHitSmallBeam(BeamAnchorLayout layout, double ownerCenterX, Fighter? target)
        {
            if (target == null || target.IsDead || _smallBeamHit) return;

            double hitStartX;
            double hitWidth;
            if (_facingRight)
            {
                hitStartX = Math.Min(ownerCenterX, layout.MuzzleLeft);
                hitWidth = Math.Max(40, _stageWidth - hitStartX);
            }
            else
            {
                double hitEndX = Math.Max(ownerCenterX, layout.MuzzleRight);
                hitStartX = 0;
                hitWidth = Math.Max(40, hitEndX);
            }

            double hitHeight = Math.Max(SmallBeamHeight, layout.MuzzleHeight);
            double hitTopY = layout.MuzzleCenterY - hitHeight / 2.0;
            Rect hitRect = new(hitStartX, hitTopY, hitWidth, hitHeight);

            if (hitRect.IntersectsWith(target.Bounds))
            {
                _smallBeamHit = true;
                int smallDamage = Math.Max(8, (int)Math.Round(_cfg.BeastBeamDamage * SmallBeamDamageRatio));
                double holdStun = Math.Max(0.6, (SmallBeamDuration - _phaseTimer) + WaitBeforeBigDuration + 0.1);
                target.TakeDamage(
                    smallDamage,
                    stunDuration: holdStun,
                    knockdown: false,
                    sourceX: ownerCenterX,
                    isUltimate: false,
                    lightHit: false,
                    customKnockbackSpeed: 380);
            }
        }

        private void TryHitBigBeam(Rect beastRect, double ownerCenterX, Fighter? target, double beamHeight)
        {
            if (target == null || target.IsDead || _bigBeamHit) return;

            GetBigBeamRect(beastRect, beamHeight, out double startX, out double beamWidth, out double finalHeight, out double topY);

            double hitStartX;
            double hitWidth;
            if (_facingRight)
            {
                hitStartX = Math.Min(ownerCenterX, startX);
                hitWidth = Math.Max(40, _stageWidth - hitStartX);
            }
            else
            {
                double hitEndX = Math.Max(ownerCenterX, startX + beamWidth);
                hitStartX = 0;
                hitWidth = Math.Max(40, hitEndX);
            }

            Rect hitRect = new(hitStartX, topY, hitWidth, finalHeight);

            if (hitRect.IntersectsWith(target.Bounds))
            {
                _bigBeamHit = true;
                int smallDamage = Math.Max(8, (int)Math.Round(_cfg.BeastBeamDamage * SmallBeamDamageRatio));
                int bigDamage = Math.Max(15, _cfg.BeastBeamDamage - smallDamage);
                double holdBigStun = Math.Max(0.8, (BigBeamDuration - _phaseTimer) + 0.12);
                target.TakeDamage(
                    bigDamage,
                    stunDuration: holdBigStun,
                    knockdown: true,
                    sourceX: ownerCenterX,
                    isUltimate: true,
                    customKnockbackSpeed: 680);
            }
        }

        private static void PositionOnBounds(Rect bounds, FrameworkElement el, double w, double h, double offsetY)
        {
            Canvas.SetLeft(el, bounds.Left + bounds.Width / 2.0 - w / 2.0);
            Canvas.SetTop(el, bounds.Top + bounds.Height / 2.0 - h / 2.0 + offsetY);
        }

        private static void ApplyFlip(FrameworkElement el, bool facingRight)
        {
            el.RenderTransformOrigin = new Point(0.5, 0.5);
            el.RenderTransform = facingRight ? Transform.Identity : new ScaleTransform(-1, 1);
        }

        public void HideAll()
        {
            _owner.Sprite.Visibility = Visibility.Visible;
            _introFxSprite.Visibility = Visibility.Collapsed;
            _beastSprite.Visibility = Visibility.Collapsed;
            _muzzleBurstSprite.Visibility = Visibility.Collapsed;
            _beamSprite.Visibility = Visibility.Collapsed;
            _owner.ExitBeastBeamState();
        }
        // [MỚI] Gỡ toàn bộ layer Cửu Vĩ khỏi GameCanvas khi Naruto được hoán đổi sang Sasuke
        public void DetachFromCanvas(Canvas canvas)
        {
            HideAll();
            canvas.Children.Remove(_introFxSprite);
            canvas.Children.Remove(_beastSprite);
            canvas.Children.Remove(_beamSprite);
            canvas.Children.Remove(_muzzleBurstSprite);
        }
    }
}
