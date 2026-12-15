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
using SoundManager = BleachVsNarutoMini.Engine.SoundManager;   // [Âm thanh]

namespace BleachVsNarutoMini.UI
{
    //  CỬA SỔ CHÍNH (ghép tất cả lại)
    //  Chú thích: [MỚI] = phần thêm vào, [SỬA] = phần sửa nhẹ so với bản cũ
    public class GameWindow : Window
    {
        public Canvas MapLayer { get; private set; }
        public Canvas GameCanvas { get; private set; }
        private Grid _cameraLayer;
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
        private readonly VolumeControl _volumeControl = new VolumeControl();   // [Âm thanh] nút chỉnh âm lượng
        private const string BgMusic = "back_ground_music.wav";                // [Âm thanh] nhạc nền, chạy liền mạch từ menu đến trận đấu
        private DispatcherTimer _demoTimer;
        private double _maxHealth = 300;

        // [SỬA] Đổi kiểu sang Fighter để P1/P2 có thể là Naruto hoặc Sasuke tùy lựa chọn
        private Entities.Fighter player1;
        private Entities.Fighter player2;
        private readonly List<Entities.Projectile> _projectiles = new();
        private readonly List<Entities.DustEffect> _effects = new(); // [Phát thêm] Danh sách hiệu ứng bụi đang chạy trên sân

        private TimeSpan _lastRender;
        private double _matchElapsed; // [Phát thêm] Bộ đếm thời gian trận cho chiêu S + U của Naruto
        private bool _p1BeastWasActive, _p2BeastWasActive;   // [Âm thanh] theo dõi chiêu Cửu Vĩ Chưởng
        private bool _running;
        private int _shownHp1 = -1, _shownHp2 = -1;
        private double p1Health = 300;
        private double p2Health = 300;

        // [MỚI] Đồng hồ đếm ngược
        private double _timeLeft;
        private int _shownTime = -1;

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

            Title = "PVP Game";
            InputMethod.SetIsInputMethodEnabled(this, false);
            ResizeMode = ResizeMode.CanResize;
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
            _cameraLayer.Children.Add(GameCanvas);

            Hud = new HudView { Visibility = Visibility.Collapsed };
            _screenHost = new ContentControl();

            root.Children.Add(_cameraLayer);
            root.Children.Add(Hud);
            root.Children.Add(_screenHost);
            root.Children.Add(_volumeControl);        // [Âm thanh] luôn nằm trên cùng

            Content = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = root
            };

            CurrentMap = MapLibrary.Get(SelectedMap);
            MapRenderer.Draw(MapLayer, CurrentMap);



            // [Âm thanh] Nạp sẵn mọi tiếng động vào bộ nhớ để phát tức thì, khớp với chuyển động
            SoundManager.PreloadFolder(BgMusic);

            ShowMenu();
        }

        // HOẠT ĐỘNG CỦA NHÂN VẬT
        private void StartLoop()
        {
            _lastRender = TimeSpan.Zero;
            _matchElapsed = 0; // [Phát thêm]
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

        private void OnRendering(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs)e).RenderingTime;
            if (_lastRender == TimeSpan.Zero) { _lastRender = now; return; }

            double dt = (now - _lastRender).TotalSeconds;
            if (dt <= 0) return;              // WPF đôi khi báo trùng một khung
            _lastRender = now;
            if (dt > 0.05) dt = 0.05;         // tránh nhân vật "nhảy vọt" khi bị khựng
            _matchElapsed += dt;              // [Phát thêm]

            if (player1 == null || player2 == null) return;

            // [Phát thêm] Xử lý chiêu S + U (Cửu Vĩ Chưởng) cho Naruto
            bool p1Beast = UpdateNarutoBeastSkill(player1, player2, true, dt);
            bool p2Beast = UpdateNarutoBeastSkill(player2, player1, false, dt);

            // [Âm thanh] Cửu Vĩ Chưởng: phát tiếng gồng khi chiêu vừa bắt đầu
            if (p1Beast && !_p1BeastWasActive) SoundManager.PlaySfx("beast_charge.wav");
            if (p2Beast && !_p2BeastWasActive) SoundManager.PlaySfx("beast_charge.wav");
            _p1BeastWasActive = p1Beast;
            _p2BeastWasActive = p2Beast;

            if (!p1Beast) player1.UpdateLogic(dt);
            if (!p2Beast) player2.UpdateLogic(dt);
            if (!p1Beast) player1.TryHit(player2);
            if (!p2Beast) player2.TryHit(player1);
            UpdateCamera(dt);
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var proj = _projectiles[i];
                var target = proj.Owner == player1 ? (Entities.Fighter)player2 : player1;
                proj.Update(dt, proj.Owner, target, CurrentMap.Obstacles, MapLibrary.Width, false);

                if (!proj.IsActive)
                {
                    // [Âm thanh] Phi tiêu biến mất khi còn trong sân thì coi như đã trúng mục tiêu
                    double px = Canvas.GetLeft(proj.Sprite);
                    if (!double.IsNaN(px) && px > 0 && px < MapLibrary.Width - 30)
                        SoundManager.PlaySfx("shuriken_hit.wav");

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
            UpdateChakra(player1.Chakra, player2.Chakra, player1.MaxChakra);
            UpdateGuard(player1.Guard, player2.Guard, player1.MaxGuard, player1.ShowGuardBar, player2.ShowGuardBar); // [Phát thêm] Cập nhật thanh chống đỡ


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

            // [SỬA] Tên người thắng lấy theo nhân vật đã chọn; truyền null nghĩa là HÒA
            if (player1.IsDead && player2.IsDead) ShowGameOver(null);
            else if (player1.IsDead) ShowGameOver(PlayerLabel(2, SelectedP2));
            else if (player2.IsDead) ShowGameOver(PlayerLabel(1, SelectedP1));
            // [MỚI] Hết giờ: ai còn nhiều máu hơn thì thắng, bằng nhau thì hòa
            // [Phát thêm] Chỉ xét hết giờ khi không phải chế độ Vô hạn (MatchSeconds > 0)
            else if (MatchSeconds > 0 && _timeLeft <= 0)
            {
                if (player1.Hp > player2.Hp) ShowGameOver(PlayerLabel(1, SelectedP1));
                else if (player2.Hp > player1.Hp) ShowGameOver(PlayerLabel(2, SelectedP2));
                else ShowGameOver(null);
            }

        }

        // [Phát thêm] Điều khiển chiêu S + U cho Naruto (cả P1 lẫn P2)
        private bool UpdateNarutoBeastSkill(Entities.Fighter self, Entities.Fighter target, bool isP1, double dt)
        {
            if (self is not Entities.Naruto naruto) return false;
            bool facingRight = (self.X + self.Width / 2.0) <= (target.X + target.Width / 2.0);
            Key keyS = isP1 ? Key.S : Key.Down;
            Key keyU = isP1 ? Key.U : Key.D4;
            naruto.BeastSkill.TryTriggerFromInput(keyS, keyU, facingRight, _matchElapsed);
            return naruto.BeastSkill.Update(dt, target);
        }

        public void ShowMenu()
        {
            StopDemo();
            StopLoop();
            ResetCamera();
            Hud.Visibility = Visibility.Collapsed;
            GameCanvas.Children.Clear();
            _projectiles.Clear();
            _effects.Clear();

            SoundManager.PlayMusic(BgMusic);         // [Âm thanh] nhạc nền (đang phát sẵn thì không phát lại từ đầu)
            _volumeControl.MoveTo(top: true);        // [Âm thanh] nút âm lượng ở góc trên
            var titleView = new TitleView();
            titleView.PlayClicked += ShowCharacterSelect;
            _screenHost.Content = titleView;
        }

        public void ShowCharacterSelect()
        {
            SoundManager.PlayMusic(BgMusic);         // [Âm thanh] nhạc nền khi chọn tướng
            var charView = new CharacterSelectView(SelectedP1, SelectedP2, P1CustomName, P2CustomName);
            charView.BackClicked += ShowMenu;
            charView.NextClicked += (p1, p2, p1Name, p2Name) =>
            {
                SelectedP1 = p1;
                SelectedP2 = p2;
                P1CustomName = p1Name;
                P2CustomName = p2Name;
                ShowMapSelect();
            };
            _screenHost.Content = charView;
        }

        public void ShowMapSelect()
        {
            SoundManager.PlayMusic(BgMusic);         // [Âm thanh] nhạc nền khi chọn bản đồ
            var mapView = new MapSelectView(SelectedMap, MatchSeconds);
            mapView.BackClicked += ShowCharacterSelect;
            mapView.StartBattleClicked += (map, seconds) =>
            {
                SelectedMap = map;
                MatchSeconds = seconds;
                StartGame();
            };
            _screenHost.Content = mapView;
        }

        public void StartGame()
        {
            StopDemo();
            ResetCamera();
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
            UpdateHud(p1Health, p2Health, _maxHealth);
            UpdateChakra(200, 200, 200);                                          // [MỚI] [Phát thêm] Đồng bộ mức Chakra khởi điểm 200
            UpdateGuard(45, 45, 45); // [Phát thêm] Khởi tạo thanh chống đỡ đầy 45/45

            // [MỚI] Đặt lại đồng hồ và HUD cho trận mới
            _shownHp1 = -1;
            _shownHp2 = -1;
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

            // [Âm thanh] Nhạc trận đấu + tiếng động theo hành động của nhân vật
            SoundManager.PlayMusic(BgMusic);
            _volumeControl.MoveTo(top: false);       // [Âm thanh] vào trận: chuyển nút xuống góc dưới, tránh thanh máu
            HookFighterSounds(player1);
            HookFighterSounds(player2);

            // [Phát thêm] Gắn các layer hiệu ứng chiêu S + U của Naruto lên GameCanvas
            if (player1 is Entities.Naruto n1) n1.BeastSkill.AttachToCanvas(GameCanvas, MapLibrary.Width, n1.GroundY);
            if (player2 is Entities.Naruto n2) n2.BeastSkill.AttachToCanvas(GameCanvas, MapLibrary.Width, n2.GroundY);

            _p1BeastWasActive = false;
            _p2BeastWasActive = false;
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
            n.OnSpawnProjectile += AddProjectile;
            n.OnSpawnEffect += AddEffect; // [Phát thêm] Lắng nghe hiệu ứng bụi của Naruto
            return n;
        }

        // "PLAYER 1 - Naruto"
        private static string PlayerName(int index, string characterId)
        {
            return "PLAYER " + index + " - " + CharacterSelectView.DisplayName(characterId);
        }

        // "PLAYER 1 (NARUTO)" 
        private static string PlayerLabel(int index, string characterId)
        {
            return "PLAYER " + index + " (" + CharacterSelectView.DisplayName(characterId).ToUpper() + ")";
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

        // [Âm thanh] Gắn tiếng động cho một nhân vật
        private void HookFighterSounds(Entities.Fighter f)
        {
            f.OnStateChanged += (oldState, newState) => PlayStateSound(f, oldState, newState);
            f.OnSound += name => SoundManager.PlaySfx(name + ".wav");   // swing, shuriken_throw, fire_breath: phát đúng khung hình
            f.OnDamaged += (amount, isUltimate, lightHit) => PlayHitSound(f, amount, isUltimate, lightHit);
            f.OnBlockedHit += guardBroken =>
                SoundManager.PlaySfx(guardBroken ? "guard_break.wav" : "block.wav");
            // Tốc biến gọi hiệu ứng 2 lần (đi và đến) nên chặn lặp trong 250ms
            f.OnTeleport += () => SoundManager.PlaySfx("teleport.wav", 1.0, 250);
        }

        // [Âm thanh] Mỗi khi nhân vật đổi trạng thái thì phát tiếng tương ứng.
        // Muốn đổi tên file hoặc bỏ một tiếng thì sửa ở đây.
        private static void PlayStateSound(Entities.Fighter f, Entities.FighterState oldState, Entities.FighterState state)
        {
            bool isNaruto = f is Entities.Naruto;

            switch (state)
            {
                // Đánh thường (combo) phát tiếng "swing" từ Fighter đúng lúc vung đòn; ở đây chỉ còn đòn trên không và đòn ngồi
                case Entities.FighterState.JumpAttack:
                case Entities.FighterState.CrouchAttack:
                    SoundManager.PlaySfx("swing.wav"); break;

                case Entities.FighterState.Jump:
                    // Chỉ phát khi nhảy từ mặt đất (tránh phát nhầm khi rơi sau đòn trên không)
                    if (oldState == Entities.FighterState.Idle || oldState == Entities.FighterState.Run)
                        SoundManager.PlaySfx("jump.wav");
                    break;

                case Entities.FighterState.Dash:
                    SoundManager.PlaySfx("dash.wav"); break;

                // Ném phi tiêu: tiếng phát từ Fighter đúng lúc phi tiêu rời tay (không phát ở đây)

                case Entities.FighterState.Special1:      // Naruto: triệu hồi cóc (cóc hiện ngay lúc đầu). Sasuke: tiếng phun lửa phát từ Fighter lúc lửa bắt đầu
                    if (isNaruto) SoundManager.PlaySfx("toad_summon.wav");
                    break;

                case Entities.FighterState.Special2:      // Naruto: liên hoàn trên không, Sasuke: liên hoàn
                    SoundManager.PlaySfx(isNaruto ? "air_combo.wav" : "combo_swing.wav"); break;

                case Entities.FighterState.Ultimate:      // gồng Rasengan / Chidori
                    SoundManager.PlaySfx(isNaruto ? "rasengan_charge.wav" : "chidori_charge.wav"); break;

                case Entities.FighterState.Transform:
                    SoundManager.PlaySfx("transform.wav"); break;

                case Entities.FighterState.BeastBeam:
                    SoundManager.PlaySfx("beast_beam.wav"); break;

                case Entities.FighterState.Dead:
                    SoundManager.PlaySfx("ko.wav"); break;

                case Entities.FighterState.Idle:
                case Entities.FighterState.Run:
                    // Từ trên không xuống đất thì phát tiếng đáp đất
                    if (oldState == Entities.FighterState.Jump ||
                        oldState == Entities.FighterState.JumpAttack ||
                        oldState == Entities.FighterState.JumpThrow)
                        SoundManager.PlaySfx("land.wav");
                    break;
            }
        }

        // [Âm thanh] Tiếng trúng đòn: phụ thuộc đòn nhẹ hay nặng và ai là người tung chiêu
        private static void PlayHitSound(Entities.Fighter victim, int amount, bool isUltimate, bool lightHit)
        {
            var attacker = victim.Opponent;

            if (isUltimate)
            {
                if (attacker is Entities.Naruto)
                {
                    SoundManager.PlaySfx("rasengan_hit.wav");
                    SoundManager.PlaySfx("explosion.wav");
                }
                else if (attacker is Entities.Sasuke)
                {
                    SoundManager.PlaySfx("chidori_hit.wav");
                }
                else
                {
                    SoundManager.PlaySfx("hit_heavy.wav");
                }
                return;
            }

            SoundManager.PlaySfx(lightHit || amount < 10 ? "hit_light.wav" : "hit_heavy.wav");
        }

        // [SỬA] winnerName = null nghĩa là HÒA
        public void ShowGameOver(string winnerName)
        {
            StopDemo();
            StopLoop(); // Dừng nhân vật khi có người thắng
            // [Âm thanh] Nhạc nền vẫn tiếp tục khi kết thúc trận (muốn dừng nhạc thì thêm: SoundManager.StopMusic();)

            var over = new GameOverView(winnerName);
            over.ReplayClicked += StartGame;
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
        public void UpdateGuard(double p1Guard, double p2Guard, double maxGuard = 45, bool showP1 = false, bool showP2 = false)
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
                ToggleFullScreen();
                return;
            }

            // [Âm thanh] Phím M: tắt/bật tiếng (không tác dụng khi đang gõ tên trong ô nhập)
            if (key == Key.M && Keyboard.FocusedElement is not TextBox)
            {
                SoundManager.ToggleMute();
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
        private bool CheckCollision(Image img1, Image img2)
        {

            Rect hitbox1 = new Rect(Canvas.GetLeft(img1), Canvas.GetTop(img1), img1.Width, img1.Height);

            Rect hitbox2 = new Rect(Canvas.GetLeft(img2), Canvas.GetTop(img2), img2.Width, img2.Height);

            return hitbox1.IntersectsWith(hitbox2);
        }
    }
}