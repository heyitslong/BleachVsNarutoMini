using BleachVsNarutoMini.Entities;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using InputManager = BleachVsNarutoMini.Engine.InputManager;

namespace BleachVsNarutoMini.Entities
{
    public abstract class Fighter : GameObject
    {
        private const double Gravity = 1800;
        private const double JumpPower = -920;
        private const double StageMargin = 35;               // [Phát thêm] Khoảng cách lề hai bên tường để nhân vật đứng sát viền mà không lẹm hình

        // [Phát thêm] Thông số Đánh thường (Attack) chia 4 đợt combo
        private const double AttackCooldown = 0.17;          // Thời gian chờ sau khi tung đòn hất tung kết thúc chuỗi combo (giây)
        private const double AttackComboResetTime = 0.25;    // Thời gian giữ chuỗi combo giữa 2 lần bấm J (0.25 giây)
        private const double AttackStepDistance = 2;         // Giảm bước nhúc nhích khi đánh để không rê về phía trước quá nhiều

        // [Phát thêm] Thông số Lướt (Dash)
        private const double DashSpeed = 1100;
        private const double DashDistance = 200;
        private const double DashCooldown = 0.25;

        // Mức tiêu hao và tốc độ hồi Chakra
        private const double JumpChakraCost = 10;
        private const double DashChakraCost = 10;
        private const double TeleportChakraCost = 20;        // [Phát thêm] Tốc biến tốn 20 Chakra
        private const double TeleportCooldown = 1.5;         // [Phát thêm] Hồi chiêu tốc biến (1.5 giây)
        private const double ThrowChakraCost = 10;
        private const int MaxConsecutiveThrows = 2;          // [Phát thêm] Số lần ném phi tiêu liên tiếp tối đa
        private const double ThrowCooldown = 0.5;            // [Phát thêm] Thời gian chờ sau khi ném 2 lần liên tiếp (0.5 giây)
        private const double ToadSummonChakraCost = 30;      // [Phát thêm] Chakra riêng cho chiêu S + J (triệu hồi cóc)
        private const double Special1ChakraCost = 120;       // [Phát thêm] Tăng thêm 30 chakra (90 -> 120)
        private const double Special1Cooldown = 1.5;         // [Phát thêm] Tăng thêm 1 giây hồi chiêu mặc định (0.5 -> 1.5s)
        private const double SasukeSpecial1Cooldown = 3.0;   // [Phát thêm] Hồi chiêu Hỏa Độn S + U của Sasuke sau 1 lần phun (3.0s)
        private const double Special2ChakraCost = 90;
        private const double Special2Cooldown = 0.5;         // [Phát thêm] Thời gian chờ hồi Chiêu đặc biệt 2 (giây)
        private const double UltChakraCost = 100;
        private const double UltCooldown = 2.0;              // [Phát thêm] Thời gian chờ hồi chiêu cuối (2 giây)
        private const double TransformChakraCost = 130;      // [Phát thêm] Chiêu biến thân W + I tốn 130 Chakra
        private const double TransformCooldown = 5;        // [Phát thêm] Thời gian hồi chiêu biến thân (5 giây)
        private const double ChakraRegenPerSec = 10;

        // Cửa sổ 1s cho phép né/đỡ khi đối phương mở chiêu lớn; tốc biến O/6 vẫn khóa ngay lập tức.
        private const double OpponentSkillReactionWindow = 1.0;

        // Tăng nhẹ sức chịu đòn khi thủ: Guard tối đa 60 điểm.
        private const double MaxGuardValue = 60;
        private const double GuardRegenPerSec = 14;          // Tốc độ hồi thanh chống đỡ mỗi giây khi không giữ nút đỡ
        private const double GuardRegenDelay = 0.75;         // Thời gian chờ sau khi đỡ đòn mới bắt đầu hồi lại (giây)
        private const double GuardVisibleDuration = 1.5;     // Thời gian thanh chống đỡ hiện lên sau khi đỡ trúng đòn (giây)

        // [Phát thêm] Thông số đẩy lùi & hất tung khi trúng đòn
        private const double LightHitKnockbackSpeed = 30;    // Vận tốc xê dịch nhẹ về sau ở các nhịp đánh trước frame cuối
        private const double HitKnockbackSpeed = 160;        // Vận tốc bật lùi khi trúng phi tiêu / vỡ giáp
        private const double SasukeCrouchAttackKnockbackSpeed = 600; // [Phát thêm] Vận tốc đẩy lùi vừa phải khi dứt chiêu Down + 1 / S + J của Sasuke (~80px)
        private const double LaunchKnockbackSpeed = 180;     // Vận tốc bay văng ngang ra sau khi bị hất lên trời ở frame cuối
        private const double LaunchUpVelocity = -920;        // Vận tốc hất tung cao lên trời ở frame cuối đánh thường (< 0 hướng lên)
        private const double LaunchApexHoldDuration = 0.25;  // Thời gian dừng lơ lửng trên đỉnh quỹ đạo trước khi rơi xuống (giây)
        private const double UltKnockbackSpeed = 240;        // Vận tốc bật lùi mạnh khi trúng chiêu cuối/chiêu đặc biệt
        private const double KnockbackFriction = 1800;       // Lực ma sát giảm tốc độ đẩy lùi mỗi giây
        private const double KnockdownGroundDuration = 1.25; // Thời gian nằm dưới đất trước khi đứng dậy (giây)

        // [Phát thêm] Thông số không chiến khi trúng đòn nhảy đánh (JumpAttack) trên không
        private const double AirHitKnockbackSpeed = 60;      // Vận tốc đẩy lùi một ít nhỏ trên không ở các nhịp trước frame cuối
        private const double AirSuspendDuration = 0.25;      // Thời gian 2 nhân vật đứng trên không nếu đòn tiếp theo không trúng (giây)
        private const double AirSlamDownVelocity = 1150;     // Vận tốc rớt nhanh xuống đất ở tư thế nằm khi trúng frame cuối

        // [Phát thêm] Thông số chiêu S + J (Triệu hồi cóc Gamabunta 18 frame) của Naruto
        private const double ToadSummonUpVelocity = -440;    // Hơi dốc nhẹ lên trên thôi (không bị quá dốc)
        private const double ToadSummonDashSpeed = 390;      // Tốc độ nhảy tới phía trước ở pha cóc ném xiên
        private const double ToadSummonMaxJumpDist = 175;    // Phạm vi nhảy ngang ngắn vừa đủ đánh, không vọt quá dài
        private const double ToadSummonSmokeDuration = 0.14; // Thời gian hiện frame 12 (khói bùng lên)

        // [Phát thêm] Thông số chiêu Hỏa Độn giữ lửa trước mặt S + U của Sasuke (Special1)
        private const int SasukeFireLoopStartFrame = 11;     // Frame 12 (0-based index 11) bắt đầu loop tư thế phun lửa
        private const int SasukeFireLoopEndFrame = 19;       // Frame 20 (0-based index 19) kết thúc vòng loop tư thế phun lửa
        private const double SasukeFireBreathDuration = 2.8; // Thời gian Sasuke loop tư thế phun lửa (kéo dài thêm xíu)
        private const int SasukeFireBreathTotalDamage = 60;  // Tổng sát thương chiêu S + U của Sasuke
        private const int SasukeFireFinisherDamage = 15;     // Sát thương đòn nổ hất ngã khi kết thúc chiêu
        private const int SasukeFireTickDamage = 9;          // Sát thương mỗi nhịp đốt (5 nhịp x 9 = 45 + 15 = 60)
        private const double SasukeFireTickInterval = 0.48;  // Nhịp gây sát thương đốt liên tục (giây)
        private const double SasukeFireGrowDuration = 0.75;  // Thời gian ngọn lửa phóng to đạt kích thước cực đại (giây)
        private const double SasukeFireStartWidth = 150;     // Chiều dài ban đầu của luồng lửa
        private const double SasukeFireStartHeight = 100;    // Chiều cao ban đầu của luồng lửa
        private const double SasukeFireMaxWidth = 420;       // Chiều dài cực đại của luồng lửa Hỏa Độn (dài hơn)
        private const double SasukeFireMaxHeight = 265;      // Chiều cao cực đại của luồng lửa Hỏa Độn

        // [Phát thêm] Thông số chiêu liên hoàn trên không S + I của Naruto (Special2 - 15 frames)
        private const double Sp2ChaseUpVelocity = -1140;     // Vận tốc nhảy đuổi theo đối thủ
        private const double Sp2ExtraRiseDistance = 42;      // Đoạn bay vọt lên cao hơn đối thủ một xíu sau khi ngang độ cao (pixel)
        private const double Sp2ExtraRiseSpeed = -270;       // Vận tốc bay thêm đoạn ngắn trên đỉnh
        private const double Sp2AirHoverDuration = 0.2;      // Thời gian đứng lơ lửng trên không sau khi hết 15 frame (giây)

        // [Phát thêm] Thông số chiêu liên hoàn S + I của Sasuke (Special2 - 23 frames)
        private const double SasukeSp2HitPauseDuration = 0.10; // Thời gian ngắt giữa mỗi nhịp mất máu trên không (0.1s)
        private const double SasukeSp2EndAirDelay = 0.20;      // Thời gian Sasuke đợi trên không sau khi đạp đối thủ xuống (0.2s)

        // [Phát thêm] Thông số chiêu cuối Rasengan của Naruto
        private const int NarutoRasenganStartFrame = 16;
        private const int NarutoRasenganTeleportFrame = 37;

        // [Phát thêm] Thông số chiêu biến thân W + I (Vĩ Thú Ngọc) của Naruto
        private const string TransformOrbPrefix = "Naruto/bienthan/narutohieuungdacbiet";
        private const double TransformOrbSpeed = 750;            // Tốc độ bay xéo của quả cầu sau khi ném
        private const double TransformOrbChargeStartSize = 55;   // Kích thước khởi điểm khi mới xuất hiện ở frame 4
        private const double TransformOrbFlightSize = 200;       // Kích thước khi gồng phình to đầy đủ ở hết frame 9
        private const double TransformOrbChargeDuration = 0.72;  // Thời gian gồng từ từ qua frame 4 -> 9 tới ngưỡng to nhất (giây)
        private const double TransformOrbHoldDuration = 0.75;    // Thời gian dừng lại sau khi gồng xong ở frame 9 trước khi ném (giây)
        private const double TransformOrbMaxExplosionSize = 560; // Kích thước cực đại khi vụ nổ phác tác
        private const double TransformOrbExpandDuration = 0.65;  // Thời gian vụ nổ cuốn mục tiêu / lan rộng (giây)
        private const double TransformOrbHandGap = 26;           // Khoảng hở phía trên bàn tay Chakra để quả cầu cao thoáng, không dính tay
        private const int TransformOrbDirectTotalDamage = 70;   // Sát thương trọn vẹn khi trúng ngay người từ đầu
        private const int TransformOrbSplashDamage = 25;         // Sát thương ít hơn khi dính rìa vụ nổ lúc phác tác

        private const string ShurikenPrefix = "Assets/effect/khiNhanVatPhongPhiTieu/sskanhphitieu";

        private readonly FighterConfig _cfg;
        private Key _left, _right, _up = Key.W, _jump, _attack, _block, _throw, _ult, _dash, _teleport;
        // [Phát thêm] Phím phụ hỗ trợ cụm phím số bên phải (Numpad 1-6) cho Player 2
        private Key _jumpAlt = Key.None, _attackAlt = Key.None, _throwAlt = Key.None, _ultAlt = Key.None, _dashAlt = Key.None, _teleportAlt = Key.None;
        private readonly ScaleTransform _flip = new(1, 1);
        private readonly ScaleTransform _miniScale = new(1, 1);
        private readonly RotateTransform _spinRotate = new(0);

        private double _vy, _timer, _stateHoldTimer;
        private double _attackCooldownTimer;       // [Phát thêm] Bộ đếm hồi chiêu sau khi đánh hết chuỗi combo
        private int _attackComboStage;             // [Phát thêm] Đợt đánh hiện tại trong chuỗi combo (0..3)
        private double _attackComboResetTimer;     // [Phát thêm] Bộ đếm 0.25s giữ chuỗi combo; hết giờ sẽ quay về đợt 1
        private bool _queuedNextAttackStage;       // [Phát thêm] Đánh dấu đã bấm J nối tiếp đợt kế trong lúc đang ra đòn
        private int _lastAttackSteppedFrame = -1;  // [Phát thêm] Ghi nhớ frame đánh vừa nhúc nhích
        private double _dashedDistance, _dashCooldownTimer, _ultDashedDistance;
        private bool _ultHasTeleported;            // [Phát thêm] Đánh dấu Rasengan của Naruto đã tốc biến ở frame 38 chưa
        private double _teleportCooldownTimer;     // [Phát thêm] Bộ đếm hồi chiêu tốc biến
        private bool _isTeleportAnim;              // [Phát thêm] Đánh dấu đang chạy animation đứng dịch chuyển sau khi tốc biến
        private double _throwCooldownTimer;        // [Phát thêm] Bộ đếm hồi sau 2 lần ném phi tiêu liên tiếp
        private double _throwComboResetTimer;      // [Phát thêm] Bộ đếm đặt lại chuỗi ném nếu chỉ ném 1 lần rồi nghỉ
        private int _consecutiveThrows;            // [Phát thêm] Đếm số lần đã ném phi tiêu liên tiếp
        private double _special1CooldownTimer;    // [Phát thêm] Bộ đếm hồi Chiêu đặc biệt 1
        private double _special2CooldownTimer;    // [Phát thêm] Bộ đếm hồi Chiêu đặc biệt 2
        private double _ultCooldownTimer;          // [Phát thêm] Bộ đếm hồi chiêu cuối
        private double _transformCooldownTimer;    // [Phát thêm] Bộ đếm hồi chiêu biến thân W + I
        private double _guardRegenTimer;           // [Phát thêm] Bộ đếm thời gian trễ trước khi hồi thanh chống đỡ
        private double _guardVisibleTimer;         // [Phát thêm] Bộ đếm thời gian hiển thị thanh chống đỡ
        private double _hurtDuration = 0.3;
        private double _knockbackVelocity;         // [Phát thêm] Vận tốc đẩy lùi hiện tại
        private double _pendingKnockbackVelocity;  // [Phát thêm] Vận tốc đẩy lùi chờ kích hoạt cuối chiêu
        private double _knockbackDelayTimer;       // [Phát thêm] Thời gian giữ đối phương đứng chịu đòn trước khi bật lùi
        private bool _pendingKnockdownAfterDelay;  // [Phát thêm] Chờ hết chiêu cuối mới chuyển sang trạng thái ngã
        private bool _isAirHurt;                   // [Phát thêm] Đánh dấu đang bay trên không ở tư thế bị đánh (không nằm)
        private double _airHurtHoldTimer;          // [Phát thêm] Bộ đếm thời gian dừng lơ lửng tại đỉnh quỹ đạo
        private bool _hasHeldAtApex;               // [Phát thêm] Đánh dấu đã dừng tại đỉnh quỹ đạo trong lượt bay hiện tại
        private double _airSuspendTimer;           // [Phát thêm] Bộ đếm giữ 2 nhân vật đứng trên không khi trúng nhảy đánh (0.25s)
        private bool _slamDustOnLand;              // [Phát thêm] Đánh dấu bung bụi khi chạm đất sau đòn đập từ trên không

        // Trạng thái khóa input sau cửa sổ phản ứng (và khóa O/6 ngay lập tức) khi đối thủ dùng chiêu lớn.
        private bool _wasOpponentInMajorSkill;
        private double _opponentSkillReactionTimer;
        private bool _lockedByOpponentMajorSkill;
        private bool _teleportLockedByOpponentSkill;
        private bool _updatedLockThisTick;

        // [Phát thêm] Biến điều khiển chiêu S + J (Triệu hồi cóc 18 frame) của Naruto
        private bool _isToadSummonSJ;              // Đang chạy chiêu S + J (triệu hồi cóc)
        private int _toadPhase;                    // 1: f1..8 triệu hồi + effect; 2: f9..11 cóc ném xiên tới khi chạm đất; 3: f12 khói bùng; 4: f13..18 khói tan & Naruto hiện lại
        private double _toadJumpTraveled;          // Quãng đường cóc đã đi ngang ở pha 2
        private bool _toadHitEnemy;                // Đã đánh trúng địch trong pha cóc nhảy chưa
        private bool _toadEffectSpawned;           // Đã sinh hiệu ứng triệu hồi ở pha 1 chưa

        // [Phát thêm] Biến điều khiển chiêu S + U (Hỏa Độn giữ lửa trước mặt) của Sasuke
        private bool _isSasukeFireBreath;          // Đang thi triển Hỏa Độn S + U của Sasuke
        private bool _sasukeFireStarted;           // Đã qua frame lấy hơi (1..11) và bắt đầu phun lửa (loop 12..20)
        private double _sasukeFireTimer;           // Thời gian đã phun lửa (tối đa 2.8s)
        private double _sasukeFireTickTimer;       // Bộ đếm nhịp gây sát thương đốt
        private double _sasukeFireSpawnTick;       // Bộ đếm sinh lớp hiệu ứng ngọn lửa trước mặt
        private int _sasukeFireFrame;              // Frame hiện tại của ngọn lửa (0..N-1)
        private int _sasukeFireBurnTicks;          // Số nhịp đã đốt trúng đối thủ (tối đa 5 nhịp trước đòn kết thúc)
        private bool _sasukeFireHasHitTarget;      // Đánh dấu đối thủ đã từng dính lửa trong chiêu
        private DustEffect? _sasukeFireEffect;

        // [Phát thêm] Biến điều khiển chuỗi chiêu liên hoàn S + I của Naruto (Special2 - 15 frames) & khóa mục tiêu
        private bool _isComboLocked;               // Khóa không cho nhân vật bị trúng chiêu chạy thoát giữa combo
        private double _comboLockTimer;            // Thời gian bảo vệ tự mở khóa tránh kẹt trạng thái
        private int _sp2Phase;                     // 0: mặc định, 1..5: các giai đoạn combo Naruto
        private double _sp2ExtraRisen;             // Quãng đường đã bay thêm trên đỉnh ở phase 4
        private int _sp2DealtDamage;               // Tổng sát thương đã gây ra trong các nhịp trước cú đạp cuối
        private bool _sp2HasLaunched;              // Đã đá đối thủ bay lên ở phase 2 chưa
        private bool _sp2HasSlammed;               // Đã tung cú đạp kết thúc ở phase 5 chưa
        private bool _sp2HoveringAfterClip;        // Đánh dấu đã chạy hết 15 frame và đang đứng chờ trên không
        private double _sp2AirHoverTimer;          // Bộ đếm thời gian đứng trên không trước khi rơi xuống

        // [Phát thêm] Biến điều khiển chuỗi chiêu liên hoàn S + I của Sasuke (Special2 - 23 frames)
        private int _sasukeSp2Phase;               // 0: không dùng, 1: f1-5 đá hất, 2: f6 tốc biến lên không, 3: f7-11 đánh 1, 4: f12-15 đánh 2, 5: f16-18 đánh 3, 6: rơi 1 nửa & f6 tốc biến sau lưng, 7: f19-23 đập xuống & đợi 0.2s rơi
        private int _sasukeSp2SubStep;             // Bước con trong các pha tốc biến frame 6 (vị trí cũ -> vị trí mới)
        private double _sasukeSp2Timer;            // Bộ đếm thời gian chuyển bước tốc biến / đợi 0.2s trước khi rơi
        private double _sasukeSp2HitPauseTimer;    // Bộ đếm ngắt 0.1s sau mỗi nhịp gây sát thương trên không
        private double _sasukeSp2HalfwayFeetY;     // Tọa độ Y giữa quãng rơi để Sasuke tốc biến ra sau lưng
        private bool _sasukeSp2HasSlammed;         // Đã tung cú đập kết thúc ở frame 20 chưa
        private bool _sasukeSp2HoverAfterClip;     // Đã chạy xong frame 23 và đang đợi 0.2s trên không

        // [Phát thêm] Biến điều khiển chiêu biến thân W + I & quả cầu Vĩ Thú Ngọc
        private int _transformStage;               // 0: frame 1->3, 1: frame 4->9 gồng phình cầu + f16..18, 2: dừng tại frame 9, 3: frame 10->15 + f19..24 ném cầu
        private double _transformChargeTimer;      // Bộ đếm thời gian gồng phình to (frame 4->9) & thời gian dừng trước khi ném
        private int _transformOrbPhase;            // 0: tắt, 1: gồng trên tay ở trên đầu, 2: bay xéo về địch, 3: vụ nổ phác tác phóng đại
        private double _transformOrbX;
        private double _transformOrbY;
        private double _transformOrbVx;
        private double _transformOrbVy;
        private double _transformOrbSize;
        private double _transformOrbTraveled;
        private double _transformOrbMaxDist;
        private double _transformOrbExpandTimer;
        private double _transformOrbAnimTimer;
        private int _transformOrbSpawnTick;
        private int _transformOrbFrame;

        private bool _transformOrbFacingRight;
        private bool _transformOrbDirectHit;       // True nếu trúng ngay người từ lúc đang bay (bị cuốn vào tâm vụ nổ)
        private bool _transformOrbHasDealtDamage;  // Đánh dấu đã gây sát thương rìa vụ nổ (trường hợp không trúng trực tiếp)
        private bool _transformWasDown;
        private DustEffect? _transformOrbEffect;

        private int _frame;
        private int _lastHitFrame = -1;
        private bool _attackWasDown, _jumpWasDown, _throwWasDown, _ultWasDown, _dashWasDown, _teleportWasDown, _blockWasDownForReverse;
        private bool _hasSpawnedSkillObj, _skillHasHit;
        private string _currentFile = "";
        private double _currentOffsetY;            // [Phát thêm] Độ bù chiều cao riêng của frame đang hiển thị

        public Image Sprite { get; }
        public Border NameTag { get; }
        private readonly TextBlock _nameTagText;
        private string _displayName = "";

        public string DisplayName
        {
            get => _displayName;
            set
            {
                _displayName = value ?? "";
                _nameTagText.Text = _displayName;
                NameTag.Visibility = string.IsNullOrWhiteSpace(_displayName)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }
        public FighterState State { get; private set; } = FighterState.Idle;
        public bool FacingRight { get; private set; }
        public int Hp { get; private set; } = 300;
        public double MaxChakra { get; } = 200;
        public double Chakra { get; private set; } = 200;
        public bool IsDead => Hp <= 0;

        public double StageWidth { get; set; } = 1024;
        public double GroundY { get; set; } = 565;
        public IReadOnlyList<Rect> Platforms { get; set; } = Array.Empty<Rect>();
        public event Action<Projectile>? OnSpawnProjectile;
        public event Action? OnNotEnoughChakra;
        // [Âm thanh] Các sự kiện để GameWindow phát tiếng
        public event Action<FighterState, FighterState>? OnStateChanged;   // (trạng thái cũ, trạng thái mới)
        public event Action<int, bool, bool>? OnDamaged;                   // (máu bị trừ, là chiêu cuối, là đòn nhẹ)
        public event Action<bool>? OnBlockedHit;                           // (đỡ được đòn, true nếu vỡ thế thủ)
        public event Action? OnTeleport;                                   // tốc biến
        public event Action<string>? OnSound;                              // [Âm thanh] tiếng phát đúng nhịp hoạt ảnh (tên file, không đuôi)
        private int _swingCuedStage = -1;                                  // [Âm thanh] đòn combo nào đã phát tiếng vung
        private void Cue(string sound) => OnSound?.Invoke(sound);          // [Âm thanh]

        public event Action<DustEffect>? OnSpawnEffect;
        public Fighter? Opponent { get; set; }
        public double MaxGuard { get; } = MaxGuardValue;
        public double Guard { get; private set; } = MaxGuardValue;
        // [Phát thêm] Chỉ hiện thanh chống đỡ khi đỡ mà bị đánh trúng hoặc trong lúc thanh đang hồi phục
        public bool ShowGuardBar => _guardVisibleTimer > 0 || Guard < MaxGuard;
        // [MỚI] Trạng thái Rượt Bắt 15s (Tăng tốc cho người ăn mì, Khóa chiêu cho đối thủ)
        public double SpeedBoostTimer { get; private set; }
        public double AttackLockTimer { get; private set; }
        // [MỚI] Trạng thái của 5 chế độ Chaos Modifiers

        public bool IsHoldingHotBomb { get; set; }
        public bool IsFireRingActive { get; set; }
        public bool IsTimeStopped { get; set; }
        public bool IsSuddenDeath { get; set; }
        public bool IsMiniMode { get; set; }
        public double ReverseControlsTimer { get; private set; }
        public bool IsControlsReversed => ReverseControlsTimer > 0;

        public void ApplyReverseControls(double durationSeconds)
        {
            ReverseControlsTimer = Math.Max(ReverseControlsTimer, durationSeconds);
        }

        public void SetFacingDirection(bool facingRight) => FacingRight = facingRight;

        public void PullVertically(double deltaY)
        {
            if (IsDead || FeetY >= GroundY && deltaY > 0) return;
            Y = Math.Clamp(Y + deltaY, 20.0, GroundY - Height + _cfg.FootPadding);
            if (FeetY < GroundY && (State == FighterState.Idle || State == FighterState.Run))
                SetState(FighterState.Jump);
        }
        public Func<IReadOnlyList<(double X, double Y, bool FacingRight)>>? GetCloneTransforms { get; set; }
        public Fighter? PuppetMaster { get; set; }

        // [MỚI] Trạng thái Phép Thế Thân Khúc Gỗ (Prop Hunt)
        public bool IsPropHiding { get; private set; }
        public event Action<Fighter>? OnPropAmbushTriggered;

        public void SetPropHiding(bool hiding)
        {
            IsPropHiding = hiding;
            if (hiding)
            {
                Sprite.Visibility = Visibility.Hidden;
                NameTag.Visibility = Visibility.Collapsed;
            }
            else
            {
                Sprite.Visibility = Visibility.Visible;
                NameTag.Visibility = string.IsNullOrWhiteSpace(_displayName)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }
        public event Action<int>? OnTimeStopDamageAccumulated;
        public void PushHorizontally(double deltaX) => X = ClampStageX(X + deltaX);

        public void LaunchUpwardFromExplosion()
        {
            if (IsDead) return;
            _vy = -520;
            SetState(FighterState.Jump);
        }
        private double _speedTrailTimer;
        protected void UpdateStatusEffects(double dt)
        {
            if (SpeedBoostTimer > 0)
            {
                SpeedBoostTimer = Math.Max(0, SpeedBoostTimer - dt);
                _speedTrailTimer += dt;
            }

            if (AttackLockTimer > 0)
            {
                AttackLockTimer = Math.Max(0, AttackLockTimer - dt);
            }

            if (ReverseControlsTimer > 0)
            {
                ReverseControlsTimer = Math.Max(0, ReverseControlsTimer - dt);
            }

            if (_nameTagText != null)
            {
                if (HasSpeedBoost)
                {
                    _nameTagText.Text = $"⚡ {DisplayName} ({Math.Ceiling(SpeedBoostTimer)}s)";
                    _nameTagText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xEA, 0x70));
                    NameTag.BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07));
                }
                else if (IsControlsReversed)
                {
                    _nameTagText.Text = $"❓ {DisplayName} ({Math.Ceiling(ReverseControlsTimer)}s)";
                    _nameTagText.Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0x40, 0xFB));
                    NameTag.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD5, 0x00, 0xF9));
                }
                else if (IsAttackLocked)
                {
                    _nameTagText.Text = $"🔒 {DisplayName} ({Math.Ceiling(AttackLockTimer)}s)";
                    _nameTagText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x6B));
                    NameTag.BorderBrush = new SolidColorBrush(Color.FromRgb(0xEF, 0x53, 0x50));
                }
                else if (_nameTagText.Text != DisplayName)
                {
                    _nameTagText.Text = DisplayName;
                    _nameTagText.Foreground = Brushes.White;
                    NameTag.BorderBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0xC8, 0x9B, 0x62));
                }
            }
        }
        public bool HasSpeedBoost => SpeedBoostTimer > 0;
        public bool IsAttackLocked => AttackLockTimer > 0;

        public double CurrentSpeedMultiplier
        {
            get
            {
                double mult = 1.0;
                if (HasSpeedBoost) mult *= 1.35;
                if (IsMiniMode) mult *= 1.40;      // Tí hon chạy nhanh hơn 40%
                return mult;
            }
        }

        public void ApplySpeedBoost(double durationSeconds)
        {
            SpeedBoostTimer = Math.Max(SpeedBoostTimer, durationSeconds);
            AttackLockTimer = 0; // Đảm bảo người ăn mì không bị khóa chiêu
        }

        public void ApplyAttackLock(double durationSeconds)
        {
            AttackLockTimer = Math.Max(AttackLockTimer, durationSeconds);
            SpeedBoostTimer = 0;
        }
        // [Phát thêm] Bàn phím bị khóa sau 0.3s khi đối phương dùng I, S + U, W + I (nhưng vẫn giữ nguyên trạng thái thủ nếu đã kịp thủ)
        public bool IsKeyboardLocked => _lockedByOpponentMajorSkill;

        // [Phát thêm] Kiểm tra nhân vật có đang thi triển chiêu I, S + U hoặc W + I hay không
        internal bool IsPerformingMajorSkill =>
            !IsDead && (
                State == FighterState.Ultimate ||
                State == FighterState.Special1 ||
                State == FighterState.BeastBeam ||
                State == FighterState.Transform ||
                _transformOrbPhase > 0
            );

        private bool IsNarutoRasengan =>
            _cfg.Ultimate.Count >= 38 &&
            _cfg.Ultimate.Prefix.StartsWith("Naruto/", StringComparison.OrdinalIgnoreCase);

        // [Phát thêm] Nhận diện bộ 18 frame triệu hồi cóc của Naruto cho chiêu S + J
        private bool IsNarutoToadSummonClip =>
            _cfg.Special1.Count >= 18 &&
            _cfg.Special1.Prefix.StartsWith("Naruto/", StringComparison.OrdinalIgnoreCase);

        private double MiniScaleFactor => IsMiniMode ? 0.42 : 1.0;
        private double BodyW => Width * _cfg.BodyWidthRatio * MiniScaleFactor;
        private double BodyOffsetX => (Width - BodyW) / 2;
        private double BodyX => X + BodyOffsetX;
        private double BodyTop => FeetY - (_cfg.BodyHeight * MiniScaleFactor);
        private double FeetY => Y + Height - _cfg.FootPadding;
        private double BodyH => Math.Max(12, FeetY - BodyTop);
        public Rect Bounds => new(BodyX, BodyTop, BodyW, BodyH);

        // [Phát thêm] Tầm đánh gần sát thân để chỉ gây sát thương khi cú đấm thực sự chạm vào người đối thủ
        private double CloseAttackReach => Math.Max(8.0, Math.Min(_cfg.AttackReach, 14.0));
        private Rect AttackBox => FacingRight
            ? new Rect(BodyX + BodyW - 2, BodyTop + 6, CloseAttackReach, Math.Max(16, BodyH - 12))
            : new Rect(BodyX - CloseAttackReach + 2, BodyTop + 6, CloseAttackReach, Math.Max(16, BodyH - 12));

        // [Phát thêm] Nới nhẹ tầm SkillBox để đòn Rasengan sau khi tốc biến chạm mục tiêu ổn định hơn
        private Rect SkillBox => FacingRight
            ? new Rect(BodyX + BodyW - 12, BodyTop - 14, Math.Max(_cfg.UltimateReach, BodyW + 36), BodyH + 24)
            : new Rect(BodyX - Math.Max(_cfg.UltimateReach, BodyW + 36) + 12, BodyTop - 14, Math.Max(_cfg.UltimateReach, BodyW + 36), BodyH + 24);
        private Rect ChidoriHitBox
        {
            get
            {
                double reach = Math.Clamp(_cfg.UltimateReach, 10.0, 26.0);
                return FacingRight
                    ? new Rect(BodyX + BodyW - 2, BodyTop + 4, reach, Math.Max(18, BodyH - 8))
                    : new Rect(BodyX - reach + 2, BodyTop + 4, reach, Math.Max(18, BodyH - 8));
            }
        }

        protected Fighter(double x, FighterConfig cfg,
                          Key left, Key right, Key jump, Key attack, Key block, Key throwSkill, Key ult, Key dash, Key teleport = Key.None)
            : base(x, cfg.GroundBottom - cfg.Height + cfg.FootPadding, cfg.Width, cfg.Height, 260)
        {
            _cfg = cfg;
            _left = left; _right = right; _jump = jump; _attack = attack;
            _block = block; _throw = throwSkill; _ult = ult; _dash = dash; _teleport = teleport;

            FacingRight = cfg.StartFacingRight;
            GroundY = cfg.GroundBottom;

            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(_spinRotate);
            transformGroup.Children.Add(_flip);
            transformGroup.Children.Add(_miniScale);

            Sprite = new Image
            {
                Width = Width,
                Height = Height,
                RenderTransform = transformGroup,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            RenderOptions.SetBitmapScalingMode(Sprite, BitmapScalingMode.NearestNeighbor);
            Panel.SetZIndex(Sprite, 1);
            _nameTagText = new TextBlock
            {
                Foreground = Brushes.White,
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            };

            NameTag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xA8, 0x10, 0x0E, 0x12)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0xC8, 0x9B, 0x62)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(6, 1, 6, 1),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = _nameTagText
            };
            Panel.SetZIndex(NameTag, 6);
            SetClipImage(_cfg.Idle, 0);
            Draw();
        }

        public void AssignPlayer(int playerIndex, double spawnX)
        {
            if (playerIndex == 1)
            {
                _left = Key.A; _right = Key.D; _up = Key.W; _jump = Key.K; _attack = Key.J;
                _block = Key.S; _throw = Key.U; _ult = Key.I; _dash = Key.L; _teleport = Key.O;
                _jumpAlt = _attackAlt = _throwAlt = _ultAlt = _dashAlt = _teleportAlt = Key.None;
            }
            else
            {
                // [Phát thêm] Hỗ trợ cả dãy số trên (D1-D6) lẫn cụm phím số bên phải (NumPad1-NumPad6)
                _left = Key.Left; _right = Key.Right; _up = Key.Up; _block = Key.Down;
                _jump = Key.D2; _jumpAlt = Key.NumPad2;
                _attack = Key.D1; _attackAlt = Key.NumPad1;
                _throw = Key.D4; _throwAlt = Key.NumPad4;
                _ult = Key.D5; _ultAlt = Key.NumPad5;
                _dash = Key.D3; _dashAlt = Key.NumPad3;
                _teleport = Key.D6; _teleportAlt = Key.NumPad6;
            }

            X = spawnX;
            FacingRight = playerIndex == 1;
            NameTag.BorderBrush = playerIndex == 1
            ? new SolidColorBrush(Color.FromRgb(0x64, 0xB5, 0xF6))
            : new SolidColorBrush(Color.FromRgb(0xEF, 0x53, 0x50));
            Draw();
        }

        private static bool IsActionDown(Key primary, Key secondary = Key.None) =>
            InputManager.IsKeyDown(primary) || (secondary != Key.None && InputManager.IsKeyDown(secondary));

        // [Phát thêm] Đồng bộ bộ đếm 0.3s khóa bàn phím & khóa O/6 ngay lập tức cho các lớp con ghi đè UpdateLogic
        internal void SyncOpponentSkillInputLock(double dt)
        {
            UpdateOpponentSkillInputLock(dt);
            _updatedLockThisTick = true;
        }

        private void UpdateOpponentSkillInputLock(double dt)
        {
            if (IsDead || Opponent == null || Opponent.IsDead)
            {
                _wasOpponentInMajorSkill = false;
                _opponentSkillReactionTimer = 0;
                _lockedByOpponentMajorSkill = false;
                _teleportLockedByOpponentSkill = false;
                return;
            }

            bool oppInMajorSkill = Opponent.IsPerformingMajorSkill;

            if (oppInMajorSkill)
            {
                // Khóa phím tốc biến O/6 ngay từ khoảnh khắc đối phương tung chiêu I, S + U hoặc W + I
                _teleportLockedByOpponentSkill = true;

                double dist = Math.Abs((BodyX + BodyW / 2) - (Opponent.BodyX + Opponent.BodyW / 2));
                bool inDangerRange = dist <= 320 || State == FighterState.Hurt || State == FighterState.Knockdown || _isComboLocked;

                if (!_wasOpponentInMajorSkill)
                {
                    // Mở cửa sổ phản ứng cho đối thủ kịp đỡ hoặc né thường.
                    _wasOpponentInMajorSkill = true;
                    _opponentSkillReactionTimer = OpponentSkillReactionWindow;
                    _lockedByOpponentMajorSkill = false;
                }
                else if (!inDangerRange)
                {
                    _lockedByOpponentMajorSkill = false;
                }
                else if (!_lockedByOpponentMajorSkill)
                {
                    _opponentSkillReactionTimer -= dt;
                    if (_opponentSkillReactionTimer <= 0)
                    {
                        _opponentSkillReactionTimer = 0;
                        _lockedByOpponentMajorSkill = true;
                    }
                }
            }
            else
            {
                _wasOpponentInMajorSkill = false;
                _opponentSkillReactionTimer = 0;

                if (_lockedByOpponentMajorSkill || _teleportLockedByOpponentSkill)
                {
                    // Kết thúc chiêu: chỉ mở lại phím sau khi nhân vật đã nằm xuống (Knockdown) và đứng dậy (GetUp) xong
                    bool stillRecovering = State == FighterState.Hurt
                                        || State == FighterState.Knockdown
                                        || State == FighterState.GetUp
                                        || _isComboLocked
                                        || _knockbackDelayTimer > 0;
                    if (!stillRecovering)
                    {
                        _lockedByOpponentMajorSkill = false;
                        _teleportLockedByOpponentSkill = false;
                    }
                }
            }
        }
        internal void TickPassiveTimers(double dt)
        {
            if (Chakra < MaxChakra && ChakraRegenPerSec > 0)
                Chakra = Math.Min(MaxChakra, Chakra + ChakraRegenPerSec * dt);

            if (_guardRegenTimer > 0)
                _guardRegenTimer = Math.Max(0, _guardRegenTimer - dt);
            else if (State != FighterState.Block && Guard < MaxGuard && GuardRegenPerSec > 0)
                Guard = Math.Min(MaxGuard, Guard + GuardRegenPerSec * dt);

            if (_guardVisibleTimer > 0) _guardVisibleTimer = Math.Max(0, _guardVisibleTimer - dt);
            if (_attackCooldownTimer > 0) _attackCooldownTimer = Math.Max(0, _attackCooldownTimer - dt);
            if (_dashCooldownTimer > 0) _dashCooldownTimer = Math.Max(0, _dashCooldownTimer - dt);
            if (_teleportCooldownTimer > 0) _teleportCooldownTimer = Math.Max(0, _teleportCooldownTimer - dt);
            if (_throwCooldownTimer > 0) _throwCooldownTimer = Math.Max(0, _throwCooldownTimer - dt);
            if (_special1CooldownTimer > 0) _special1CooldownTimer = Math.Max(0, _special1CooldownTimer - dt);
            if (_special2CooldownTimer > 0) _special2CooldownTimer = Math.Max(0, _special2CooldownTimer - dt);
            if (_ultCooldownTimer > 0) _ultCooldownTimer = Math.Max(0, _ultCooldownTimer - dt);
            if (_transformCooldownTimer > 0) _transformCooldownTimer = Math.Max(0, _transformCooldownTimer - dt);
        }
        public virtual void UpdateLogic(double dt)
        {
            if (IsTimeStopped && !IsDead)
            {
                Draw();
                return;
            }

            if (!_updatedLockThisTick)
                UpdateOpponentSkillInputLock(dt);
            _updatedLockThisTick = false;
            UpdateStatusEffects(dt);
            if (State == FighterState.BeastBeam)
                return;

            // [Phát thêm] Nhường quyền điều khiển hoàn toàn cho SasukeTransformSkill khi W + I đang chạy
            if (State == FighterState.Transform && !_cfg.Transform.HasFrames)
            {
                if (_transformCooldownTimer > 0)
                    _transformCooldownTimer = Math.Max(0, _transformCooldownTimer - dt);
                Draw();
                return;
            }

            if (State == FighterState.Dead)
            {
                // Vẫn cho phép vụ nổ đang phác tác hoàn tất hiệu ứng ngay cả khi mục tiêu vừa hết máu
                UpdateTransformOrb(dt);
                UpdateDead(dt);
                Draw();
                return;
            }

            // [Phát thêm] Cập nhật quả cầu Vĩ Thú Ngọc (gồng frame 4->9 -> chờ -> ném xéo xuống)
            UpdateTransformOrb(dt);

            // [Phát thêm] Kiểm tra trạng thái bị khóa cứng trong combo S + I hoặc tâm vụ nổ của đối thủ
            if (_isComboLocked)
            {
                _comboLockTimer -= dt;
                bool lockedBySp2 = Opponent != null && !Opponent.IsDead && Opponent.State == FighterState.Special2;
                bool lockedByOrb = Opponent != null && Opponent._transformOrbPhase == 3 && Opponent._transformOrbDirectHit;
                bool lockedBySasukeTrans = Opponent != null && !Opponent.IsDead && Opponent.State == FighterState.Transform;
                if (_comboLockTimer <= 0 || (!lockedBySp2 && !lockedByOrb && !lockedBySasukeTrans))
                {
                    _isComboLocked = false;
                    _comboLockTimer = 0;
                }
            }

            // [Phát thêm] Cập nhật vật lý đẩy lùi và nhịp chờ cuối chiêu
            UpdateKnockback(dt);

            // [Phát thêm] Giảm thời gian giữ đứng trên không khi giao tranh bằng nhảy đánh
            if (_airSuspendTimer > 0)
                _airSuspendTimer = Math.Max(0, _airSuspendTimer - dt);

            TickPassiveTimers(dt);

            // [Phát thêm] Đếm ngược giữ chuỗi combo đánh thường; quá thời gian không bấm J tiếp sẽ quay lại đấm ban đầu
            if (State != FighterState.Attack && _attackComboStage > 0)
            {
                _attackComboResetTimer -= dt;
                if (_attackComboResetTimer <= 0)
                {
                    _attackComboStage = 0;
                    _attackComboResetTimer = 0;
                }
            }

            // [Phát thêm] Đặt lại chuỗi ném phi tiêu nếu chỉ ném 1 lần rồi nghỉ quá 0.5s
            if (State != FighterState.Throw && State != FighterState.JumpThrow && _consecutiveThrows > 0 && _throwCooldownTimer <= 0)
            {
                _throwComboResetTimer -= dt;
                if (_throwComboResetTimer <= 0) _consecutiveThrows = 0;
            }

            bool attackDown = IsActionDown(_attack, _attackAlt);
            bool attackPressed = attackDown && !_attackWasDown;
            _attackWasDown = attackDown;

            bool jumpDown = IsActionDown(_jump, _jumpAlt);
            bool jumpPressed = jumpDown && !_jumpWasDown;
            _jumpWasDown = jumpDown;

            bool throwDown = IsActionDown(_throw, _throwAlt);
            bool throwPressed = throwDown && !_throwWasDown;
            _throwWasDown = throwDown;

            bool ultDown = IsActionDown(_ult, _ultAlt);
            bool ultPressed = ultDown && !_ultWasDown;
            _ultWasDown = ultDown;

            bool upDown = InputManager.IsKeyDown(_up);
            bool transformDown = upDown && ultDown;
            bool transformPressed = transformDown && !_transformWasDown;
            _transformWasDown = transformDown;

            bool dashDown = IsActionDown(_dash, _dashAlt);
            bool dashPressed = dashDown && !_dashWasDown;
            _dashWasDown = dashDown;

            bool teleportDown = IsActionDown(_teleport, _teleportAlt);
            bool teleportPressed = teleportDown && !_teleportWasDown;
            _teleportWasDown = teleportDown;

            bool blockDown = InputManager.IsKeyDown(_block);
            int dir = (InputManager.IsKeyDown(_right) ? 1 : 0) - (InputManager.IsKeyDown(_left) ? 1 : 0);
            if (IsControlsReversed && (PuppetMaster == null || PuppetMaster.IsDead))
            {
                dir = -dir;
                bool rawBlockDown = blockDown;
                blockDown = jumpDown;
                jumpPressed = rawBlockDown && !_blockWasDownForReverse;
            }
            _blockWasDownForReverse = InputManager.IsKeyDown(_block);
            // [WOW 6] Bị Rối Bóng Đồng Bộ: bị vô hiệu hóa phím riêng và di chuyển/nhảy y hệt người điều khiển
            if (PuppetMaster != null && !PuppetMaster.IsDead)
            {
                dir = (InputManager.IsKeyDown(PuppetMaster._right) ? 1 : 0) - (InputManager.IsKeyDown(PuppetMaster._left) ? 1 : 0);
                jumpPressed = IsActionDown(PuppetMaster._jump, PuppetMaster._jumpAlt) && !_jumpWasDown;
                _jumpWasDown = IsActionDown(PuppetMaster._jump, PuppetMaster._jumpAlt);
                attackPressed = throwPressed = ultPressed = transformPressed = dashPressed = teleportPressed = false;
                blockDown = false;
            }
            // [Phát thêm] Khóa phím tốc biến O/6 ngay khi đối phương tung I, S + U, W + I
            if (_teleportLockedByOpponentSkill)
            {
                teleportPressed = false;
            }

            // Sau cửa sổ phản ứng, khóa input (nhưng vẫn giữ Block nếu nhân vật đã kịp vào thế thủ).
            if (_isComboLocked || _lockedByOpponentMajorSkill)
            {
                attackPressed = jumpPressed = throwPressed = ultPressed = transformPressed = dashPressed = teleportPressed = false;
                blockDown = !_isComboLocked && _lockedByOpponentMajorSkill && State == FighterState.Block && Guard > 0;
                dir = 0;
            }
            if (IsAttackLocked)
            {
                attackPressed = throwPressed = ultPressed = transformPressed = false;
            }
            // [MỚI] Khi đang ẩn thân trong Khúc Gỗ: chỉ được đi bộ, nhảy giả vờ, hoặc bấm Đánh thường để Đánh Lén!

            // [Phát thêm] Kích hoạt Tốc biến (O/6) khi đứng, chạy, nhảy HOẶC đang tung Chiêu cuối (I/5)
            bool isUltTeleport = State == FighterState.Ultimate && !_skillHasHit;
            bool canTeleport = State == FighterState.Idle || State == FighterState.Run || State == FighterState.Jump || isUltTeleport;
            if (IsPropHiding)
            {
                if (attackPressed)
                {
                    OnPropAmbushTriggered?.Invoke(this);
                    Draw();
                    return;
                }
                throwPressed = ultPressed = transformPressed = dashPressed = teleportPressed = false;
                blockDown = false;
            }
            if (canTeleport && teleportPressed && _teleportCooldownTimer <= 0 && Opponent != null && !Opponent.IsDead)
            {
                if (TryUseChakra(TeleportChakraCost))
                {
                    _teleportCooldownTimer = TeleportCooldown;
                    PerformTeleport(isUltTeleport);
                    Draw();
                    return;
                }
                else OnNotEnoughChakra?.Invoke();
            }

            // 1. Điều khiển khi đứng / chạy trên mặt đất
            if (State == FighterState.Idle || State == FighterState.Run)
            {
                if (blockDown)
                {
                    if (!TryTriggerBlockCombos(attackPressed, throwPressed, ultPressed) && Guard > 0)
                        SetState(FighterState.Block);
                }
                else if (upDown && ultPressed && _cfg.Transform.HasFrames)
                {
                    if (_transformCooldownTimer <= 0 && _transformOrbPhase == 0)
                    {
                        if (TryUseChakra(TransformChakraCost)) SetState(FighterState.Transform);
                        else OnNotEnoughChakra?.Invoke();
                    }
                }
                else if (!upDown && ultPressed)
                {
                    if (_ultCooldownTimer <= 0)
                    {
                        if (TryUseChakra(UltChakraCost)) SetState(FighterState.Ultimate);
                        else OnNotEnoughChakra?.Invoke();
                    }
                }
                else if (throwPressed)
                {
                    if (_throwCooldownTimer <= 0)
                    {
                        if (TryUseChakra(ThrowChakraCost))
                        {
                            _consecutiveThrows++;
                            SetState(FighterState.Throw);
                        }
                        else OnNotEnoughChakra?.Invoke();
                    }
                }
                // [Phát thêm] Chỉ cho Lướt (Dash) khi đang ở trên mặt đất (không cho lướt trên không)
                else if (dashPressed && _dashCooldownTimer <= 0)
                {
                    if (TryUseChakra(DashChakraCost))
                    {
                        if (dir != 0) FacingRight = dir > 0;
                        _dashCooldownTimer = DashCooldown;
                        SetState(FighterState.Dash);
                    }
                    else OnNotEnoughChakra?.Invoke();
                }
                // [Phát thêm] Bấm J trong thời gian giữ chuỗi sẽ đánh tiếp đợt kế; hết giờ tự quay về đợt 1
                else if (attackPressed && _attackCooldownTimer <= 0)
                {
                    if (_attackComboResetTimer <= 0)
                        _attackComboStage = 0;
                    SetState(FighterState.Attack);
                }
                else if (jumpPressed)
                {
                    if (TryUseChakra(JumpChakraCost))
                    {
                        _vy = JumpPower;
                        SetState(FighterState.Jump);
                        SpawnFootDust();
                    }
                    else OnNotEnoughChakra?.Invoke();
                }
            }
            // 2. Điều khiển khi đang giữ phím Đỡ (S / Down): mở khóa S + J (triệu hồi cóc Naruto), Ngồi đánh & 2 Chiêu đặc biệt
            else if (State == FighterState.Block)
            {
                TryTriggerBlockCombos(attackPressed, throwPressed, ultPressed);
            }
            // 3. Điều khiển trên không: Nhảy đánh, Nhảy ném phi tiêu (đã khóa Lướt trên không)
            else if (State == FighterState.Jump)
            {
                if (attackPressed && _cfg.JumpAttack.HasFrames && _attackCooldownTimer <= 0)
                {
                    SetState(FighterState.JumpAttack);
                }
                else if (throwPressed && _throwCooldownTimer <= 0)
                {
                    if (TryUseChakra(ThrowChakraCost))
                    {
                        _consecutiveThrows++;
                        SetState(_cfg.JumpThrow.HasFrames ? FighterState.JumpThrow : FighterState.Throw);
                    }
                    else OnNotEnoughChakra?.Invoke();
                }
            }
            // 4. Nối combo đánh thường sang đợt tiếp theo (tối đa 4 đợt)
            else if (State == FighterState.Attack && attackPressed && _attackComboStage < 3)
            {
                GetAttackStageRange(_attackComboStage, out int curStart, out _, out _);
                if (_frame > curStart)
                    _queuedNextAttackStage = true;
            }
            // Báo thiếu Chakra khi bấm chiêu trong lúc đang ở trạng thái khác (giữ W + bấm I không bao giờ báo nhầm Chidori)
            else if ((upDown && ultPressed && _cfg.Transform.HasFrames && _transformCooldownTimer <= 0 && Chakra < TransformChakraCost) ||
                     (!upDown && ultPressed && _ultCooldownTimer <= 0 && Chakra < UltChakraCost) ||
                     (throwPressed && _throwCooldownTimer <= 0 && Chakra < ThrowChakraCost))
            {
                OnNotEnoughChakra?.Invoke();
            }

            // Di chuyển ngang khi đứng, chạy, nhảy hoặc đang ra chiêu trên không (tạm khóa khi đang đứng giữ nhịp nhảy đánh)
            bool canMoveX = State == FighterState.Idle || State == FighterState.Run
                         || (State == FighterState.Jump && _airSuspendTimer <= 0)
                         || (State == FighterState.JumpAttack && _airSuspendTimer <= 0)
                         || State == FighterState.JumpThrow;
            double effectiveSpeed = Speed * CurrentSpeedMultiplier * (IsHoldingHotBomb ? 1.2 : 1.0);

            if (canMoveX && dir != 0)
            {
                X = ClampStageX(X + dir * effectiveSpeed * dt);
                if (State != FighterState.JumpAttack && State != FighterState.JumpThrow)
                    FacingRight = dir > 0;
            }

            bool isAirState = State == FighterState.Jump || State == FighterState.JumpAttack
                           || State == FighterState.JumpThrow || State == FighterState.Dash
                           || State == FighterState.Special2
                           || (_isToadSummonSJ && _toadPhase == 2)
                           || State == FighterState.Knockdown || State == FighterState.Dead
                           || (State == FighterState.Hurt && _isAirHurt);
            if (!isAirState && !IsStandingOnSurface())
            {
                _vy = 0;
                SetState(FighterState.Jump);
            }

            switch (State)
            {
                case FighterState.Idle:
                case FighterState.Run: UpdateGround(dir, dt); break;
                case FighterState.Jump: UpdateJump(dt); break;
                case FighterState.Dash: UpdateDash(dt); break;
                case FighterState.Block: UpdateBlock(dt); break;
                case FighterState.Attack: UpdateAttack(dt); break;
                case FighterState.JumpAttack: UpdateAirAction(_cfg.JumpAttack, false, dt); break;
                case FighterState.JumpThrow: UpdateAirAction(_cfg.JumpThrow, true, dt); break;
                case FighterState.CrouchAttack: UpdateNarutoToadSummonOrClip(dt); break;
                case FighterState.Throw: UpdateThrow(dt); break;
                case FighterState.Special1: UpdateSpecial1(dt); break;
                case FighterState.Special2: UpdateSpecial2(dt); break;
                case FighterState.Ultimate: UpdateUltimate(dt); break;
                case FighterState.Transform: UpdateTransform(dt); break;
                case FighterState.Hurt: UpdateHurt(dt); break;
                case FighterState.Knockdown: UpdateKnockdown(dt); break;
                case FighterState.GetUp: UpdateOneShotClip(_cfg.GetUp, dt); break;
            }

            Draw();
        }

        // [Phát thêm] Độ cao cánh tay Chakra nâng cao hẳn lên trên đầu Naruto để không bị nhân vật chồng lên
        private double GetTransformHandOffsetY() => -(BodyH * 1.18);

        // [Phát thêm] Tính tọa độ đỉnh bàn tay Chakra nâng đỡ quả cầu trên đầu Naruto
        private double GetTransformHandPalmY()
        {
            double handBottomY = FeetY + GetTransformHandOffsetY();
            double handHeight = Height * 1.15;
            return handBottomY - handHeight * 0.76;
        }

        // [Phát thêm] Tính tọa độ tâm Y của quả cầu khi gồng: luôn cách đỉnh bàn tay một khoảng thoáng để không dính tay
        private double GetTransformOrbChargeY(double orbSize) =>
            GetTransformHandPalmY() - orbSize * 0.5 - TransformOrbHandGap;

        // [Phát thêm] Chiêu biến thân W + I của Naruto
        private void UpdateTransform(double dt)
        {
            var clip = _cfg.Transform;
            if (!clip.HasFrames) { SetState(FighterState.Idle); return; }

            double dir = FacingRight ? 1 : -1;
            const double handRawOffsetX = 6;
            double handOffsetY = GetTransformHandOffsetY();
            double handCenterX = X + Width / 2 + handRawOffsetX * dir;
            double handTargetY = FeetY + handOffsetY;
            double slowStartupFrameTime = Math.Max(clip.FrameTime, 0.11);

            if (_transformStage == 0)
            {
                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= slowStartupFrameTime)
                {
                    _timer -= slowStartupFrameTime;
                    _frame++;

                    if (_frame >= 3)
                    {
                        _frame = 3;
                        _timer = 0;
                        _transformStage = 1;
                        _transformChargeTimer = 0;

                        double holdStageDuration = TransformOrbChargeDuration + TransformOrbHoldDuration;
                        OnSpawnEffect?.Invoke(new DustEffect(
                            clip.Prefix, 16, 3, holdStageDuration / 3.0,
                            handCenterX, handTargetY, Width * 1.15, Height * 1.15,
                            false, _cfg.FootPadding, FacingRight, 4,
                            this, FighterState.Transform, handRawOffsetX, handOffsetY, false));

                        _transformOrbPhase = 1;
                        _transformOrbSize = TransformOrbChargeStartSize;
                        _transformOrbTraveled = 0;
                        _transformOrbMaxDist = 0;
                        _transformOrbExpandTimer = 0;
                        _transformOrbAnimTimer = 0;
                        _transformOrbSpawnTick = 0;
                        _transformOrbFrame = 0;
                        _transformOrbFacingRight = FacingRight;
                        _transformOrbDirectHit = false;
                        _transformOrbHasDealtDamage = false;
                        _transformOrbX = handCenterX;
                        _transformOrbY = GetTransformOrbChargeY(_transformOrbSize);
                        break;
                    }
                }
                return;
            }

            if (_transformStage == 1)
            {
                _transformChargeTimer += dt;
                double progress = Math.Clamp(_transformChargeTimer / TransformOrbChargeDuration, 0.0, 1.0);

                int targetFrame = Math.Min(8, 3 + (int)(progress * 6.0));
                _frame = targetFrame;
                SetClipImage(clip, _frame);

                if (_transformChargeTimer >= TransformOrbChargeDuration)
                {
                    _frame = 8;
                    _timer = 0;
                    _transformChargeTimer = 0;
                    _transformStage = 2;
                    _transformOrbSize = TransformOrbFlightSize;
                }
                return;
            }

            if (_transformStage == 2)
            {
                _frame = 8;
                SetClipImage(clip, _frame);
                _transformChargeTimer += dt;
                if (_transformChargeTimer >= TransformOrbHoldDuration)
                {
                    _transformStage = 3;
                    _frame = 9;
                    _timer = 0;

                    int remainingFrames = Math.Max(1, clip.Count - 9);
                    double throwArmFrameTime = (remainingFrames * clip.FrameTime) / 6.0;
                    OnSpawnEffect?.Invoke(new DustEffect(
                        clip.Prefix, 19, 6, throwArmFrameTime,
                        handCenterX, handTargetY, Width * 1.15, Height * 1.15,
                        false, _cfg.FootPadding, FacingRight, 4,
                        this, FighterState.Transform, handRawOffsetX, handOffsetY, false));
                }
                return;
            }

            int releaseFrame = Math.Min(11, clip.Count - 1);
            if (_frame >= releaseFrame && _transformOrbPhase == 1)
            {
                LaunchTransformOrbDiagonal(dir);
            }

            SetClipImage(clip, _frame);

            if (Advance(clip.Count, clip.FrameTime, false, dt))
                SetState(FighterState.Idle);
        }

        // [Phát thêm] Tính hướng ném xéo xuống dưới và tránh kích nổ giả khi đứng sát tường
        private void LaunchTransformOrbDiagonal(double dir)
        {
            _transformOrbPhase = 2;
            _transformOrbSize = TransformOrbFlightSize;
            _transformOrbTraveled = 0;
            _transformOrbFacingRight = FacingRight;
            _transformOrbDirectHit = false;
            _transformOrbHasDealtDamage = false;

            double minStartX = StageMargin + 40;
            double maxStartX = Math.Max(minStartX + 40, StageWidth - StageMargin - 40);
            _transformOrbX = Math.Clamp(_transformOrbX + dir * 20, minStartX, maxStartX);

            double targetX = Math.Clamp(_transformOrbX + dir * 380, minStartX, maxStartX);
            double targetY = GroundY - 18;

            if (Opponent != null && !Opponent.IsDead)
            {
                double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
                double oppCenterY = Opponent.BodyTop + Opponent.BodyH * 0.55;
                bool inFront = (dir > 0 && oppCenterX >= _transformOrbX - 20)
                            || (dir < 0 && oppCenterX <= _transformOrbX + 20);

                if (inFront)
                {
                    targetX = Math.Clamp(oppCenterX, minStartX, maxStartX);
                    targetY = Math.Clamp(oppCenterY, _transformOrbY + 45, GroundY - 18);
                }
            }

            double dx = targetX - _transformOrbX;
            double dy = Math.Max(140, targetY - _transformOrbY);
            double dist = Math.Sqrt(dx * dx + dy * dy);

            _transformOrbVx = (dx / dist) * TransformOrbSpeed;
            _transformOrbVy = (dy / dist) * TransformOrbSpeed;
            _transformOrbMaxDist = dist;
        }

        // [Phát thêm] Cập nhật quả cầu Vĩ Thú Ngọc
        private void UpdateTransformOrb(double dt)
        {
            if (_transformOrbPhase == 0) return;

            _transformOrbAnimTimer += dt;
            while (_transformOrbAnimTimer >= 0.04)
            {
                _transformOrbAnimTimer -= 0.04;
                _transformOrbFrame = (_transformOrbFrame + 1) % 4;
            }

            double dir = FacingRight ? 1 : -1;

            if (_transformOrbPhase == 1)
            {
                if (State != FighterState.Transform)
                {
                    _transformOrbEffect?.Finish();
                    _transformOrbEffect = null;
                    _transformOrbPhase = 0;
                    return;
                }

                double progress = _transformStage == 1
                    ? Math.Clamp(_transformChargeTimer / TransformOrbChargeDuration, 0.0, 1.0)
                    : 1.0;

                _transformOrbSize = TransformOrbChargeStartSize + progress * (TransformOrbFlightSize - TransformOrbChargeStartSize);
                _transformOrbFacingRight = FacingRight;
                _transformOrbX = X + Width / 2 + 6 * dir;
                _transformOrbY = GetTransformOrbChargeY(_transformOrbSize);
            }
            else if (_transformOrbPhase == 2)
            {
                double step = TransformOrbSpeed * dt;
                _transformOrbX += _transformOrbVx * dt;
                _transformOrbY += _transformOrbVy * dt;
                _transformOrbTraveled += step;

                double leftWallX = StageMargin + 28;
                double rightWallX = Math.Max(leftWallX + 40, StageWidth - StageMargin - 28);
                double maxBoundY = GroundY - 18;

                bool hitStageEdge = false;
                if (_transformOrbVx < -1 && _transformOrbX <= leftWallX)
                {
                    _transformOrbX = leftWallX;
                    hitStageEdge = true;
                }
                else if (_transformOrbVx > 1 && _transformOrbX >= rightWallX)
                {
                    _transformOrbX = rightWallX;
                    hitStageEdge = true;
                }

                if (_transformOrbY >= maxBoundY)
                {
                    _transformOrbY = maxBoundY;
                    hitStageEdge = true;
                }

                double half = _transformOrbSize * 0.36;
                Rect flightBox = new(_transformOrbX - half, _transformOrbY - half, half * 2, half * 2);

                bool hitEnemy = Opponent != null && !Opponent.IsDead && flightBox.IntersectsWith(Opponent.Bounds);

                if (hitEnemy && Opponent != null)
                {
                    _transformOrbDirectHit = true;
                    _transformOrbPhase = 3;
                    _transformOrbExpandTimer = 0;
                    _transformOrbX = Opponent.BodyX + Opponent.BodyW / 2;
                    _transformOrbY = Opponent.BodyTop + Opponent.BodyH * 0.55;

                    int initialDamage = 40;
                    Opponent.TakeDamage(
                        initialDamage,
                        stunDuration: TransformOrbExpandDuration + 0.35,
                        knockdown: false,
                        sourceX: _transformOrbX,
                        isUltimate: true);

                    if (!Opponent.IsDead && Opponent.State != FighterState.Block)
                    {
                        Opponent._isComboLocked = true;
                        Opponent._comboLockTimer = TransformOrbExpandDuration + 0.35;
                        Opponent._knockbackVelocity = 0;
                        Opponent._pendingKnockbackVelocity = 0;
                        Opponent._knockbackDelayTimer = 0;
                        Opponent._pendingKnockdownAfterDelay = false;
                        Opponent._vy = 0;
                    }
                    else
                    {
                        _transformOrbDirectHit = false;
                        _transformOrbHasDealtDamage = true;
                    }
                }
                else if (_transformOrbTraveled >= _transformOrbMaxDist || hitStageEdge)
                {
                    _transformOrbDirectHit = false;
                    _transformOrbHasDealtDamage = false;
                    _transformOrbPhase = 3;
                    _transformOrbExpandTimer = 0;
                }
            }
            else if (_transformOrbPhase == 3)
            {
                _transformOrbExpandTimer += dt;
                double t = Math.Clamp(_transformOrbExpandTimer / TransformOrbExpandDuration, 0.0, 1.0);
                _transformOrbSize = TransformOrbFlightSize + t * (TransformOrbMaxExplosionSize - TransformOrbFlightSize);

                double safeEdgeX = Math.Min(StageWidth * 0.22, 115);
                _transformOrbX = Math.Clamp(_transformOrbX, StageMargin + safeEdgeX, Math.Max(StageMargin + safeEdgeX + 20, StageWidth - StageMargin - safeEdgeX));
                _transformOrbY = Math.Clamp(_transformOrbY, 80, GroundY);

                if (_transformOrbDirectHit)
                {
                    if (Opponent != null && !Opponent.IsDead)
                    {
                        Opponent._isComboLocked = true;
                        Opponent._comboLockTimer = 0.3;
                        Opponent._knockbackVelocity = 0;
                        Opponent._vy = 0;
                        Opponent.X = Opponent.ClampStageX(_transformOrbX - Opponent.BodyW / 2 - Opponent.BodyOffsetX);
                    }

                    if (_transformOrbExpandTimer >= TransformOrbExpandDuration)
                    {
                        if (Opponent != null)
                        {
                            Opponent._isComboLocked = false;
                            Opponent._comboLockTimer = 0;
                            if (!Opponent.IsDead)
                            {
                                int finishDamage = TransformOrbDirectTotalDamage - 40;
                                Opponent.TakeDamage(
                                    finishDamage,
                                    stunDuration: KnockdownGroundDuration,
                                    knockdown: true,
                                    sourceX: _transformOrbX,
                                    isUltimate: true);
                                Opponent._knockbackVelocity = 0;
                            }
                        }
                        _transformOrbEffect?.Finish();
                        _transformOrbEffect = null;
                        _transformOrbPhase = 0;
                        return;
                    }
                }
                else
                {
                    if (!_transformOrbHasDealtDamage && Opponent != null && !Opponent.IsDead)
                    {
                        double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
                        double oppCenterY = Opponent.BodyTop + Opponent.BodyH / 2;
                        double dx = oppCenterX - _transformOrbX;
                        double dy = oppCenterY - _transformOrbY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);

                        double activeSplashRadius = _transformOrbSize * 0.46;
                        if (dist <= activeSplashRadius)
                        {
                            _transformOrbHasDealtDamage = true;
                            Opponent.TakeDamage(
                                TransformOrbSplashDamage,
                                stunDuration: KnockdownGroundDuration,
                                knockdown: true,
                                sourceX: _transformOrbX,
                                isUltimate: true);

                            if (!Opponent.IsDead)
                            {
                                double pushDir = oppCenterX >= _transformOrbX ? 1 : -1;
                                Opponent._knockbackVelocity = pushDir * 360;
                                Opponent._vy = -380;
                            }
                        }
                    }

                    if (_transformOrbExpandTimer >= TransformOrbExpandDuration)
                    {
                        _transformOrbEffect?.Finish();
                        _transformOrbEffect = null;
                        _transformOrbPhase = 0;
                        return;
                    }
                }
            }

            int orbZIndex = _transformOrbPhase == 1 ? 2 : 5;

            if (_transformOrbEffect == null)
            {
                _transformOrbEffect = new DustEffect(
                    TransformOrbPrefix, 1, 4, 0.04,
                    _transformOrbX, _transformOrbY, _transformOrbSize, _transformOrbSize,
                    true, 0, _transformOrbFacingRight, orbZIndex,
                    null, FighterState.Idle, 0, 0, loop: true);
                OnSpawnEffect?.Invoke(_transformOrbEffect);
            }
            else
            {
                Panel.SetZIndex(_transformOrbEffect.Sprite, orbZIndex);
                _transformOrbEffect.UpdateTransform(
                    _transformOrbX, _transformOrbY, _transformOrbSize, _transformOrbSize, _transformOrbFacingRight);
            }
        }

        // [Phát thêm] Tốc biến ra sau lưng đối thủ, chừa khoảng cách vừa đủ đánh và chạy animation dịch chuyển (_cfg.Dash)
        private void PerformTeleport(bool keepUltimate = false)
        {
            if (Opponent == null) return;

            SpawnTeleportEffect();

            double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
            double behindOffset = (Opponent.BodyW + BodyW) / 2 + 34;
            double rawTargetX = Opponent.FacingRight
                ? (oppCenterX - behindOffset - BodyW / 2)
                : (oppCenterX + behindOffset - BodyW / 2);

            X = ClampStageX(rawTargetX);

            Y = Math.Min(GroundY - Height + _cfg.FootPadding, Opponent.FeetY - Height + _cfg.FootPadding);
            double newCenterX = BodyX + BodyW / 2;
            FacingRight = oppCenterX >= newCenterX;

            SpawnTeleportEffect();

            if (keepUltimate)
            {
                if (IsNarutoRasengan)
                {
                    if (_frame < NarutoRasenganTeleportFrame)
                    {
                        _frame = NarutoRasenganTeleportFrame;
                        _timer = 0;
                    }
                    _ultHasTeleported = true;
                    return;
                }

                int chargeFrames = _cfg.UltimateChargeFrames > 0 ? _cfg.UltimateChargeFrames : _cfg.Ultimate.Count / 2;
                if (_frame < chargeFrames)
                {
                    _frame = chargeFrames;
                    _timer = 0;
                }
                _ultDashedDistance = 0;
                return;
            }

            _vy = 0;
            if (_cfg.Dash.HasFrames)
            {
                SetState(FighterState.Dash);
                _isTeleportAnim = true;
            }
            else
            {
                SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
            }
        }

        // [Phát thêm] Tốc biến tầm cố định (bằng UltimateDashDistance) kèm hiệu ứng dịch chuyển của Naruto tại frame 38 của Rasengan
        private void PerformNarutoRasenganTeleport()
        {
            SpawnTeleportEffect();

            double dir = FacingRight ? 1 : -1;
            double travelDistance = _cfg.UltimateDashDistance;

            if (Opponent != null && !Opponent.IsDead)
            {
                double gapToOpponent = FacingRight
                    ? (Opponent.BodyX - (BodyX + BodyW))
                    : (BodyX - (Opponent.BodyX + Opponent.BodyW));

                if (gapToOpponent >= -10 && gapToOpponent < travelDistance)
                    travelDistance = Math.Max(0, gapToOpponent - 4);
            }

            X = ClampStageX(X + dir * travelDistance);

            SpawnTeleportEffect();
        }

        // [Phát thêm] Sinh hiệu ứng dịch chuyển riêng của nhân vật (hoặc bụi mặc định) tại vị trí hiện tại
        private void SpawnTeleportEffect()
        {
            OnTeleport?.Invoke();   // [Âm thanh]
            if (_cfg.DashEffect is { HasFrames: true } fx)
            {
                double dir = FacingRight ? 1 : -1;
                double centerX = X + Width / 2 + fx.OffsetX * dir;
                double targetY = (fx.IsCenterY ? (Y + Height / 2) : FeetY) + fx.OffsetY;
                OnSpawnEffect?.Invoke(new DustEffect(
                    fx.Prefix, fx.Start, fx.Frames, fx.FrameTime,
                    centerX, targetY, fx.Width, fx.Height,
                    fx.IsCenterY, fx.GroundOffsetY, FacingRight, fx.ZIndex,
                    null, FighterState.Idle, 0, 0, false));
            }
            else
            {
                SpawnFootDust();
            }
        }

        private void SpawnFootDust(double scale = 1.0)
        {
            double footCenterX = BodyX + BodyW / 2;
            OnSpawnEffect?.Invoke(new DustEffect(footCenterX, FeetY, false, scale));
        }

        private double ClampStageX(double nextX) =>
            Math.Clamp(nextX, StageMargin - BodyOffsetX, StageWidth - StageMargin - BodyW - BodyOffsetX);

        private bool TryTriggerBlockCombos(bool attackPressed, bool throwPressed, bool ultPressed)
        {
            // [Phát thêm] Đổi S + J của Naruto thành chiêu triệu hồi cóc tấn công (dùng bộ 18 frame của Naruto)
            if (attackPressed && IsNarutoToadSummonClip && _special1CooldownTimer <= 0)
            {
                if (TryUseChakra(ToadSummonChakraCost))
                {
                    SetState(FighterState.CrouchAttack);
                    _isToadSummonSJ = true;
                    _toadPhase = 1;
                    _toadJumpTraveled = 0;
                    _toadHitEnemy = false;
                    _toadEffectSpawned = false;
                    _frame = 0;
                    _timer = 0;
                    return true;
                }
                OnNotEnoughChakra?.Invoke();
                return true;
            }
            if (ultPressed && _cfg.Special2.HasFrames && _special2CooldownTimer <= 0)
            {
                if (TryUseChakra(Special2ChakraCost)) { SetState(FighterState.Special2); return true; }
                OnNotEnoughChakra?.Invoke();
                return true;
            }
            if (throwPressed && string.IsNullOrEmpty(_cfg.BeastPrefix) && _cfg.Special1.HasFrames && _special1CooldownTimer <= 0)
            {
                if (TryUseChakra(Special1ChakraCost)) { SetState(FighterState.Special1); return true; }
                OnNotEnoughChakra?.Invoke();
                return true;
            }
            if (attackPressed && _cfg.CrouchAttack.HasFrames)
            {
                SetState(FighterState.CrouchAttack);
                return true;
            }
            return false;
        }

        // [Phát thêm] Xử lý chiêu S + J (triệu hồi cóc 18 frame) của Naruto hoặc Ngồi đánh mặc định
        private void UpdateNarutoToadSummonOrClip(double dt)
        {
            if (!_isToadSummonSJ)
            {
                UpdateOneShotClip(_cfg.CrouchAttack, dt);
                return;
            }

            var clip = _cfg.Special1;
            int total = clip.Count;
            double dir = FacingRight ? 1 : -1;
            double myCenterX = BodyX + BodyW / 2;

            // --- PHA 1: Frame 1 -> 8 (index 0..7) — Triệu hồi cóc + hiệu ứng khói/bụi ---
            if (_toadPhase == 1)
            {
                _spinRotate.Angle = 0;
                if (!_toadEffectSpawned)
                {
                    _toadEffectSpawned = true;
                    SpawnFootDust(1.35);
                    OnSpawnEffect?.Invoke(new DustEffect(myCenterX - dir * 18, FeetY, false, 1.0));
                }

                SetClipImage(clip, Math.Clamp(_frame, 0, Math.Min(7, total - 1)));
                _timer += dt;
                while (_timer >= clip.FrameTime)
                {
                    _timer -= clip.FrameTime;
                    _frame++;
                    if (_frame >= Math.Min(8, total))
                    {
                        // Sang Pha 2: Frame 9 -> 11 (index 8..10) — Cóc nhảy theo quỹ đạo ném xiên tới khi chạm đất
                        _toadPhase = 2;
                        _frame = Math.Min(8, total - 1);
                        _timer = 0;
                        _toadJumpTraveled = 0;
                        _vy = ToadSummonUpVelocity;
                        SpawnFootDust(1.2);
                        return;
                    }
                }
                return;
            }

            // --- PHA 2: Frame 9 -> 11 (index 8..10) — Cóc bay theo quỹ đạo ném xiên, chúc dần xuống tới khi chạm đất ---
            if (_toadPhase == 2)
            {
                _vy += Gravity * 0.72 * dt;
                Y += _vy * dt;

                double remainDist = Math.Max(0, ToadSummonMaxJumpDist - _toadJumpTraveled);
                double stepX = Math.Min(ToadSummonDashSpeed * dt, remainDist);
                if (stepX > 0)
                {
                    X = ClampStageX(X + dir * stepX);
                    _toadJumpTraveled += stepX;
                }

                // Linh hoạt lặp frame 9, 10, 11 và xoay góc nghiêng theo quỹ đạo ném xiên
                int jumpFrameIdx;
                double pitchDeg;
                if (_vy < -120)
                {
                    jumpFrameIdx = 8; // Frame 9: bật nhảy hơi dốc lên
                    double upRatio = Math.Clamp(-_vy / Math.Abs(ToadSummonUpVelocity), 0.0, 1.0);
                    pitchDeg = -8.0 * upRatio;
                }
                else if (_vy <= 120)
                {
                    jumpFrameIdx = 9; // Frame 10: đạt đỉnh parabol
                    pitchDeg = 4.0;
                }
                else
                {
                    jumpFrameIdx = 10; // Frame 11: bắt đầu cắm đầu rơi xuống đất
                    double fallRatio = Math.Clamp((_vy - 120) / 420.0, 0.0, 1.0);
                    pitchDeg = 12.0 + fallRatio * 26.0; // Nghiêng dần từ +12° tới +38°
                }

                _spinRotate.Angle = FacingRight ? pitchDeg : -pitchDeg;
                _frame = Math.Min(jumpFrameIdx, total - 1);
                SetClipImage(clip, _frame);

                // Kiểm tra chạm kẻ địch: ngay lập tức hiện frame 12, bật lùi + mất máu nhỏ (cao hơn đánh thường 1 chút, không hất tung)
                if (!_toadHitEnemy && Opponent != null && !Opponent.IsDead)
                {
                    Rect toadHitBox = FacingRight
                        ? new Rect(BodyX + BodyW * 0.2, BodyTop - 8, BodyW * 0.8 + 26, BodyH + 14)
                        : new Rect(BodyX - 26, BodyTop - 8, BodyW * 0.8 + 26, BodyH + 14);

                    if (toadHitBox.IntersectsWith(Opponent.Bounds))
                    {
                        _toadHitEnemy = true;
                        _skillHasHit = true;
                        _spinRotate.Angle = 0;

                        int sjDamage = _cfg.AttackDamage + 7;
                        Opponent.TakeDamage(
                            sjDamage,
                            stunDuration: 0.45,
                            knockdown: false,
                            sourceX: myCenterX,
                            isUltimate: false,
                            launchUp: false);

                        if (!Opponent.IsDead)
                            Opponent._knockbackVelocity = dir * (HitKnockbackSpeed * 1.45);

                        _toadPhase = 3;
                        _frame = Math.Min(11, total - 1);
                        _timer = 0;
                        SpawnFootDust(1.25);
                        return;
                    }
                }

                // Chỉ khi cóc rơi chạm hẳn xuống mặt đất mới chuyển sang frame khói 12
                if (FeetY >= GroundY && _vy > 0)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                    _spinRotate.Angle = 0;
                    _toadPhase = 3;
                    _frame = Math.Min(11, total - 1);
                    _timer = 0;
                    SpawnFootDust(1.1);
                }
                return;
            }

            // --- PHA 3: Frame 12 (index 11) — Hiện frame khói 12 ---
            if (_toadPhase == 3)
            {
                _spinRotate.Angle = 0;
                if (FeetY < GroundY)
                {
                    _vy += Gravity * dt;
                    Y += _vy * dt;
                    if (FeetY >= GroundY)
                    {
                        Y = GroundY - Height + _cfg.FootPadding;
                        _vy = 0;
                    }
                }

                _frame = Math.Min(11, total - 1);
                SetClipImage(clip, _frame);

                _timer += dt;
                if (_timer >= ToadSummonSmokeDuration)
                {
                    _timer = 0;
                    // Sau frame 12, Naruto xuất hiện lại và chạy tiếp frame 13 -> 18 (index 12..17)
                    _toadPhase = 4;
                    _frame = Math.Min(12, total - 1);
                    SpawnFootDust(0.95);
                }
                return;
            }

            // --- PHA 4: Frame 13 -> 18 (index 12..17) — Naruto xuất hiện lại và chạy frame 13..18 ---
            _spinRotate.Angle = 0;
            if (FeetY < GroundY)
            {
                _vy += Gravity * dt;
                Y += _vy * dt;
                if (FeetY >= GroundY)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                }
            }

            SetClipImage(clip, _frame);
            if (Advance(total, clip.FrameTime, false, dt))
            {
                _isToadSummonSJ = false;
                _toadPhase = 0;
                SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
            }
        }

        public void TryHit(Fighter target)
        {
            if (IsAttackLocked || IsPropHiding) return;
            if (IsDead || State == FighterState.Hurt || State == FighterState.Knockdown || State == FighterState.GetUp)
                return;

            if (target.IsDead || target.State == FighterState.Knockdown || target.State == FighterState.GetUp)
                return;

            double myCenterX = BodyX + BodyW / 2;

            // Đánh thường: đợt 1..3 đánh choáng & xê dịch nhẹ; đợt 4 (frame cuối) hất bay đối thủ lên trời
            if (State == FighterState.Attack)
            {
                GetAttackStageRange(_attackComboStage, out _, out _, out int hitFrame);
                bool isFinisher = _attackComboStage >= 3 && _frame == hitFrame;
                if (_frame != hitFrame || _lastHitFrame == _frame) return;

                if (AttackBox.IntersectsWith(target.Bounds))
                {
                    target.TakeDamage(
                        _cfg.AttackDamage,
                        stunDuration: isFinisher ? 0.8 : 0.55,
                        knockdown: false,
                        sourceX: myCenterX,
                        isUltimate: false,
                        launchUp: isFinisher,
                        lightHit: !isFinisher);
                    _lastHitFrame = _frame;
                }
            }
            // [Phát thêm] Nhảy đánh: nếu đang ở trên không thì 2 bên đứng trên không, mục tiêu lùi nhẹ;
            // nếu đòn kế không trúng thì 0.25s sau cả 2 rơi xuống; trúng tới frame cuối thì mục tiêu rớt nhanh ở tư thế nằm + có bụi
            else if (State == FighterState.JumpAttack)
            {
                int lastFrame = _cfg.JumpAttack.Count - 1;
                bool isFinisher = _frame == lastFrame;
                bool hitFrame = isFinisher || (_frame >= 1 && _frame < lastFrame && (_frame % 2 == 1 || _cfg.JumpAttack.Count <= 3));
                if (!hitFrame || _lastHitFrame == _frame) return;

                if (AttackBox.IntersectsWith(target.Bounds))
                {
                    _lastHitFrame = _frame;
                    bool targetInAir = !target.IsStandingOnSurface() || target._isAirHurt;

                    if (targetInAir)
                    {
                        if (isFinisher)
                        {
                            _airSuspendTimer = 0;
                            target.TakeDamage(
                                _cfg.JumpAttackDamage,
                                stunDuration: KnockdownGroundDuration,
                                knockdown: true,
                                sourceX: myCenterX,
                                airSlam: true);
                        }
                        else
                        {
                            _vy = 0;
                            _airSuspendTimer = AirSuspendDuration;
                            target.TakeDamage(
                                Math.Max(2, _cfg.JumpAttackDamage / 2),
                                stunDuration: AirSuspendDuration + 0.05,
                                knockdown: false,
                                sourceX: myCenterX,
                                airHit: true);
                        }
                    }
                    else
                    {
                        target.TakeDamage(_cfg.JumpAttackDamage, 0.3, isFinisher, myCenterX);
                    }
                }
            }
            // Ngồi đánh / Đánh đặc biệt (S + J / Down + 1)
            else if (State == FighterState.CrouchAttack && !_isToadSummonSJ)
            {
                bool isSasukeCrouch = _cfg.CrouchAttack.Count >= 8
                    && _cfg.CrouchAttack.Prefix.StartsWith("Sasuke/", StringComparison.OrdinalIgnoreCase);

                if (isSasukeCrouch)
                {
                    int finishFrame = _cfg.CrouchAttack.Count - 2;

                    if (!_skillHasHit && _frame >= 2 && _frame < finishFrame)
                    {
                        if (AttackBox.IntersectsWith(target.Bounds))
                        {
                            int firstHitDmg = Math.Max(1, _cfg.CrouchAttackDamage / 2);
                            double holdTime = (finishFrame - _frame + 1) * _cfg.CrouchAttack.FrameTime + 0.1;
                            target.TakeDamage(firstHitDmg, holdTime, false, myCenterX, lightHit: true);
                            _skillHasHit = true;
                            _lastHitFrame = _frame;
                        }
                    }
                    else if (_frame == finishFrame && _lastHitFrame != _frame)
                    {
                        if (AttackBox.IntersectsWith(target.Bounds))
                        {
                            int finishDmg = _skillHasHit
                                ? Math.Max(1, _cfg.CrouchAttackDamage - (_cfg.CrouchAttackDamage / 2))
                                : _cfg.CrouchAttackDamage;
                            target.TakeDamage(finishDmg, 0.38, false, myCenterX);
                            if (!target.IsDead && target.State == FighterState.Hurt)
                                target.ApplyKnockback(myCenterX, target.BodyX + target.BodyW / 2, SasukeCrouchAttackKnockbackSpeed);
                            _skillHasHit = true;
                            _lastHitFrame = _frame;
                        }
                    }
                    return;
                }

                if (_skillHasHit || _frame < _cfg.CrouchAttack.Count / 2) return;
                if (AttackBox.IntersectsWith(target.Bounds))
                {
                    target.TakeDamage(_cfg.CrouchAttackDamage, 0.35, false, myCenterX);
                    _skillHasHit = true;
                }
            }
            // Chiêu đặc biệt 1 dạng cận chiến (Naruto danhdacbiet; Sasuke phunlua xử lý riêng trong UpdateSasukeFireBreath)
            else if (State == FighterState.Special1 && !_isSasukeFireBreath && string.IsNullOrEmpty(_cfg.Special1ProjectilePrefix))
            {
                if (_skillHasHit || _frame < _cfg.Special1.Count / 3) return;
                if (SkillBox.IntersectsWith(target.Bounds))
                {
                    target.TakeDamage(_cfg.Special1Damage, 0.45, true, myCenterX);
                    _skillHasHit = true;
                }
            }
            // Chiêu đặc biệt 2 (S + I): nếu là chuỗi đặc biệt (Naruto 15f / Sasuke 23f) thì xử lý trong UpdateSpecial2; ngược lại đánh 1 nhịp chuẩn
            else if (State == FighterState.Special2 && _sp2Phase == 0 && _sasukeSp2Phase == 0)
            {
                if (_skillHasHit || _frame < _cfg.Special2.Count / 3) return;
                if (SkillBox.IntersectsWith(target.Bounds))
                {
                    target.TakeDamage(_cfg.Special2Damage, 0.5, true, myCenterX);
                    _skillHasHit = true;
                }
            }
            // Chiêu cuối (Rasengan / Chidori)
            else if (State == FighterState.Ultimate)
            {
                int activeFrame = IsNarutoRasengan
                    ? NarutoRasenganTeleportFrame
                    : (_cfg.UltimateChargeFrames > 0 ? _cfg.UltimateChargeFrames : _cfg.Ultimate.Count / 2);
                if (_frame < activeFrame || _skillHasHit) return;

                double targetCenterX = target.BodyX + target.BodyW / 2;
                double horizontalGap = Math.Abs(myCenterX - targetCenterX) - (BodyW + target.BodyW) * 0.5;
                bool verticalOverlap = target.BodyTop < (BodyTop + BodyH - 6) && (target.BodyTop + target.BodyH) > (BodyTop + 6);

                bool isTouchingOrInRange = IsNarutoRasengan
                    ? (SkillBox.IntersectsWith(target.Bounds) || (_ultHasTeleported && horizontalGap <= 28 && verticalOverlap))
                    : (ChidoriHitBox.IntersectsWith(target.Bounds) || (horizontalGap <= 10 && verticalOverlap));

                if (isTouchingOrInRange)
                {
                    double remainingUltTime = Math.Max(0.5, (_cfg.Ultimate.Count - _frame) * _cfg.Ultimate.FrameTime);
                    target.TakeDamage(_cfg.UltimateDamage, remainingUltTime, true, myCenterX, isUltimate: true);
                    _skillHasHit = true;
                }
            }
        }

        /// [Phát thêm] Xử lý đỡ đòn, xê dịch nhẹ khi trúng đòn thường, hất bay lên trời và giữ/đập từ trên không
        public void TakeDamage(
            int amount, double stunDuration = 0.3, bool knockdown = false,
            double? sourceX = null, bool isUltimate = false, bool launchUp = false, bool lightHit = false,
            bool airHit = false, bool airSlam = false, double? customKnockbackSpeed = null)
        {
            if (IsDead) return;

            // [WOW 1] Đang bị Ngưng Đọng Thời Gian: tích dồn sát thương, chờ hết 4s mới nổ một thể
            if (IsTimeStopped)
            {
                OnTimeStopDamageAccumulated?.Invoke(Math.Max(1, amount));
                return;
            }

            // [WOW 4] Nhất Kích Tất Sát 1 HP: chạm 1 đòn là K.O. ngay lập tức
            if (IsSuddenDeath && amount > 0)
            {
                amount = 9999;
            }

            if (IsFireRingActive)
            {
                double pushSourceX = sourceX ?? (Opponent != null ? Opponent.BodyX + Opponent.BodyW / 2 : BodyX + BodyW / 2);
                double targetCenterX = BodyX + BodyW / 2;

                _isComboLocked = false;
                ApplyKnockback(pushSourceX, targetCenterX, 760.0);
                SetState(FighterState.Hurt);
                _hurtDuration = 0.35;
                if (!IsStandingOnSurface())
                {
                    _isAirHurt = true;
                    _vy = Math.Min(_vy, -140);
                }
                return;
            }

            double myCenterX = BodyX + BodyW / 2;
            double? attackerCenterX = sourceX ?? (Opponent != null ? Opponent.BodyX + Opponent.BodyW / 2 : null);

            bool isHitFromBehind = attackerCenterX.HasValue &&
                ((FacingRight && attackerCenterX.Value < myCenterX) ||
                 (!FacingRight && attackerCenterX.Value > myCenterX));

            // Đỡ thành công khi đang giữ thế đỡ, còn điểm chống đỡ và đòn đánh đến từ phía trước mặt
            if (State == FighterState.Block && Guard > 0 && !isHitFromBehind)
            {
                _guardRegenTimer = GuardRegenDelay;
                _guardVisibleTimer = GuardVisibleDuration;

                if (Guard >= amount)
                {
                    Guard -= amount;
                    OnBlockedHit?.Invoke(Guard <= 0);   // [Âm thanh]
                    if (Guard <= 0)
                    {
                        Guard = 0;
                        ApplyKnockback(attackerCenterX, myCenterX, HitKnockbackSpeed * 0.8);
                        SetState(FighterState.Hurt);
                        _hurtDuration = 0.25;
                    }
                    return;
                }
                else
                {
                    int remainingDamage = (int)Math.Ceiling(amount - Guard);
                    Guard = 0;
                    OnBlockedHit?.Invoke(true);   // [Âm thanh]
                    amount = remainingDamage;
                }
            }

            Hp = Math.Max(0, Hp - amount);
            OnDamaged?.Invoke(amount, isUltimate, lightHit);   // [Âm thanh]
            if (Hp == 0)
            {
                _isComboLocked = false;
                ApplyKnockback(attackerCenterX, myCenterX, customKnockbackSpeed ?? UltKnockbackSpeed);
                SetState(FighterState.Dead);
                return;
            }

            // Chống ngắt chiêu giữa chừng khi nhân vật đang thi triển Chiêu cuối, Biến thân, Cửu Vĩ Chưởng, Hỏa Độn S+U hoặc đã vào nhịp combo S + I
            if (State == FighterState.Ultimate || State == FighterState.Transform || State == FighterState.BeastBeam ||
                (State == FighterState.Special1 && _isSasukeFireBreath) ||
                (State == FighterState.Special2 && (_sp2Phase > 1 || _sasukeSp2Phase > 1))) return;

            // [Phát thêm] Frame cuối của nhảy đánh trên không / cú đạp cuối S + I: rớt nhanh xuống đất ở tư thế nằm và bung bụi khi chạm đất
            if (airSlam)
            {
                _isComboLocked = false;
                ApplyKnockback(attackerCenterX, myCenterX, 40);
                if (_cfg.Knockdown.HasFrames)
                {
                    SetState(FighterState.Knockdown);
                    _frame = Math.Min(2, _cfg.Knockdown.Count - 1);
                    _hurtDuration = Math.Max(KnockdownGroundDuration, stunDuration);
                }
                else
                {
                    SetState(FighterState.Hurt);
                    _hurtDuration = stunDuration;
                }
                _vy = AirSlamDownVelocity;
                _slamDustOnLand = true;
                return;
            }

            // Khi trúng Chiêu cuối: đứng choáng hứng trọn chiêu, đến frame cuối mới bị đẩy lùi 2 frame rồi nằm xuống
            bool isUltimateHit = isUltimate && stunDuration > 0.35;
            double knockSpeed = customKnockbackSpeed
                              ?? (launchUp ? LaunchKnockbackSpeed
                              : airHit ? AirHitKnockbackSpeed
                              : (isUltimate || knockdown) ? UltKnockbackSpeed
                              : lightHit ? LightHitKnockbackSpeed
                              : HitKnockbackSpeed);
            double delayBeforeKnock = isUltimateHit ? Math.Max(0, stunDuration - 0.12) : 0;
            ApplyKnockback(attackerCenterX, myCenterX, knockSpeed, delayBeforeKnock, triggerKnockdownAfterDelay: isUltimateHit && knockdown);

            if (knockdown && _cfg.Knockdown.HasFrames && delayBeforeKnock <= 0)
            {
                SetState(FighterState.Knockdown);
                _hurtDuration = Math.Max(KnockdownGroundDuration, stunDuration);
            }
            else
            {
                bool keepAirborne = launchUp || airHit || !IsStandingOnSurface() || _isAirHurt;
                SetState(FighterState.Hurt);
                _hurtDuration = stunDuration;

                if (airHit)
                {
                    _isAirHurt = true;
                    _hasHeldAtApex = true;
                    _airHurtHoldTimer = 0;
                    _airSuspendTimer = AirSuspendDuration;
                    _vy = 0;
                }
                else if (launchUp)
                {
                    _isAirHurt = true;
                    _hasHeldAtApex = false;
                    _airHurtHoldTimer = 0;
                    _airSuspendTimer = 0;
                    _vy = LaunchUpVelocity;
                }
                else if (keepAirborne)
                {
                    _isAirHurt = true;
                    _hasHeldAtApex = false;
                    _airHurtHoldTimer = 0;
                    _airSuspendTimer = 0;
                    _vy = Math.Min(_vy, -220);
                }
            }
        }

        private void ApplyKnockback(double? attackerCenterX, double myCenterX, double speed, double delay = 0, bool triggerKnockdownAfterDelay = false)
        {
            double velocity;
            if (attackerCenterX.HasValue && Math.Abs(attackerCenterX.Value - myCenterX) > 1)
            {
                bool attackerOnRight = attackerCenterX.Value > myCenterX;
                FacingRight = attackerOnRight;
                velocity = attackerOnRight ? -speed : speed;
            }
            else
            {
                velocity = FacingRight ? -speed : speed;
            }

            if (delay > 0)
            {
                _knockbackVelocity = 0;
                _pendingKnockbackVelocity = velocity;
                _knockbackDelayTimer = delay;
                _pendingKnockdownAfterDelay = triggerKnockdownAfterDelay;
            }
            else
            {
                _knockbackVelocity = velocity;
                _pendingKnockbackVelocity = 0;
                _knockbackDelayTimer = 0;
                _pendingKnockdownAfterDelay = false;
            }
        }

        private void UpdateKnockback(double dt)
        {
            if (_knockbackDelayTimer > 0)
            {
                _knockbackDelayTimer -= dt;
                if (_knockbackDelayTimer <= 0)
                {
                    _knockbackDelayTimer = 0;
                    double vel = _pendingKnockbackVelocity;
                    bool shouldKnockdown = _pendingKnockdownAfterDelay;
                    _pendingKnockbackVelocity = 0;
                    _pendingKnockdownAfterDelay = false;

                    if (shouldKnockdown && _cfg.Knockdown.HasFrames)
                    {
                        SetState(FighterState.Knockdown);
                        _hurtDuration = KnockdownGroundDuration;
                    }
                    _knockbackVelocity = vel;
                }
                return;
            }

            if (State == FighterState.Hurt && _isAirHurt && _airHurtHoldTimer > 0)
                return;

            if ((State == FighterState.Knockdown || State == FighterState.Dead) && _frame >= 2)
            {
                _knockbackVelocity = 0;
                return;
            }

            if (Math.Abs(_knockbackVelocity) <= 0.1)
            {
                _knockbackVelocity = 0;
                return;
            }

            X = ClampStageX(X + _knockbackVelocity * dt);

            bool lowFriction = (State == FighterState.Knockdown && _frame < 2) || (State == FighterState.Hurt && _isAirHurt && _airSuspendTimer <= 0);
            double friction = lowFriction ? KnockbackFriction * 0.35 : KnockbackFriction;
            double decel = friction * dt;
            if (Math.Abs(_knockbackVelocity) <= decel)
                _knockbackVelocity = 0;
            else
                _knockbackVelocity -= Math.Sign(_knockbackVelocity) * decel;
        }

        private bool IsStandingOnSurface() => Math.Abs(FeetY - GroundY) <= 2;

        private void UpdateGround(int dir, double dt)
        {
            var want = dir != 0 ? FighterState.Run : FighterState.Idle;
            if (want != State) SetState(want);

            var clip = State == FighterState.Run ? _cfg.Run : _cfg.Idle;
            SetClipImage(clip, _frame);

            if (State == FighterState.Run)
                AdvanceRun(clip, dt);
            else
                Advance(clip.Count, clip.FrameTime, true, dt);
        }

        // [Phát thêm] Riêng Sasuke: tua nhanh đoạn lấy đà frame 1 -> 6, sau đó chỉ loop vòng chạy từ frame 6 -> 11
        private void AdvanceRun(AnimClip clip, double dt)
        {
            if (clip.Count == 11 && clip.Prefix.StartsWith("Sasuke/", StringComparison.OrdinalIgnoreCase))
            {
                const int loopStartIdx = 5;
                const double startupFrameTime = 0.024;

                _timer += dt;
                while (true)
                {
                    double stepTime = _frame < loopStartIdx ? startupFrameTime : clip.FrameTime;
                    if (_timer < stepTime) break;

                    _timer -= stepTime;
                    _frame++;
                    if (_frame >= clip.Count)
                        _frame = loopStartIdx;
                }
                return;
            }

            Advance(clip.Count, clip.FrameTime, true, dt);
        }

        private void UpdateJump(double dt)
        {
            if (_airSuspendTimer > 0)
            {
                _vy = 0;
                SetClipImage(_cfg.Jump, _cfg.Jump.Count / 2);
                return;
            }

            _vy += Gravity * dt;
            Y += _vy * dt;
            if (FeetY >= GroundY)
            {
                Y = GroundY - Height + _cfg.FootPadding;
                _vy = 0;
                SetState(FighterState.Idle);
                return;
            }

            double t = Math.Clamp((_vy - JumpPower) / (-2 * JumpPower), 0, 0.999);
            int idx = (int)(t * _cfg.Jump.Count);
            SetClipImage(_cfg.Jump, idx);
        }

        private void UpdateAirAction(AnimClip clip, bool spawnShuriken, double dt)
        {
            if (_airSuspendTimer > 0)
            {
                _vy = 0;
            }
            else
            {
                _vy += Gravity * dt;
                Y += _vy * dt;
                if (FeetY >= GroundY)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                }
            }

            SetClipImage(clip, _frame);

            if (spawnShuriken && _frame >= clip.Count - 1 && !_hasSpawnedSkillObj)
            {
                _hasSpawnedSkillObj = true;
                SpawnShuriken();
            }

            if (Advance(clip.Count, clip.FrameTime, false, dt))
            {
                SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
            }
        }

        private void UpdateDash(double dt)
        {
            if (_isTeleportAnim)
            {
                SetClipImage(_cfg.Dash, _frame);
                if (Advance(_cfg.Dash.Count, _cfg.Dash.FrameTime, false, dt))
                {
                    _isTeleportAnim = false;
                    if (IsStandingOnSurface()) SetState(FighterState.Idle);
                    else { _vy = 0; SetState(FighterState.Jump); }
                }
                return;
            }

            double dashDir = FacingRight ? 1 : -1;
            double step = Math.Min(DashSpeed * dt, DashDistance - _dashedDistance);
            X = ClampStageX(X + dashDir * step);
            _dashedDistance += step;

            var dashClip = _cfg.Dash.HasFrames ? _cfg.Dash : _cfg.Run;
            SetClipImage(dashClip, _frame);
            Advance(dashClip.Count, dashClip.FrameTime, true, dt);

            if (_dashedDistance >= DashDistance)
            {
                if (IsStandingOnSurface()) SetState(FighterState.Idle);
                else { _vy = 0; SetState(FighterState.Jump); }
            }
        }

        private void UpdateBlock(double dt)
        {
            // [Phát thêm] Chỉ hạ thế đỡ khi bị khóa trong combo (S + I, W + I) hoặc hết điểm chống đỡ;
            // Nếu đã kịp thủ trong cửa sổ phản ứng thì vẫn giữ nguyên trạng thái Block.
            if (_isComboLocked || Guard <= 0)
            {
                SetState(FighterState.Idle);
                return;
            }

            if (_lockedByOpponentMajorSkill)
            {
                SetClipImage(_cfg.Block, _frame);
                if (_cfg.Block.Count > 1)
                    Advance(_cfg.Block.Count, _cfg.Block.FrameTime, false, dt);
                return;
            }

            int dir = (InputManager.IsKeyDown(_right) ? 1 : 0) - (InputManager.IsKeyDown(_left) ? 1 : 0);
            if (IsControlsReversed) dir = -dir;
            if (dir != 0) FacingRight = dir > 0;

            SetClipImage(_cfg.Block, _frame);
            if (_cfg.Block.Count > 1)
                Advance(_cfg.Block.Count, _cfg.Block.FrameTime, false, dt);

            bool holdingBlock = IsControlsReversed
                ? IsActionDown(_jump, _jumpAlt)
                : InputManager.IsKeyDown(_block);

            if (!holdingBlock || Guard <= 0)
                SetState(FighterState.Idle);
        }

        // [Phát thêm] Chia chuỗi frame đánh thường thành 4 đợt
        private void GetAttackStageRange(int stage, out int startFrame, out int endFrameExclusive, out int hitFrame)
        {
            int total = _cfg.Attack.Count;
            int s1 = Math.Clamp(_cfg.ComboSplitFrame, 1, Math.Max(1, total - 3));
            int remaining = Math.Max(3, total - s1);
            int step = Math.Max(1, remaining / 3);
            int s2 = Math.Min(total - 2, s1 + step);
            int s3 = Math.Min(total - 1, s2 + step);

            switch (stage)
            {
                case 0:
                    startFrame = 0;
                    endFrameExclusive = s1;
                    hitFrame = Math.Min(endFrameExclusive - 1, 2);
                    break;
                case 1:
                    startFrame = s1;
                    endFrameExclusive = s2;
                    hitFrame = Math.Min(endFrameExclusive - 1, startFrame + 2);
                    break;
                case 2:
                    startFrame = s2;
                    endFrameExclusive = s3;
                    hitFrame = Math.Min(endFrameExclusive - 1, startFrame + 2);
                    break;
                default:
                    startFrame = s3;
                    endFrameExclusive = total;
                    hitFrame = total - 1;
                    break;
            }
        }

        private void UpdateAttack(double dt)
        {
            if (_frame != _lastAttackSteppedFrame)
            {
                _lastAttackSteppedFrame = _frame;
                double stepDir = FacingRight ? 1 : -1;
                X = ClampStageX(X + stepDir * AttackStepDistance);
            }

            GetAttackStageRange(_attackComboStage, out _, out int endFrameExclusive, out _);
            SetClipImage(_cfg.Attack, _frame);

            // [Âm thanh] Tiếng vung đòn: phát khi nhát đánh bắt đầu vung (trước khung trúng 1 hình), mỗi đòn combo một lần
            GetAttackStageRange(_attackComboStage, out int swingStart, out _, out int swingHit);
            if (_swingCuedStage != _attackComboStage && _frame >= Math.Max(swingStart, swingHit - 1))
            {
                _swingCuedStage = _attackComboStage;
                Cue("swing");
            }

            _timer += dt;
            while (_timer >= _cfg.Attack.FrameTime)
            {
                _timer -= _cfg.Attack.FrameTime;
                _frame++;

                if (_frame >= endFrameExclusive)
                {
                    if (_queuedNextAttackStage && _attackComboStage < 3)
                    {
                        _attackComboStage++;
                        _queuedNextAttackStage = false;
                        _lastHitFrame = -1;
                        _lastAttackSteppedFrame = -1;
                        GetAttackStageRange(_attackComboStage, out int nextStart, out _, out _);
                        _frame = nextStart;
                        SetClipImage(_cfg.Attack, _frame);
                        return;
                    }

                    if (_attackComboStage >= 3)
                    {
                        _attackComboStage = 0;
                        _attackComboResetTimer = 0;
                        _attackCooldownTimer = AttackCooldown;
                    }
                    else
                    {
                        _attackComboStage++;
                        _attackComboResetTimer = AttackComboResetTime;
                    }

                    SetState(FighterState.Idle);
                    return;
                }
            }
        }

        private void UpdateThrow(double dt)
        {
            SetClipImage(_cfg.Throw, _frame);

            if (_frame >= _cfg.Throw.Count - 1 && !_hasSpawnedSkillObj)
            {
                _hasSpawnedSkillObj = true;
                SpawnShuriken();
            }

            if (Advance(_cfg.Throw.Count, _cfg.Throw.FrameTime, false, dt))
                SetState(FighterState.Idle);
        }

        private void UpdateSpecial1(double dt)
        {
            if (_isSasukeFireBreath)
            {
                UpdateSasukeFireBreath(dt);
                return;
            }

            SetClipImage(_cfg.Special1, _frame);

            if (!string.IsNullOrEmpty(_cfg.Special1ProjectilePrefix)
                && _frame >= _cfg.Special1SpawnFrame && !_hasSpawnedSkillObj)
            {
                _hasSpawnedSkillObj = true;
                double spawnX = FacingRight ? (BodyX + BodyW) : (BodyX - 85);
                var fireProj = new Projectile(
                    this, _cfg.Special1ProjectilePrefix,
                    spawnX, BodyTop + 10, 85, 65, 520, _cfg.Special1Damage, FacingRight,
                    _cfg.Special1ProjectileFrames, 0.06, knockdown: true);
                OnSpawnProjectile?.Invoke(fireProj);
            }

            if (Advance(_cfg.Special1.Count, _cfg.Special1.FrameTime, false, dt))
                SetState(FighterState.Idle);
        }

        // [Phát thêm] Chiêu S + U của Sasuke: lấy hơi frame 1..11, loop tư thế phun lửa từ frame 12 tới frame 20 (2.8s, 60 dame), phun 1 lần rồi hồi chiêu 3s
        private void UpdateSasukeFireBreath(double dt)
        {
            var clip = _cfg.Special1;
            if (!clip.HasFrames) { SetState(FighterState.Idle); return; }

            int loopStart = Math.Clamp(SasukeFireLoopStartFrame, 0, Math.Max(0, clip.Count - 1));
            int loopEnd = Math.Clamp(SasukeFireLoopEndFrame, loopStart, Math.Max(0, clip.Count - 1));

            // 1. Giai đoạn kết ấn / lấy hơi (frame 1 -> 11) trước khi bắt đầu phun lửa tại frame 12
            if (!_sasukeFireStarted)
            {
                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= clip.FrameTime)
                {
                    _timer -= clip.FrameTime;
                    _frame++;
                    if (_frame >= loopStart)
                    {
                        _frame = loopStart;
                        _timer = 0;
                        _sasukeFireStarted = true;
                        Cue("fire_breath");   // [Âm thanh] lửa bắt đầu phun (sau khi kết ấn xong)
                        _sasukeFireTimer = 0;
                        _sasukeFireTickTimer = 0;
                        _sasukeFireSpawnTick = 0;
                        SpawnFootDust(1.3);
                        int totalFireFrames = Math.Max(1, _cfg.Special1ProjectileFrames);
                        double fireCenterXInit = (FacingRight ? (BodyX + BodyW - 2) : (BodyX + 2)) + (FacingRight ? 1 : -1) * (SasukeFireStartWidth * 0.48);
                        double fireCenterYInit = (BodyTop + BodyH * 0.36) - SasukeFireStartHeight * 0.05;
                        _sasukeFireEffect = new DustEffect(
                            _cfg.Special1ProjectilePrefix, 1, totalFireFrames, 0.045,
                            fireCenterXInit, fireCenterYInit, SasukeFireStartWidth, SasukeFireStartHeight,
                            true, 0, FacingRight, 4,
                            null, FighterState.Idle, 0, 0, loop: true);
                        OnSpawnEffect?.Invoke(_sasukeFireEffect);
                        break;
                    }
                }
                return;
            }

            // 2. Giai đoạn loop tư thế phun lửa từ frame 12 tới frame 20 trong 2.8 giây & kéo dài ngọn lửa Hỏa Độn
            _sasukeFireTimer += dt;

            double loopStepTime = Math.Max(clip.FrameTime, 0.085);
            _timer += dt;
            while (_timer >= loopStepTime)
            {
                _timer -= loopStepTime;
                _frame++;
                if (_frame > loopEnd)
                    _frame = loopStart;
            }
            SetClipImage(clip, _frame);

            // Phóng to và kéo dài luồng lửa Hỏa Độn trước mặt
            double growT = Math.Clamp(_sasukeFireTimer / SasukeFireGrowDuration, 0.0, 1.0);
            double easeGrow = 1.0 - Math.Pow(1.0 - growT, 2.0);
            double pulse = growT >= 1.0 ? Math.Sin(_sasukeFireTimer * 18.0) * 12.0 : 0.0;
            double curW = SasukeFireStartWidth + easeGrow * (SasukeFireMaxWidth - SasukeFireStartWidth) + pulse;
            double curH = SasukeFireStartHeight + easeGrow * (SasukeFireMaxHeight - SasukeFireStartHeight) + pulse * 0.7;

            double dir = FacingRight ? 1 : -1;
            double myCenterX = BodyX + BodyW / 2.0;
            double mouthX = FacingRight ? (BodyX + BodyW - 2) : (BodyX + 2);
            double mouthY = BodyTop + BodyH * 0.36;

            double fireCenterX = mouthX + dir * (curW * 0.48);
            double fireCenterY = mouthY - curH * 0.05;

            _sasukeFireEffect?.UpdateTransform(fireCenterX, fireCenterY, curW, curH, FacingRight);

            Rect fireBox = FacingRight
                ? new Rect(mouthX - 6, fireCenterY - curH * 0.42, curW, curH * 0.84)
                : new Rect(mouthX - curW + 6, fireCenterY - curH * 0.42, curW, curH * 0.84);

            // Gây sát thương đốt liên tục (5 nhịp x 9 dame = 45 dame)
            if (_sasukeFireTickTimer > 0)
                _sasukeFireTickTimer = Math.Max(0, _sasukeFireTickTimer - dt);

            if (Opponent != null && !Opponent.IsDead && fireBox.IntersectsWith(Opponent.Bounds))
            {
                _sasukeFireHasHitTarget = true;
                _skillHasHit = true;

                if (_sasukeFireTickTimer <= 0)
                {
                    _sasukeFireTickTimer = SasukeFireTickInterval;
                    int maxBurnTicks = Math.Max(1, (SasukeFireBreathTotalDamage - SasukeFireFinisherDamage) / SasukeFireTickDamage);

                    if (_sasukeFireBurnTicks < maxBurnTicks)
                    {
                        _sasukeFireBurnTicks++;
                        Opponent.TakeDamage(
                            SasukeFireTickDamage,
                            stunDuration: 0.56,
                            knockdown: false,
                            sourceX: myCenterX,
                            lightHit: true);
                    }
                    else
                    {
                        // Giữ choáng nhẹ trước khoảnh khắc đòn nổ kết thúc hất văng đối thủ
                        Opponent.TakeDamage(
                            0,
                            stunDuration: 0.45,
                            knockdown: false,
                            sourceX: myCenterX,
                            lightHit: true);
                    }

                    // Đẩy nhẹ giữ đối thủ trong vùng lửa đang cháy
                    if (!Opponent.IsDead && Opponent.State == FighterState.Hurt)
                        Opponent._knockbackVelocity = dir * 28.0;
                }
            }

            // 3. Kết thúc sau 2.8s: đối thủ dính chiêu bị bật lùi mạnh và nằm xuống đất, kích hoạt hồi chiêu 3s
            if (_sasukeFireTimer >= SasukeFireBreathDuration)
            {
                if (Opponent != null && !Opponent.IsDead)
                {
                    Rect finisherBox = FacingRight
                        ? new Rect(mouthX - 10, fireCenterY - curH * 0.46, curW + 24, curH * 0.92)
                        : new Rect(mouthX - curW - 14, fireCenterY - curH * 0.46, curW + 24, curH * 0.92);

                    if (finisherBox.IntersectsWith(Opponent.Bounds))
                    {
                        Opponent.TakeDamage(
                            SasukeFireFinisherDamage,
                            stunDuration: KnockdownGroundDuration,
                            knockdown: true,
                            sourceX: myCenterX,
                            isUltimate: true,
                            customKnockbackSpeed: 430.0);

                        if (!Opponent.IsDead && Opponent.State == FighterState.Knockdown)
                        {
                            Opponent.Y -= 2;
                            Opponent._vy = -240;
                        }
                    }
                }

                SpawnFootDust(1.15);
                SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
            }
        }

        // [Phát thêm] Điều hướng chiêu kết hợp S + I (Special2)
        private void UpdateSpecial2(double dt)
        {
            _spinRotate.Angle = 0;

            var clip = _cfg.Special2;
            if (!clip.HasFrames) { SetState(FighterState.Idle); return; }

            if (_sasukeSp2Phase > 0)
            {
                UpdateSasukeSpecial2(dt);
                return;
            }

            if (_sp2Phase == 0)
            {
                UpdateOneShotClip(clip, dt);
                return;
            }

            double dir = FacingRight ? 1 : -1;
            double myCenterX = BodyX + BodyW / 2;

            if (_sp2Phase == 1)
            {
                if ((_frame == 1 || _frame == 3) && _lastHitFrame != _frame && Opponent != null && !Opponent.IsDead)
                {
                    Rect reachBox = FacingRight
                        ? new Rect(BodyX + BodyW - 6, BodyTop - 10, Math.Max(_cfg.AttackReach + 18, _cfg.UltimateReach), BodyH + 20)
                        : new Rect(BodyX - Math.Max(_cfg.AttackReach + 18, _cfg.UltimateReach), BodyTop - 10, Math.Max(_cfg.AttackReach + 18, _cfg.UltimateReach) + 6, BodyH + 20);

                    if (reachBox.IntersectsWith(Opponent.Bounds))
                    {
                        _lastHitFrame = _frame;
                        _skillHasHit = true;

                        int hitDmg = Math.Max(3, _cfg.Special2Damage / 6);
                        Opponent.TakeDamage(hitDmg, stunDuration: 0.55, knockdown: false, sourceX: myCenterX, lightHit: true);
                        _sp2DealtDamage += hitDmg;

                        if (!Opponent.IsDead && Opponent.State != FighterState.Block)
                        {
                            Opponent._isComboLocked = true;
                            Opponent._comboLockTimer = 3.4;
                            Opponent._knockbackVelocity = 0;

                            double lockTargetX = FacingRight
                                ? (BodyX + BodyW + 4 - Opponent.BodyOffsetX)
                                : (BodyX - 4 - Opponent.BodyW - Opponent.BodyOffsetX);
                            Opponent.X = Opponent.ClampStageX(lockTargetX);
                        }
                        else
                        {
                            _skillHasHit = false;
                        }
                    }
                }

                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= clip.FrameTime)
                {
                    _timer -= clip.FrameTime;
                    _frame++;
                    if (_frame >= 5)
                    {
                        if (!_skillHasHit || Opponent == null || Opponent.IsDead)
                        {
                            if (Opponent != null) Opponent._isComboLocked = false;
                            SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
                            return;
                        }

                        _frame = 5;
                        _sp2Phase = 2;
                        _lastHitFrame = -1;
                        break;
                    }
                }
                return;
            }

            if (_sp2Phase == 2)
            {
                if (Opponent != null && !Opponent.IsDead)
                {
                    Opponent._isComboLocked = true;
                    Opponent._comboLockTimer = 3.0;

                    if (_frame == 7 && !_sp2HasLaunched)
                    {
                        _sp2HasLaunched = true;
                        int launchDmg = Math.Max(4, _cfg.Special2Damage / 5);
                        Opponent.TakeDamage(launchDmg, stunDuration: 1.6, knockdown: false, sourceX: myCenterX, launchUp: true);
                        _sp2DealtDamage += launchDmg;

                        if (!Opponent.IsDead)
                        {
                            Opponent._isComboLocked = true;
                            Opponent._comboLockTimer = 3.0;
                            Opponent._knockbackVelocity = dir * 20;
                        }
                    }
                }

                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= clip.FrameTime)
                {
                    _timer -= clip.FrameTime;
                    _frame++;
                    if (_frame >= 10)
                    {
                        if (Opponent == null || Opponent.IsDead)
                        {
                            SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
                            return;
                        }

                        _sp2Phase = 3;
                        _vy = Sp2ChaseUpVelocity;
                        _timer = 0;
                        SpawnFootDust();
                        return;
                    }
                }
                return;
            }

            if (_sp2Phase == 3)
            {
                if (Opponent == null || Opponent.IsDead)
                {
                    _sp2Phase = 5;
                    _frame = Math.Min(11, clip.Count - 1);
                    _vy = 0;
                    return;
                }

                Opponent._isComboLocked = true;
                Opponent._comboLockTimer = 2.5;

                _vy += Gravity * 0.45 * dt;
                Y = Math.Max(15, Y + _vy * dt);

                double desiredX = FacingRight
                    ? (Opponent.BodyX - BodyW - 2 - BodyOffsetX)
                    : (Opponent.BodyX + Opponent.BodyW + 2 - BodyOffsetX);
                X = ClampStageX(X + (desiredX - X) * Math.Min(1.0, 7.5 * dt));

                // Giữ frame nhảy lên của clip Special2 (không dùng clip Jump để tránh sprite nhảy lộn vòng)
                _frame = Math.Min(9, clip.Count - 1);
                SetClipImage(clip, _frame);

                if (Y <= Opponent.Y || _vy >= 0)
                {
                    Y = Math.Max(15, Opponent.Y);
                    _vy = Sp2ExtraRiseSpeed;
                    _sp2Phase = 4;
                    _sp2ExtraRisen = 0;
                    _frame = Math.Min(10, clip.Count - 1);

                    Opponent._vy = 0;
                    Opponent._knockbackVelocity = 0;
                    Opponent._airSuspendTimer = 1.0;
                    Opponent._hasHeldAtApex = true;
                }
                return;
            }

            // [Phát thêm] Đá đối thủ lên trời xong nhảy cao hơn đối thủ một xíu rồi chạy tiếp frame (không xoay vòng)
            if (_sp2Phase == 4)
            {
                if (Opponent == null || Opponent.IsDead)
                {
                    _sp2Phase = 5;
                    _frame = Math.Min(11, clip.Count - 1);
                    _timer = 0;
                    _vy = 0;
                    return;
                }

                Opponent._isComboLocked = true;
                Opponent._comboLockTimer = 2.0;
                Opponent._vy = 0;
                Opponent._airSuspendTimer = 1.0;

                if (_sp2ExtraRisen < Sp2ExtraRiseDistance)
                {
                    double step = Math.Min(Math.Abs(Sp2ExtraRiseSpeed) * dt, Sp2ExtraRiseDistance - _sp2ExtraRisen);
                    Y = Math.Max(15, Y - step);
                    _sp2ExtraRisen += step;
                }

                double hoverX = FacingRight
                    ? (Opponent.BodyX - BodyW * 0.48 - BodyOffsetX)
                    : (Opponent.BodyX + Opponent.BodyW - BodyW * 0.52 - BodyOffsetX);
                X = ClampStageX(X + (hoverX - X) * Math.Min(1.0, 8.0 * dt));

                _frame = Math.Min(10, clip.Count - 1);
                SetClipImage(clip, _frame);

                if (_sp2ExtraRisen >= Sp2ExtraRiseDistance)
                {
                    _sp2Phase = 5;
                    _frame = Math.Min(11, clip.Count - 1);
                    _timer = 0;
                    _vy = 0;
                }
                return;
            }

            if (_sp2HoveringAfterClip)
            {
                if (_sp2AirHoverTimer > 0)
                {
                    _sp2AirHoverTimer = Math.Max(0, _sp2AirHoverTimer - dt);
                    _vy = 0;
                    SetClipImage(clip, clip.Count - 1);
                    return;
                }

                _vy += Gravity * dt;
                Y += _vy * dt;
                if (_cfg.Jump.HasFrames)
                    SetClipImage(_cfg.Jump, _cfg.Jump.Count - 1);

                if (FeetY >= GroundY)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                    SetState(FighterState.Idle);
                }
                return;
            }

            _vy = 0;
            SetClipImage(clip, _frame);

            if (_frame == 12 && !_sp2HasSlammed)
            {
                _sp2HasSlammed = true;
                if (Opponent != null && !Opponent.IsDead)
                {
                    Opponent._isComboLocked = false;
                    Opponent._airSuspendTimer = 0;

                    int slamDmg = Math.Max(10, _cfg.Special2Damage - _sp2DealtDamage);
                    Opponent.TakeDamage(
                        slamDmg,
                        stunDuration: KnockdownGroundDuration,
                        knockdown: true,
                        sourceX: myCenterX,
                        airSlam: true);
                }
            }

            if (Advance(clip.Count, clip.FrameTime, false, dt))
            {
                _sp2HoveringAfterClip = true;
                _sp2AirHoverTimer = Sp2AirHoverDuration;
            }
        }

        // [Phát thêm] Chiêu liên hoàn S + I của Sasuke (Special2 - 23 frames)
        private void UpdateSasukeSpecial2(double dt)
        {
            var clip = _cfg.Special2;
            double dir = FacingRight ? 1 : -1;
            double myCenterX = BodyX + BodyW / 2;

            if (_sasukeSp2Phase == 1)
            {
                if (_frame != _lastAttackSteppedFrame && _frame < 4)
                {
                    _lastAttackSteppedFrame = _frame;
                    X = ClampStageX(X + dir * 2);
                }

                if (_frame == 3 && !_skillHasHit && Opponent != null && !Opponent.IsDead)
                {
                    Rect reachBox = FacingRight
                        ? new Rect(BodyX + BodyW - 6, BodyTop - 10, Math.Max(_cfg.AttackReach + 20, _cfg.UltimateReach), BodyH + 20)
                        : new Rect(BodyX - Math.Max(_cfg.AttackReach + 20, _cfg.UltimateReach), BodyTop - 10, Math.Max(_cfg.AttackReach + 20, _cfg.UltimateReach) + 6, BodyH + 20);

                    if (reachBox.IntersectsWith(Opponent.Bounds))
                    {
                        _skillHasHit = true;
                        int launchDmg = Math.Max(2, (int)Math.Round(_cfg.Special2Damage * 0.07));
                        Opponent.TakeDamage(launchDmg, stunDuration: 2.2, knockdown: false, sourceX: myCenterX, launchUp: true);
                        _sp2DealtDamage += launchDmg;

                        if (!Opponent.IsDead && Opponent.State != FighterState.Block)
                        {
                            Opponent._isComboLocked = true;
                            Opponent._comboLockTimer = 4.5;
                            Opponent._vy = -1080;
                            Opponent._knockbackVelocity = dir * 35;
                        }
                        else
                        {
                            _skillHasHit = false;
                        }
                    }
                }

                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= clip.FrameTime)
                {
                    _timer -= clip.FrameTime;
                    _frame++;
                    if (_frame >= 5)
                    {
                        if (!_skillHasHit || Opponent == null || Opponent.IsDead)
                        {
                            if (Opponent != null) Opponent._isComboLocked = false;
                            SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
                            return;
                        }

                        _frame = 4;
                        _sasukeSp2Phase = 2;
                        _sasukeSp2SubStep = 0;
                        _sasukeSp2Timer = 0.23;
                        return;
                    }
                }
                return;
            }

            if (_sasukeSp2Phase == 2)
            {
                if (Opponent == null || Opponent.IsDead)
                {
                    SetState(IsStandingOnSurface() ? FighterState.Idle : FighterState.Jump);
                    return;
                }

                Opponent._isComboLocked = true;
                Opponent._comboLockTimer = 4.0;

                if (_sasukeSp2SubStep == 0)
                {
                    SetClipImage(clip, 4);
                    _sasukeSp2Timer -= dt;
                    if (_sasukeSp2Timer <= 0)
                    {
                        Opponent._vy = 0;
                        Opponent._knockbackVelocity = 0;
                        Opponent._airSuspendTimer = 2.5;
                        Opponent._hasHeldAtApex = true;

                        _frame = 5;
                        SetClipImage(clip, 5);
                        SpawnSasukeTeleportBlur(X + Width / 2, FeetY, 0.15);

                        _sasukeSp2SubStep = 1;
                        _sasukeSp2Timer = 0.075;
                    }
                    return;
                }

                if (_sasukeSp2SubStep == 1)
                {
                    SetClipImage(clip, 5);
                    _sasukeSp2Timer -= dt;
                    if (_sasukeSp2Timer <= 0)
                    {
                        double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
                        double inFrontX = FacingRight
                            ? (Opponent.BodyX - BodyW - 6 - BodyOffsetX)
                            : (Opponent.BodyX + Opponent.BodyW + 6 - BodyOffsetX);
                        X = ClampStageX(inFrontX);
                        Y = Math.Max(15, Opponent.Y - 26);
                        FacingRight = oppCenterX >= (BodyX + BodyW / 2);
                        _vy = 0;

                        _frame = 5;
                        SetClipImage(clip, 5);

                        _sasukeSp2SubStep = 2;
                        _sasukeSp2Timer = 0.085;
                    }
                    return;
                }

                SetClipImage(clip, 5);
                _sasukeSp2Timer -= dt;
                if (_sasukeSp2Timer <= 0)
                {
                    _sasukeSp2Phase = 3;
                    _frame = 6;
                    _timer = 0;
                    _lastHitFrame = -1;
                    _sasukeSp2HitPauseTimer = 0;
                }
                return;
            }

            if (_sasukeSp2Phase >= 3 && _sasukeSp2Phase <= 5)
            {
                if (Opponent == null || Opponent.IsDead)
                {
                    _sasukeSp2Phase = 7;
                    _frame = 18;
                    _timer = 0;
                    return;
                }

                _vy = 0;
                Opponent._isComboLocked = true;
                Opponent._comboLockTimer = 3.5;
                Opponent._vy = 0;
                Opponent._airSuspendTimer = 2.5;

                if (_sasukeSp2HitPauseTimer > 0)
                {
                    _sasukeSp2HitPauseTimer -= dt;
                    SetClipImage(clip, _frame);
                    if (_sasukeSp2HitPauseTimer <= 0)
                    {
                        _sasukeSp2HitPauseTimer = 0;
                        if (_sasukeSp2Phase == 3)
                        {
                            _sasukeSp2Phase = 4;
                            _frame = 11;
                            _timer = 0;
                            _lastHitFrame = -1;
                        }
                        else if (_sasukeSp2Phase == 4)
                        {
                            _sasukeSp2Phase = 5;
                            _frame = 15;
                            _timer = 0;
                            _lastHitFrame = -1;
                        }
                        else
                        {
                            Opponent._airSuspendTimer = 0;
                            Opponent._airHurtHoldTimer = 0;
                            Opponent._hasHeldAtApex = true;
                            Opponent._vy = 240;

                            double fallStartFeetY = Opponent.FeetY;
                            _sasukeSp2HalfwayFeetY = fallStartFeetY + Math.Max(35, (GroundY - fallStartFeetY) * 0.5);

                            _sasukeSp2Phase = 6;
                            _sasukeSp2SubStep = 0;
                            _frame = 17;
                        }
                    }
                    return;
                }

                int hitFrameIdx = _sasukeSp2Phase == 3 ? 9 : (_sasukeSp2Phase == 4 ? 13 : 16);
                double ratio = _sasukeSp2Phase == 4 ? 0.10 : 0.12;
                int hitDamage = Math.Max(3, (int)Math.Round(_cfg.Special2Damage * ratio));
                int endFrameExclusive = _sasukeSp2Phase == 3 ? 11 : (_sasukeSp2Phase == 4 ? 15 : 18);

                if (_frame == hitFrameIdx && _lastHitFrame != _frame)
                {
                    _lastHitFrame = _frame;
                    Opponent.TakeDamage(hitDamage, stunDuration: 0.6, knockdown: false, sourceX: myCenterX, airHit: true);
                    _sp2DealtDamage += hitDamage;

                    if (!Opponent.IsDead)
                    {
                        Opponent._isComboLocked = true;
                        Opponent._comboLockTimer = 3.5;
                        Opponent._vy = 0;
                        Opponent._airSuspendTimer = 2.5;
                        Opponent._knockbackVelocity = 0;
                        Opponent.X = Opponent.ClampStageX(Opponent.X + dir * 6);
                    }
                }

                SetClipImage(clip, _frame);
                _timer += dt;
                while (_timer >= 0.06)
                {
                    _timer -= 0.06;
                    _frame++;
                    if (_frame >= endFrameExclusive)
                    {
                        _frame = endFrameExclusive - 1;
                        _sasukeSp2HitPauseTimer = SasukeSp2HitPauseDuration;
                        break;
                    }
                }
                return;
            }

            if (_sasukeSp2Phase == 6)
            {
                if (Opponent == null || Opponent.IsDead)
                {
                    _sasukeSp2Phase = 7;
                    _frame = 18;
                    _timer = 0;
                    return;
                }

                _vy = 0;
                Opponent._isComboLocked = true;
                Opponent._comboLockTimer = 2.5;

                if (_sasukeSp2SubStep == 0)
                {
                    SetClipImage(clip, 17);
                    if (Opponent.FeetY >= _sasukeSp2HalfwayFeetY || Opponent.IsStandingOnSurface())
                    {
                        Opponent._vy = 0;
                        Opponent._airSuspendTimer = 2.0;

                        _frame = 5;
                        SetClipImage(clip, 5);
                        SpawnSasukeTeleportBlur(X + Width / 2, FeetY, 0.15);

                        _sasukeSp2SubStep = 1;
                        _sasukeSp2Timer = 0.075;
                    }
                    return;
                }

                if (_sasukeSp2SubStep == 1)
                {
                    SetClipImage(clip, 5);
                    _sasukeSp2Timer -= dt;
                    if (_sasukeSp2Timer <= 0)
                    {
                        double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
                        double behindOffset = (Opponent.BodyW + BodyW) / 2 + 12;
                        double behindX = Opponent.FacingRight
                            ? (oppCenterX - behindOffset - BodyW / 2)
                            : (oppCenterX + behindOffset - BodyW / 2);

                        X = ClampStageX(behindX);
                        Y = Math.Max(15, Opponent.Y - 18);
                        FacingRight = oppCenterX >= (BodyX + BodyW / 2);

                        _frame = 5;
                        SetClipImage(clip, 5);

                        _sasukeSp2SubStep = 2;
                        _sasukeSp2Timer = 0.085;
                    }
                    return;
                }

                SetClipImage(clip, 5);
                _sasukeSp2Timer -= dt;
                if (_sasukeSp2Timer <= 0)
                {
                    double oppCenterX = Opponent.BodyX + Opponent.BodyW / 2;
                    bool opponentOnRight = oppCenterX >= (BodyX + BodyW / 2);
                    FacingRight = opponentOnRight;

                    _sasukeSp2Phase = 7;
                    _frame = 18;
                    _timer = 0;
                    _sasukeSp2HasSlammed = false;
                    _sasukeSp2HoverAfterClip = false;
                }
                return;
            }

            if (_sasukeSp2HoverAfterClip)
            {
                if (_sasukeSp2Timer > 0)
                {
                    _sasukeSp2Timer = Math.Max(0, _sasukeSp2Timer - dt);
                    _vy = 0;
                    SetClipImage(clip, clip.Count - 1);
                    return;
                }

                _vy += Gravity * dt;
                Y += _vy * dt;
                if (_cfg.Jump.HasFrames)
                    SetClipImage(_cfg.Jump, _cfg.Jump.Count - 1);

                if (FeetY >= GroundY)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                    if (Opponent != null)
                        FacingRight = (Opponent.BodyX + Opponent.BodyW / 2) >= (BodyX + BodyW / 2);
                    SetState(FighterState.Idle);
                }
                return;
            }

            _vy = 0;
            SetClipImage(clip, _frame);

            if (_frame == 19 && !_sasukeSp2HasSlammed)
            {
                _sasukeSp2HasSlammed = true;
                if (Opponent != null && !Opponent.IsDead)
                {
                    Opponent._isComboLocked = false;
                    Opponent._airSuspendTimer = 0;

                    int slamDmg = Math.Max(10, _cfg.Special2Damage - _sp2DealtDamage);
                    Opponent.TakeDamage(
                        slamDmg,
                        stunDuration: KnockdownGroundDuration,
                        knockdown: true,
                        sourceX: myCenterX,
                        airSlam: true);
                }
            }

            if (Advance(clip.Count, clip.FrameTime, false, dt))
            {
                _sasukeSp2HoverAfterClip = true;
                _sasukeSp2Timer = SasukeSp2EndAirDelay;
            }
        }

        // [Phát thêm] Tạo bóng mờ frame 6 (sasukedacbiet6.png) tại vị trí cũ khi Sasuke tốc biến
        private void SpawnSasukeTeleportBlur(double centerX, double feetY, double duration)
        {
            if (!_cfg.Special2.HasFrames) return;
            OnSpawnEffect?.Invoke(new DustEffect(
                _cfg.Special2.Prefix, 6, 1, duration,
                centerX, feetY, Width, Height,
                false, _cfg.FootPadding, FacingRight, 0,
                null, FighterState.Idle, 0, 0, false));
        }

        private void UpdateUltimate(double dt)
        {
            if (IsNarutoRasengan)
            {
                if (_frame >= NarutoRasenganTeleportFrame && !_ultHasTeleported)
                {
                    _ultHasTeleported = true;
                    PerformNarutoRasenganTeleport();
                }

                SetClipImage(_cfg.Ultimate, _frame);

                if (Advance(_cfg.Ultimate.Count, _cfg.Ultimate.FrameTime, false, dt))
                    SetState(FighterState.Idle);
                return;
            }

            SetClipImage(_cfg.Ultimate, _frame);

            int chargeFrames = _cfg.UltimateChargeFrames > 0 ? _cfg.UltimateChargeFrames : _cfg.Ultimate.Count / 2;
            if (_frame >= chargeFrames && !_skillHasHit && _ultDashedDistance < _cfg.UltimateDashDistance)
            {
                double dir = FacingRight ? 1 : -1;
                double step = Math.Min(_cfg.UltimateDashSpeed * dt, _cfg.UltimateDashDistance - _ultDashedDistance);
                X = ClampStageX(X + dir * step);
                _ultDashedDistance += step;
            }

            if (Advance(_cfg.Ultimate.Count, _cfg.Ultimate.FrameTime, false, dt))
                SetState(FighterState.Idle);
        }

        private void UpdateOneShotClip(AnimClip clip, double dt)
        {
            if (!clip.HasFrames) { SetState(FighterState.Idle); return; }
            SetClipImage(clip, _frame);
            if (Advance(clip.Count, clip.FrameTime, false, dt))
                SetState(FighterState.Idle);
        }

        private void UpdateHurt(double dt)
        {
            SetClipImage(_cfg.Hurt, _frame);
            Advance(_cfg.Hurt.Count, _cfg.Hurt.FrameTime, _isAirHurt, dt);

            if (_isAirHurt)
            {
                if (_airSuspendTimer > 0)
                {
                    _vy = 0;
                    return;
                }

                if (_airHurtHoldTimer > 0)
                {
                    _airHurtHoldTimer = Math.Max(0, _airHurtHoldTimer - dt);
                    return;
                }

                double prevVy = _vy;
                _vy += Gravity * dt;
                Y += _vy * dt;

                if (!_hasHeldAtApex && prevVy < 0 && _vy >= 0)
                {
                    _vy = 0;
                    _hasHeldAtApex = true;
                    _airHurtHoldTimer = LaunchApexHoldDuration;
                    return;
                }

                if (_vy > 0 && FeetY >= GroundY)
                {
                    Y = GroundY - Height + _cfg.FootPadding;
                    _vy = 0;
                    _isAirHurt = false;
                    _hasHeldAtApex = false;
                    _knockbackVelocity = 0;
                    SetState(FighterState.Idle);
                }
                return;
            }

            _stateHoldTimer += dt;
            if (_stateHoldTimer >= _hurtDuration)
                SetState(FighterState.Idle);
        }

        private void UpdateKnockdown(double dt)
        {
            bool onGround;
            if (FeetY < GroundY)
            {
                _vy += Gravity * dt;
                Y += _vy * dt;
                onGround = FeetY >= GroundY;
            }
            else
            {
                onGround = true;
            }

            if (onGround)
            {
                Y = GroundY - Height + _cfg.FootPadding;
                _vy = 0;
                if (_slamDustOnLand)
                {
                    _slamDustOnLand = false;
                    SpawnFootDust(1.45);
                }
                _stateHoldTimer += dt;
            }

            SetClipImage(_cfg.Knockdown, _frame);
            bool finishedAnim = Advance(_cfg.Knockdown.Count, _cfg.Knockdown.FrameTime, false, dt);

            if (finishedAnim && onGround && _stateHoldTimer >= _hurtDuration && !_isComboLocked)
                SetState(_cfg.GetUp.HasFrames ? FighterState.GetUp : FighterState.Idle);
        }

        private void UpdateDead(double dt)
        {
            UpdateKnockback(dt);
            if (FeetY < GroundY) { _vy += Gravity * dt; Y += _vy * dt; }
            else Y = GroundY - Height + _cfg.FootPadding;

            var deadClip = _cfg.Knockdown.HasFrames ? _cfg.Knockdown : _cfg.Hurt;
            SetClipImage(deadClip, _frame);
            Advance(deadClip.Count, 0.14, false, dt);
        }

        private void SpawnShuriken()
        {
            Cue("shuriken_throw");   // [Âm thanh] đúng lúc phi tiêu rời tay
            double spawnX = FacingRight ? (BodyX + BodyW) : (BodyX - 30);
            var proj = new Projectile(this, ShurikenPrefix, spawnX, BodyTop + 20, 30, 30, 600, _cfg.ThrowDamage, FacingRight, 5, 0.05);
            OnSpawnProjectile?.Invoke(proj);

            // Nếu đang bật Ảnh Phân Thân Hội Đồng -> mỗi phân thân còn sống ném thêm 1 phi tiêu
            if (GetCloneTransforms != null)
            {
                int cloneDamage = Math.Max(4, (int)Math.Round(_cfg.ThrowDamage * 0.7));
                foreach (var clone in GetCloneTransforms())
                {
                    double cloneBodyX = clone.X + BodyOffsetX;
                    double cloneFeetY = clone.Y + Height - _cfg.FootPadding;
                    double cloneBodyTop = cloneFeetY - (_cfg.BodyHeight * MiniScaleFactor);
                    double cloneSpawnX = clone.FacingRight ? (cloneBodyX + BodyW) : (cloneBodyX - 30);

                    var cloneProj = new Projectile(
                        this, ShurikenPrefix, cloneSpawnX, cloneBodyTop + 20,
                        30, 30, 600, cloneDamage, clone.FacingRight, 5, 0.05);
                    OnSpawnProjectile?.Invoke(cloneProj);
                }
            }
        }

        private bool Advance(int count, double time, bool loop, double dt)
        {
            if (count <= 1) return true;
            _timer += dt;
            while (_timer >= time)
            {
                _timer -= time;
                _frame++;
                if (loop) _frame %= count;
                else if (_frame >= count)
                {
                    _frame = count - 1;
                    return true;
                }
            }
            return false;
        }

        private bool TryUseChakra(double cost)
        {
            if (Chakra < cost) return false;
            Chakra = Math.Max(0, Chakra - cost);
            return true;
        }

        private void SetState(FighterState s)
        {
            if (s != State) OnStateChanged?.Invoke(State, s);   // [Âm thanh]
            if (s == FighterState.Attack) _swingCuedStage = -1;   // [Âm thanh]
            if ((State == FighterState.Special1 || (State == FighterState.CrouchAttack && _isToadSummonSJ))
            && s != FighterState.Special1)
            {
                _special1CooldownTimer = _isSasukeFireBreath ? SasukeSpecial1Cooldown : Special1Cooldown;
            }

            if (State == FighterState.Special2 && s != FighterState.Special2)
            {
                _special2CooldownTimer = Special2Cooldown;
                if (Opponent != null) Opponent._isComboLocked = false;
            }

            if (State == FighterState.Ultimate && s != FighterState.Ultimate)
                _ultCooldownTimer = UltCooldown;

            if (State == FighterState.Transform && s != FighterState.Transform)
                _transformCooldownTimer = TransformCooldown;

            if ((State == FighterState.Throw || State == FighterState.JumpThrow) &&
                s != FighterState.Throw && s != FighterState.JumpThrow)
            {
                if (_consecutiveThrows >= MaxConsecutiveThrows)
                {
                    _throwCooldownTimer = ThrowCooldown;
                    _consecutiveThrows = 0;
                }
                else
                {
                    _throwComboResetTimer = ThrowCooldown;
                }
            }

            if (s == FighterState.Dead)
            {
                _guardVisibleTimer = 0;
                _isComboLocked = false;
            }

            if (s == FighterState.Dash || s == FighterState.Ultimate || s == FighterState.Special1 || s == FighterState.Special2 || s == FighterState.Transform)
            {
                _knockbackVelocity = 0;
                _pendingKnockbackVelocity = 0;
                _knockbackDelayTimer = 0;
                _pendingKnockdownAfterDelay = false;
            }

            if (s != FighterState.Hurt)
            {
                _isAirHurt = false;
                _airHurtHoldTimer = 0;
                _hasHeldAtApex = false;
            }

            if (s != FighterState.Knockdown)
                _slamDustOnLand = false;

            if (s != FighterState.Jump && s != FighterState.JumpAttack && s != FighterState.Hurt && s != FighterState.Special2
                && !(_isToadSummonSJ && _toadPhase == 2))
                _airSuspendTimer = 0;

            _isToadSummonSJ = false;
            _toadPhase = 0;
            _toadJumpTraveled = 0;
            _toadHitEnemy = false;
            _toadEffectSpawned = false;

            _isSasukeFireBreath = s == FighterState.Special1
                && _cfg.Special1.Prefix.StartsWith("Sasuke/", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(_cfg.Special1ProjectilePrefix);
            _sasukeFireStarted = false;
            _sasukeFireTimer = 0;
            _sasukeFireTickTimer = 0;
            _sasukeFireSpawnTick = 0;
            _sasukeFireFrame = 0;
            _sasukeFireBurnTicks = 0;
            _sasukeFireHasHitTarget = false;
            _sasukeFireEffect?.Finish();
            _sasukeFireEffect = null;

            _spinRotate.Angle = 0;
            bool isSasukeSp2 = s == FighterState.Special2 && _cfg.Special2.Count >= 23;
            bool isNarutoSp2 = s == FighterState.Special2 && _cfg.Special2.Count >= 15 && !isSasukeSp2;

            _sp2Phase = isNarutoSp2 ? 1 : 0;
            _sp2ExtraRisen = 0;
            _sp2DealtDamage = 0;
            _sp2HasLaunched = false;
            _sp2HasSlammed = false;
            _sp2HoveringAfterClip = false;
            _sp2AirHoverTimer = 0;

            _sasukeSp2Phase = isSasukeSp2 ? 1 : 0;
            _sasukeSp2SubStep = 0;
            _sasukeSp2Timer = 0;
            _sasukeSp2HitPauseTimer = 0;
            _sasukeSp2HalfwayFeetY = 0;
            _sasukeSp2HasSlammed = false;
            _sasukeSp2HoverAfterClip = false;

            _transformStage = 0;
            _transformChargeTimer = 0;

            _isTeleportAnim = false;
            State = s;
            _frame = 0;
            _timer = 0;
            _currentFile = "";
            _stateHoldTimer = 0;
            _lastHitFrame = -1;
            _lastAttackSteppedFrame = -1;
            _queuedNextAttackStage = false;
            _hasSpawnedSkillObj = false;
            _skillHasHit = false;
            _ultDashedDistance = 0;
            _ultHasTeleported = false;
            _dashedDistance = 0;

            if (s == FighterState.Ultimate && IsNarutoRasengan)
            {
                _frame = NarutoRasenganStartFrame;
            }

            if (s == FighterState.Attack)
            {
                GetAttackStageRange(_attackComboStage, out int startFrame, out _, out _);
                _frame = startFrame;
            }
            else if (s != FighterState.Idle && s != FighterState.Run)
            {
                _attackComboStage = 0;
                _attackComboResetTimer = 0;
            }

            if (s == FighterState.Dash && _cfg.DashEffect is { HasFrames: true } dashFx)
                SpawnEffect(dashFx, FighterState.Dash);
            else if (s == FighterState.Ultimate && _cfg.UltimateBackEffect is { HasFrames: true } ultFx)
                SpawnEffect(ultFx, FighterState.Ultimate);
        }

        private void SpawnEffect(EffectConfig fx, FighterState activeState)
        {
            double dir = FacingRight ? 1 : -1;
            double centerX = X + Width / 2 + fx.OffsetX * dir;
            double targetY = (fx.IsCenterY ? (Y + Height / 2) : FeetY) + fx.OffsetY;

            var effect = new DustEffect(
                fx.Prefix, fx.Start, fx.Frames, fx.FrameTime,
                centerX, targetY, fx.Width, fx.Height,
                fx.IsCenterY, fx.GroundOffsetY,
                FacingRight, fx.ZIndex,
                fx.FollowOwner ? this : null, activeState, fx.OffsetX, fx.OffsetY, fx.Loop);

            OnSpawnEffect?.Invoke(effect);
        }

        private void SetClipImage(AnimClip clip, int frameIndex)
        {
            if (!clip.HasFrames) return;
            _currentOffsetY = clip.GetOffsetY(frameIndex);
            string f = clip.GetFile(frameIndex);
            if (f == _currentFile) return;
            _currentFile = f;
            Sprite.Source = ImageCache.Get(f);
        }

        // [Phát thêm] Hỗ trợ chiêu S + U (Cửu Vĩ Chưởng) của Naruto
        internal Key BlockKey => _block;
        internal Key ThrowKey => _throw;
        internal Key ThrowAltKey => _throwAlt;
        internal void SetFacing(bool facingRight) => FacingRight = facingRight;
        internal bool ConsumeChakra(double cost) => TryUseChakra(cost);
        internal void NotifyLowChakra() => OnNotEnoughChakra?.Invoke();
        internal void EnterBeastBeamState() => SetState(FighterState.BeastBeam);
        internal void ExitBeastBeamState()
        {
            if (State == FighterState.BeastBeam)
                SetState(FighterState.Idle);
        }

        // [Phát thêm] Hỗ trợ chiêu W + I (TransformSkill) của Sasuke
        internal Key UpKey => _up;
        internal Key UltKey => _ult;
        internal Key UltAltKey => _ultAlt;
        internal double TransformCost => TransformChakraCost;
        internal double TransformCooldownRemaining => _transformCooldownTimer;
        internal bool IsComboLocked => _isComboLocked;
        internal double BodyWidth => BodyW;
        internal double BodyCenterX => BodyX + BodyW / 2.0;
        internal double FeetPositionY => FeetY;
        internal double BaseFootPadding => _cfg.FootPadding;

        internal void EnterTransformState() => SetState(FighterState.Transform);
        internal void ExitTransformState()
        {
            if (State == FighterState.Transform)
                SetState(FighterState.Idle);
        }

        internal void SetFlipDirection(bool facingRight) => _flip.ScaleX = facingRight ? 1 : -1;

        internal void SetBodyCenterX(double centerX)
        {
            X = ClampStageX(centerX - BodyW / 2.0 - BodyOffsetX);
        }

        internal void SetFeetY(double feetY)
        {
            double clampedFeetY = Math.Min(GroundY, Math.Max(60.0, feetY));
            Y = clampedFeetY - Height + _cfg.FootPadding;
        }

        internal void SetComboLock(double duration)
        {
            _isComboLocked = duration > 0;
            _comboLockTimer = Math.Max(0, duration);
            if (duration > 0) _knockbackVelocity = 0;
        }

        internal void SetAirSuspend(double duration)
        {
            _airSuspendTimer = Math.Max(0, duration);
            if (duration > 0) _vy = 0;
        }

        internal void ForceSlamVelocity(double downSpeed)
        {
            _vy = Math.Max(_vy, downSpeed);
        }

        internal void BreakGuardIfBlocking(double sourceX)
        {
            if (State == FighterState.Block)
            {
                Guard = 0;
                ApplyKnockback(sourceX, BodyCenterX, HitKnockbackSpeed * 0.5);
                SetState(FighterState.Hurt);
                _hurtDuration = 0.25;
            }
        }

        internal void SpawnSkillEffect(DustEffect effect) => OnSpawnEffect?.Invoke(effect);
        // [MỚI] Gán trực tiếp một mức HP mới (dùng cho Hoán đổi HP)
        internal void SetHpDirect(int targetHp)
        {
            Hp = Math.Clamp(targetHp, 1, 300);
            Draw();
        }

        // [MỚI] Cộng hoặc trừ một lượng HP (dùng cho Hồi máu / Mì siêu cay)
        internal void ChangeHpBy(int delta)
        {
            Hp = Math.Clamp(Hp + delta, 1, 300);
            Draw();
        }
        public void KnockdownAndQuickGetUp(double sourceX, double lieDuration = 0.35, double knockbackSpeed = 50)
        {
            if (IsDead) return;
            double myCenterX = BodyX + BodyW / 2;
            ApplyKnockback(sourceX, myCenterX, knockbackSpeed);
            if (_cfg.Knockdown.HasFrames)
            {
                SetState(FighterState.Knockdown);
                _hurtDuration = lieDuration;
            }
            else
            {
                SetState(FighterState.Hurt);
                _hurtDuration = lieDuration;
            }
        }

        protected void Draw()
        {
            double miniScale = MiniScaleFactor;
            _miniScale.ScaleX = miniScale;
            _miniScale.ScaleY = miniScale;
            _miniScale.CenterX = 0;
            _miniScale.CenterY = (Height * 0.5) - _cfg.FootPadding;

            Canvas.SetLeft(Sprite, X);
            Canvas.SetTop(Sprite, Y + _currentOffsetY);
            _flip.ScaleX = FacingRight ? 1 : -1;

            if (NameTag != null && NameTag.Visibility == Visibility.Visible && !IsPropHiding)
            {
                double tagWidth = NameTag.ActualWidth > 0 ? NameTag.ActualWidth : (_displayName.Length * 7.5 + 14);
                double tagHeight = NameTag.ActualHeight > 0 ? NameTag.ActualHeight : 20;
                double centerX = BodyX + BodyW / 2.0;

                Canvas.SetLeft(NameTag, centerX - tagWidth / 2.0);
                Canvas.SetTop(NameTag, BodyTop + _currentOffsetY - tagHeight - 20);
            }
        }
    }
}