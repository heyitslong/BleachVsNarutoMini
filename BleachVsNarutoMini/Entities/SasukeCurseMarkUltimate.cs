using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using InputManager = BleachVsNarutoMini.Engine.InputManager;

namespace BleachVsNarutoMini.Entities
{


    public class SasukeTransformSkill
    {
        public const string ChuongPrefix = "Sasuke/chuong/sasukechuong";
        private const string FallbackPrefix = "chuong/sasukechuong";
        private const string SmokePrefix = "Assets/effect/khiNhanVatChayNhanh/bui";

        private enum Phase
        {
            Idle,
            StartFlicker33,
            Transform1To18,
            Teleport1Appear33,
            Combo19To31,
            Hold31WaitApex,
            Teleport2Appear33,
            AirJuggle34To38,
            Teleport3Appear32,
            AirCombo39To65,
            WaitOpponentNearGround,
            Teleport4ToGround32,
            GroundRelaunch18To31,
            WaitTwoThirdsAscent,
            BackstabSlam70To77,
            FinalTeleportToBase
        }

        private readonly Sasuke _owner;
        private Phase _phase = Phase.Idle;

        private int _frame = 1;
        private double _timer;
        private double _phaseTimer;
        private int _flickerStep;
        private bool _ultWasDown;
        private bool _updatedByOwnerThisFrame;

        private bool _hit1Done;
        private bool _hit2Done;
        private bool _hit3Part1Done;
        private bool _hit3Part2Done;
        private bool _hit4Done;
        private bool _hit5Done;


        private double _oppStartFeetY;
        private double _oppTargetFeetY;
        private double _oppMoveSpeedY;
        private bool _controlOpponentY;


        private double _baseScale = -1;
        private bool _useFallbackPrefix;

        public bool IsActive => _phase != Phase.Idle;

        public SasukeTransformSkill(Sasuke owner)
        {
            _owner = owner;
        }


        public void TryTriggerFromInput(Key keyUp, Key keyUlt, Key keyUltAlt)
        {
            bool upDown = InputManager.IsKeyDown(keyUp);
            bool ultDown = InputManager.IsKeyDown(keyUlt) || (keyUltAlt != Key.None && InputManager.IsKeyDown(keyUltAlt));
            bool ultPressed = ultDown && !_ultWasDown;
            _ultWasDown = ultDown;

            if (IsActive)
            {

                if (_owner.State != FighterState.Transform)
                    CancelAndReset(_owner.Opponent);
                else
                    return;
            }

            if (!upDown || !ultPressed) return;

            if (_owner.IsDead || _owner.IsComboLocked || _owner.IsKeyboardLocked) return;


            bool isBaseReadyState = _owner.State == FighterState.Idle
                                 || _owner.State == FighterState.Run
                                 || _owner.State == FighterState.Block;
            if (!isBaseReadyState) return;

            if (_owner.TransformCooldownRemaining > 0) return;

            if (!_owner.ConsumeChakra(_owner.TransformCost))
            {
                _owner.NotifyLowChakra();
                return;
            }

            Start();
        }

        private void Start()
        {
            EnsureBaseScale();
            _owner.EnterTransformState();

            _phase = Phase.StartFlicker33;
            _frame = 33;
            _timer = 0;
            _phaseTimer = 0;
            _flickerStep = 0;
            _updatedByOwnerThisFrame = false;

            _hit1Done = _hit2Done = _hit3Part1Done = _hit3Part2Done = _hit4Done = _hit5Done = false;
            _controlOpponentY = false;


            SpawnSmokeEffect(_owner.BodyCenterX, _owner.FeetPositionY);


            ApplyChuongFrame(33);
            _owner.Sprite.Opacity = 0.45;
        }

        internal bool UpdateFromOwner(double dt, Fighter? target)
        {
            if (!IsActive) return false;
            _updatedByOwnerThisFrame = true;
            return UpdateCore(dt, target);
        }

        public bool Update(double dt, Fighter target)
        {
            if (_updatedByOwnerThisFrame)
            {
                _updatedByOwnerThisFrame = false;
                return IsActive;
            }

            return UpdateCore(dt, target);
        }

        private bool UpdateCore(double dt, Fighter? target)
        {
            if (!IsActive) return false;


            if (_owner.State != FighterState.Transform)
            {
                CancelAndReset(target);
                return false;
            }


            if (target == null || target.IsDead)
            {
                if (_phase != Phase.FinalTeleportToBase)
                {
                    EnterPhase(Phase.FinalTeleportToBase);
                }
            }

            _timer += dt;
            _phaseTimer += dt;


            if (_controlOpponentY && target != null && !target.IsDead)
            {
                target.SetComboLock(0.4);
                target.SetAirSuspend(0.4);

                double nextFeetY = MoveTowards(target.FeetPositionY, _oppTargetFeetY, _oppMoveSpeedY * dt);
                target.SetFeetY(nextFeetY);
            }

            switch (_phase)
            {

                case Phase.StartFlicker33:
                    ApplyChuongFrame(33);
                    if (_timer >= 0.032)
                    {
                        _timer = 0;
                        _flickerStep++;
                        _owner.Sprite.Opacity = (_flickerStep % 2 == 0) ? 1.0 : 0.35;

                        if (_flickerStep >= 5)
                        {
                            _owner.Sprite.Opacity = 1.0;
                            _frame = 1;
                            ApplyChuongFrame(1);
                            EnterPhase(Phase.Transform1To18);
                        }
                    }
                    break;


                case Phase.Transform1To18:
                    ApplyChuongFrame(_frame);
                    if (_timer >= 0.045)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 18)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {

                            SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);


                            PlaceInFrontOfOpponentFacing(target!, gapBetweenBodies: 24.0, targetFeetY: target!.FeetPositionY);


                            _frame = 33;
                            ApplyChuongFrame(33);
                            EnterPhase(Phase.Teleport1Appear33);
                        }
                    }
                    break;


                case Phase.Teleport1Appear33:
                    ApplyChuongFrame(33);
                    if (_phaseTimer >= 0.075)
                    {
                        _frame = 19;
                        ApplyChuongFrame(19);
                        EnterPhase(Phase.Combo19To31);
                    }
                    break;


                case Phase.Combo19To31:
                    ApplyChuongFrame(_frame);

                    if (_frame == 22 && !_hit1Done && target != null)
                    {
                        _hit1Done = true;
                        target.BreakGuardIfBlocking(_owner.BodyCenterX);
                        target.TakeDamage(10, stunDuration: 2.5, knockdown: false, sourceX: _owner.BodyCenterX, airHit: true);
                        target.SetComboLock(3.0);
                        target.SetAirSuspend(2.5);

                        _oppStartFeetY = target.FeetPositionY;
                        _oppTargetFeetY = Math.Max(145.0, _owner.GroundY - 235.0);
                        _oppMoveSpeedY = 760.0;
                        _controlOpponentY = true;
                    }

                    if (_timer >= 0.048)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 31)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {

                            _frame = 31;
                            ApplyChuongFrame(31);
                            EnterPhase(Phase.Hold31WaitApex);
                        }
                    }
                    break;


                case Phase.Hold31WaitApex:
                    ApplyChuongFrame(31);
                    if (target != null && (Math.Abs(target.FeetPositionY - _oppTargetFeetY) <= 4.0 || _phaseTimer >= 0.35))
                    {
                        _controlOpponentY = false;


                        SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);


                        PlaceFacingOpponentAtHeight(target, gapBetweenBodies: 20.0, targetFeetY: target.FeetPositionY);
                        _frame = 33;
                        ApplyChuongFrame(33);
                        EnterPhase(Phase.Teleport2Appear33);
                    }
                    break;


                case Phase.Teleport2Appear33:
                    ApplyChuongFrame(33);
                    if (_phaseTimer >= 0.07)
                    {
                        _frame = 34;
                        ApplyChuongFrame(34);
                        EnterPhase(Phase.AirJuggle34To38);
                    }
                    break;


                case Phase.AirJuggle34To38:
                    ApplyChuongFrame(_frame);

                    if (_frame == 35 && !_hit2Done && target != null)
                    {
                        _hit2Done = true;
                        target.TakeDamage(10, stunDuration: 2.5, knockdown: false, sourceX: _owner.BodyCenterX, airHit: true);
                        target.SetComboLock(3.0);
                        target.SetAirSuspend(2.5);

                        _oppStartFeetY = target.FeetPositionY;
                        _oppTargetFeetY = Math.Max(95.0, target.FeetPositionY - 62.0);
                        _oppMoveSpeedY = 360.0;
                        _controlOpponentY = true;
                    }

                    if (_timer >= 0.052)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 38)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {
                            _controlOpponentY = false;


                            SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);
                            PlaceFacingOpponentAtHeight(target!, gapBetweenBodies: 18.0, targetFeetY: target!.FeetPositionY);
                            SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.10);

                            _frame = 32;
                            ApplyChuongFrame(32);
                            EnterPhase(Phase.Teleport3Appear32);
                        }
                    }
                    break;


                case Phase.Teleport3Appear32:
                    ApplyChuongFrame(32);
                    if (_phaseTimer >= 0.06)
                    {
                        _frame = 39;
                        ApplyChuongFrame(39);
                        EnterPhase(Phase.AirCombo39To65);
                    }
                    break;


                case Phase.AirCombo39To65:
                    ApplyChuongFrame(_frame);

                    if (target != null)
                    {
                        if (_frame == 46 && !_hit3Part1Done)
                        {
                            _hit3Part1Done = true;
                            target.TakeDamage(8, stunDuration: 2.0, knockdown: false, sourceX: _owner.BodyCenterX, airHit: true);
                            target.SetComboLock(2.5);
                            target.SetAirSuspend(2.0);
                        }

                        if (_frame == 57 && !_hit3Part2Done)
                        {
                            _hit3Part2Done = true;
                            _controlOpponentY = false;


                            target.TakeDamage(
                                10,
                                stunDuration: 2.5,
                                knockdown: true,
                                sourceX: _owner.BodyCenterX,
                                airSlam: true);
                            target.SetComboLock(2.5);
                            target.ForceSlamVelocity(1180.0);
                        }
                    }

                    if (_timer >= 0.042)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 65)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {
                            _frame = 65;
                            ApplyChuongFrame(65);
                            EnterPhase(Phase.WaitOpponentNearGround);
                        }
                    }
                    break;


                case Phase.WaitOpponentNearGround:
                    ApplyChuongFrame(65);
                    if (target != null && (target.FeetPositionY >= _owner.GroundY - 4.0 || _phaseTimer >= 0.45))
                    {
                        _controlOpponentY = false;


                        SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);

                        PlaceFacingOpponentAtHeight(target, gapBetweenBodies: 22.0, targetFeetY: _owner.GroundY);
                        SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.11);

                        _frame = 32;
                        ApplyChuongFrame(32);
                        EnterPhase(Phase.Teleport4ToGround32);
                    }
                    break;


                case Phase.Teleport4ToGround32:
                    ApplyChuongFrame(32);
                    if (_phaseTimer >= 0.065)
                    {
                        _frame = 18;
                        ApplyChuongFrame(18);
                        EnterPhase(Phase.GroundRelaunch18To31);
                    }
                    break;


                case Phase.GroundRelaunch18To31:
                    ApplyChuongFrame(_frame);

                    if (_frame == 22 && !_hit4Done && target != null)
                    {
                        _hit4Done = true;
                        target.TakeDamage(8, stunDuration: 2.5, knockdown: false, sourceX: _owner.BodyCenterX, airHit: true);
                        target.SetComboLock(2.5);
                        target.SetAirSuspend(2.5);

                        _oppStartFeetY = target.FeetPositionY;
                        _oppTargetFeetY = Math.Max(130.0, _owner.GroundY - 255.0);
                        _oppMoveSpeedY = 740.0;
                        _controlOpponentY = true;
                    }

                    if (_timer >= 0.046)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 31)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {
                            _frame = 31;
                            ApplyChuongFrame(31);
                            EnterPhase(Phase.WaitTwoThirdsAscent);
                        }
                    }
                    break;


                case Phase.WaitTwoThirdsAscent:
                    ApplyChuongFrame(31);
                    if (target != null)
                    {
                        double totalAscent = Math.Max(1.0, Math.Abs(_oppStartFeetY - _oppTargetFeetY));
                        double risen = Math.Abs(_oppStartFeetY - target.FeetPositionY);

                        if (risen >= totalAscent * (2.0 / 3.0) || _phaseTimer >= 0.30)
                        {
                            _controlOpponentY = false;


                            SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);


                            PlaceBehindOpponent(target, gapBehind: 16.0, targetFeetY: target.FeetPositionY - 14.0);
                            SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.10);

                            _frame = 70;
                            ApplyChuongFrame(70);
                            EnterPhase(Phase.BackstabSlam70To77);
                        }
                    }
                    break;


                case Phase.BackstabSlam70To77:
                    ApplyChuongFrame(_frame);

                    if (_frame == 72 && !_hit5Done && target != null)
                    {
                        _hit5Done = true;
                        target.SetComboLock(0);
                        target.SetAirSuspend(0);

                        target.TakeDamage(
                            30,
                            stunDuration: 1.25,
                            knockdown: true,
                            sourceX: _owner.BodyCenterX,
                            isUltimate: true,
                            airSlam: true);


                        target.ForceSlamVelocity(1480.0);
                    }

                    if (_timer >= 0.052)
                    {
                        _timer = 0;
                        _frame++;
                        if (_frame <= 77)
                        {
                            ApplyChuongFrame(_frame);
                        }
                        else
                        {
                            EnterPhase(Phase.FinalTeleportToBase);
                        }
                    }
                    break;


                case Phase.FinalTeleportToBase:

                    SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.14);


                    if (target != null && !target.IsDead)
                        PlaceFacingOpponentAtHeight(target, gapBetweenBodies: 68.0, targetFeetY: _owner.GroundY);
                    else
                        _owner.SetFeetY(_owner.GroundY);


                    SpawnAfterimage32(_owner.BodyCenterX, _owner.FeetPositionY, _owner.FacingRight, 0.12);

                    RestoreBaseSpriteSize();
                    _owner.Sprite.Opacity = 1.0;
                    _controlOpponentY = false;
                    _updatedByOwnerThisFrame = false;
                    _phase = Phase.Idle;
                    _owner.ExitTransformState();
                    break;
            }

            SyncNameTag();
            return true;
        }

        private void CancelAndReset(Fighter? target)
        {
            RestoreBaseSpriteSize();
            _owner.Sprite.Opacity = 1.0;
            _controlOpponentY = false;
            _updatedByOwnerThisFrame = false;
            _phase = Phase.Idle;
            _timer = 0;
            _phaseTimer = 0;

            if (target != null)
            {
                target.SetComboLock(0);
                target.SetAirSuspend(0);
            }

            _owner.ExitTransformState();
        }

        private void EnterPhase(Phase next)
        {
            _phase = next;
            _timer = 0;
            _phaseTimer = 0;
        }


        private void ApplyChuongFrame(int frameNum)
        {
            int idx = Math.Clamp(frameNum, 1, 77);
            ImageSource src = LoadChuongSource(idx);
            if (src == null) return;

            _owner.Sprite.Source = src;
            _owner.Sprite.Stretch = Stretch.Uniform;

            double renderW = _owner.Width;
            double renderH = _owner.Height;

            if (src is BitmapSource bmp && bmp.PixelWidth > 0 && bmp.PixelHeight > 0 && _baseScale > 0)
            {
                renderW = bmp.PixelWidth * _baseScale;
                renderH = bmp.PixelHeight * _baseScale;
            }

            _owner.Sprite.Width = renderW;
            _owner.Sprite.Height = renderH;

            double offsetY = GetFrameOffsetY(idx);
            double left = _owner.BodyCenterX - renderW / 2.0;
            double top = _owner.FeetPositionY + _owner.BaseFootPadding - renderH + offsetY;

            Canvas.SetLeft(_owner.Sprite, left);
            Canvas.SetTop(_owner.Sprite, top);
            _owner.SetFlipDirection(_owner.FacingRight);
        }

        private void RestoreBaseSpriteSize()
        {
            _owner.Sprite.Width = _owner.Width;
            _owner.Sprite.Height = _owner.Height;
            Canvas.SetLeft(_owner.Sprite, _owner.X);
            Canvas.SetTop(_owner.Sprite, _owner.Y);
        }

        private void SyncNameTag()
        {
            if (_owner.NameTag == null || _owner.NameTag.Visibility != Visibility.Visible) return;

            double tagW = _owner.NameTag.ActualWidth > 0 ? _owner.NameTag.ActualWidth : (_owner.DisplayName.Length * 7.5 + 14);
            double tagH = _owner.NameTag.ActualHeight > 0 ? _owner.NameTag.ActualHeight : 20;
            Canvas.SetLeft(_owner.NameTag, _owner.BodyCenterX - tagW / 2.0);
            Canvas.SetTop(_owner.NameTag, Canvas.GetTop(_owner.Sprite) - tagH - 8);
        }

        private double GetFrameOffsetY(int frameNum)
        {

            if (frameNum >= 23 && frameNum <= 31) return -4.0;
            if (frameNum >= 66 && frameNum <= 68) return 6.0;
            return 0.0;
        }

        private void EnsureBaseScale()
        {
            if (_baseScale > 0) return;
            try
            {
                if (ImageCache.Get("Sasuke/dung/sasukedung1.png") is BitmapSource baseBmp &&
                    baseBmp.PixelWidth > 0 && baseBmp.PixelHeight > 0)
                {
                    _baseScale = Math.Min(_owner.Width / baseBmp.PixelWidth, _owner.Height / baseBmp.PixelHeight);
                }
            }
            catch { }

            if (_baseScale <= 0) _baseScale = 1.0;
        }

        private ImageSource LoadChuongSource(int frameNum)
        {
            if (!_useFallbackPrefix)
            {
                try
                {
                    var img = ImageCache.Get($"{ChuongPrefix}{frameNum}.png");
                    if (img != null) return img;
                }
                catch
                {
                    _useFallbackPrefix = true;
                }
            }

            return ImageCache.Get($"{FallbackPrefix}{frameNum}.png");
        }


        private void PlaceInFrontOfOpponentFacing(Fighter target, double gapBetweenBodies, double targetFeetY)
        {
            double oppDir = target.FacingRight ? 1.0 : -1.0;
            double desiredCenterX = target.BodyCenterX + oppDir * ((target.BodyWidth + _owner.BodyWidth) / 2.0 + gapBetweenBodies);

            _owner.SetBodyCenterX(desiredCenterX);
            _owner.SetFeetY(targetFeetY);
            _owner.SetFacing(target.BodyCenterX >= _owner.BodyCenterX);
        }


        private void PlaceFacingOpponentAtHeight(Fighter target, double gapBetweenBodies, double targetFeetY)
        {
            double side = _owner.BodyCenterX <= target.BodyCenterX ? -1.0 : 1.0;
            double desiredCenterX = target.BodyCenterX + side * ((target.BodyWidth + _owner.BodyWidth) / 2.0 + gapBetweenBodies);

            _owner.SetBodyCenterX(desiredCenterX);
            _owner.SetFeetY(targetFeetY);
            _owner.SetFacing(target.BodyCenterX >= _owner.BodyCenterX);
        }


        private void PlaceBehindOpponent(Fighter target, double gapBehind, double targetFeetY)
        {
            double oppDir = target.FacingRight ? 1.0 : -1.0;
            double behindCenterX = target.BodyCenterX - oppDir * ((target.BodyWidth + _owner.BodyWidth) / 2.0 + gapBehind);

            _owner.SetBodyCenterX(behindCenterX);
            _owner.SetFeetY(targetFeetY);
            _owner.SetFacing(target.BodyCenterX >= _owner.BodyCenterX);
        }


        private void SpawnAfterimage32(double centerX, double feetY, bool facingRight, double duration)
        {
            string prefix = _useFallbackPrefix ? FallbackPrefix : ChuongPrefix;
            double w = _owner.Width;
            double h = _owner.Height;

            if (LoadChuongSource(32) is BitmapSource bmp32 && bmp32.PixelWidth > 0 && bmp32.PixelHeight > 0 && _baseScale > 0)
            {
                w = bmp32.PixelWidth * _baseScale;
                h = bmp32.PixelHeight * _baseScale;
            }

            _owner.SpawnSkillEffect(new DustEffect(
                prefix, 32, 1, duration,
                centerX, feetY, w, h,
                isCenterY: false,
                groundOffsetY: _owner.BaseFootPadding,
                facingRight: facingRight,
                zIndex: 2,
                followOwner: null,
                followState: FighterState.Idle,
                offsetX: 0,
                offsetY: 0,
                loop: false));
        }


        private void SpawnSmokeEffect(double centerX, double feetY)
        {
            _owner.SpawnSkillEffect(new DustEffect(
                SmokePrefix, 1, 7, 0.045,
                centerX, feetY, 260, 110,
                isCenterY: false,
                groundOffsetY: 22,
                facingRight: _owner.FacingRight,
                zIndex: 3,
                followOwner: null,
                followState: FighterState.Idle,
                offsetX: 0,
                offsetY: 0,
                loop: false));
        }

        private static double MoveTowards(double current, double target, double maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
    }
}
