using System;
using System.Windows.Input;

namespace BleachVsNarutoMini.Entities
{
    public class Naruto : Fighter
    {
        private static readonly FighterConfig Config = new()
        {
            Transform = new AnimClip
            {
                Prefix = "Naruto/bienthan/narutochieudacbiet",
                Start = 1,
                Frames = 15,
                FrameTime = 0.068
            },
            Idle = new AnimClip { Prefix = "Naruto/dung/narutodung", Start = 1, Frames = 6, FrameTime = 0.12 },
            Run = new AnimClip { Prefix = "Naruto/chay/narutochay", Start = 1, Frames = 6, FrameTime = 0.08 },
            Jump = new AnimClip { Prefix = "Naruto/nhay/narutonhay", Start = 1, Frames = 5, FrameTime = 0.10 },
            Dash = new AnimClip { Prefix = "Naruto/dichchuyen/narutodichchuyen", Start = 1, Frames = 2, FrameTime = 0.1 },
            Block = new AnimClip { Prefix = "Naruto/thuthe/narutongoi", Start = 1, Frames = 4, FrameTime = 0.08 },

            Attack = new AnimClip { Prefix = "Naruto/danhthuong/narutodanh", Start = 1, Frames = 17, FrameTime = 0.06 },
            ComboSplitFrame = 5,
            JumpAttack = new AnimClip { Prefix = "Naruto/nhaydanh/narutonhaydanh", Start = 1, Frames = 9, FrameTime = 0.06 },
            CrouchAttack = new AnimClip { Prefix = "Naruto/ngoidanh/narutongoidanh", Start = 1, Frames = 4, FrameTime = 0.07 },

            Throw = new AnimClip { Prefix = "Naruto/nemphitieu/narutonemphitieu", Start = 1, Frames = 4, FrameTime = 0.07 },
            JumpThrow = new AnimClip { Prefix = "Naruto/nhaynemphitieu/narutonhaynemphitieu", Start = 1, Frames = 3, FrameTime = 0.07 },

            Special1 = new AnimClip { Prefix = "Naruto/danhdacbiet/narutodanhdacbiet", Start = 1, Frames = 18, FrameTime = 0.06 },
            Special2 = new AnimClip
            {
                Prefix = "Naruto/chieudacbiet/narutodacbiet",
                Start = 1,
                Frames = 15,
                FrameTime = 0.075,
                FrameOffsetsY = new double[]
                {
                    0, 0, 6, -4, -4, 5, 4, 6, -10, -10, 4, -8, -8, 2, 0
                }
            },
            Ultimate = new AnimClip { Prefix = "Naruto/rasengan/narutorasengan", Start = 1, Frames = 45, FrameTime = 0.06 },

            Hurt = new AnimClip { Prefix = "Naruto/bidanh/narutobidanh", Start = 1, Frames = 2, FrameTime = 0.10 },
            Knockdown = new AnimClip
            {
                Prefix = "Naruto/bidanhlientiep/narutobidanh",
                Start = 1,
                Frames = 4,
                FrameTime = 0.11,
                FrameOffsetsY = new double[] { 0, 0, 24, 26 }
            },
            GetUp = new AnimClip { Prefix = "Naruto/ngoiday/narutongoiday", Start = 1, Frames = 3, FrameTime = 0.10 },
            DashEffect = new EffectConfig
            {
                Prefix = "Assets/effect/HieuUngNaruto/narutoHUdichchuyen",
                Frames = 4,
                FrameTime = 0.06,
                Width = 110,
                Height = 110,
                IsCenterY = true,
                OffsetY = 40,
                ZIndex = 2
            },
            AttackDamage = 5,
            CrouchAttackDamage = 10,
            JumpAttackDamage = 8,
            ThrowDamage = 10,
            Special1Damage = 25,
            Special2Damage = 55,
            UltimateDamage = 60,
            UltimateReach = 40,

            // [Phát thêm] Chỉnh sát thương & Chakra chiêu S + U tại đây
            BeastPrefix = "Naruto/chuong/narutochuong",
            BeastBeamDamage = 75,
            BeastBeamChakraCost = 120,

            UltimateChargeFrames = 16,
            UltimateDashSpeed = 950,
            UltimateDashDistance = 420,

            Width = 180,
            Height = 180,
            BodyWidthRatio = 0.28,
            BodyHeight = 90,
            AttackReach = 26,
            GroundBottom = 565,
            FootPadding = 0,
            StartFacingRight = true
        };

        public TailedBeastBeamSkill BeastSkill { get; } // [Phát thêm] Chiêu S + U

        private double _narutoElapsedSeconds;

        public Naruto() : base(100, Config, Key.A, Key.D, Key.K, Key.J, Key.S, Key.U, Key.I, Key.L)
        {
            BeastSkill = new TailedBeastBeamSkill(this, Config);
        }

        public override void UpdateLogic(double dt)
        {
            _narutoElapsedSeconds += dt;

            // Đồng bộ trạng thái khóa input trước khi xử lý chiêu S + U.
            SyncOpponentSkillInputLock(dt);

            if (BeastSkill.IsActive)
            {
                BeastSkill.Update(dt, Opponent);
                Draw();
                return;
            }

            // <--- SỬA DÒNG NÀY: Thêm "&& !IsAttackLocked" để khóa chiêu S + U trong 15s rượt bắt
            if (!IsKeyboardLocked && !IsAttackLocked && BeastSkill.TryTriggerFromInput(BlockKey, ThrowKey, FacingRight, _narutoElapsedSeconds))
                return;

            base.UpdateLogic(dt);
        }
    }
}
