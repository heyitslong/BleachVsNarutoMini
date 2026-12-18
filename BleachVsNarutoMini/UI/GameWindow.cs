using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using SoundManager = BleachVsNarutoMini.Engine.SoundManager;

namespace BleachVsNarutoMini.UI
{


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


        public string SelectedP1 { get; private set; }
        public string SelectedP2 { get; private set; }
        public string SelectedMap { get; private set; }
        public string P1CustomName { get; private set; } = "PLAYER 1";
        public string P2CustomName { get; private set; } = "PLAYER 2";


        public int MatchSeconds { get; set; }


        public event Action<string, string, string>? GameStarted;

        public bool DemoMode { get; set; }

        private readonly ContentControl _screenHost;
        private readonly VolumeControl _volumeControl = new VolumeControl();
        private const string BgMusic = "back_ground_music.wav";
        private DispatcherTimer? _demoTimer;
        private double _maxHealth = 300;


        private Entities.Fighter player1 = null!;
        private Entities.Fighter player2 = null!;
        private readonly List<Entities.Projectile> _projectiles = new();
        private readonly List<Entities.DustEffect> _effects = new();

        private TimeSpan _lastRender;
        private double _matchElapsed;

        private bool _running;
        private int _shownHp1 = -1, _shownHp2 = -1;


        private double _timeLeft;
        private int _shownTime = -1;

        private const int WinsRequired = 2;
        private int _p1Wins;
        private int _p2Wins;
        private int _currentRound = 1;
        private bool _roundTransitioning;
        private double _roundTransitionTimer;


        private readonly Border _roundBanner;
        private readonly TextBlock _roundBannerText;


        public GameWindow()
        {
            DemoMode = false;
            MatchSeconds = 60;
            SelectedP1 = "Naruto";
            SelectedP2 = "Sasuke";
            SelectedMap = "Arena1";

            Title = "Animatch";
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

            _roundBannerText = new TextBlock
            {
                FontFamily = UiKit.DisplayFont,
                FontSize = 36,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xD5, 0x4F)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 2, Opacity = 1 }
            };
            _roundBanner = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xB8, 0x0D, 0x0B, 0x14)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xB3, 0x00)),
                BorderThickness = new Thickness(0, 3, 0, 3),
                Padding = new Thickness(24, 14, 24, 14),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = _roundBannerText
            };

            Panel.SetZIndex(_roundBanner, 15);
            Panel.SetZIndex(_volumeControl, 30);

            root.Children.Add(_cameraLayer);
            root.Children.Add(Hud);
            root.Children.Add(_roundBanner);
            root.Children.Add(_screenHost);
            root.Children.Add(_volumeControl);


            Content = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = root
            };

            CurrentMap = MapLibrary.Get(SelectedMap);
            MapRenderer.Draw(MapLayer, CurrentMap);


            SoundManager.PreloadFolder(BgMusic);

            ShowMenu();
        }


        private void StartLoop()
        {
            _lastRender = TimeSpan.Zero;
            _matchElapsed = 0;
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

            const double stageW = MapLibrary.Width;
            const double stageH = MapLibrary.Height;
            const double minZoom = 1.0;
            const double maxZoom = 1.32;


            double p1CenterX = player1.X + player1.Width / 2.0;
            double p2CenterX = player2.X + player2.Width / 2.0;
            double p1CenterY = player1.Y + player1.Height / 2.0;
            double p2CenterY = player2.Y + player2.Height / 2.0;

            double distanceX = Math.Abs(p1CenterX - p2CenterX);
            double distanceY = Math.Abs(p1CenterY - p2CenterY);


            double effectiveDist = Math.Max(distanceX, distanceY * 1.4);
            double t = Math.Clamp((effectiveDist - 180.0) / (680.0 - 180.0), 0.0, 1.0);
            double targetZoom = maxZoom - t * (maxZoom - minZoom);


            double midX = (p1CenterX + p2CenterX) / 2.0;
            double midY = Math.Min(500.0, (p1CenterY + p2CenterY) / 2.0 + 35.0);


            double targetX = (stageW / 2.0) - midX * targetZoom;
            double targetY = (stageH / 2.0) - midY * targetZoom;


            double minX = stageW - stageW * targetZoom;
            double minY = stageH - stageH * targetZoom;
            targetX = Math.Clamp(targetX, minX, 0.0);
            targetY = Math.Clamp(targetY, minY, 0.0);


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
            if (dt <= 0) return;
            _lastRender = now;
            if (dt > 0.05) dt = 0.05;


            if (_roundTransitioning)
            {
                _roundTransitionTimer -= dt;
                if (_roundTransitionTimer <= 0)
                {
                    _roundTransitioning = false;
                    _roundBanner.Visibility = Visibility.Collapsed;
                    StartRound();
                }
                return;
            }

            _matchElapsed += dt;

            if (player1 == null || player2 == null) return;


            bool p1Beast = UpdateNarutoBeastSkill(player1, player2, true, dt);
            bool p2Beast = UpdateNarutoBeastSkill(player2, player1, false, dt);

            if (!p1Beast) player1.UpdateLogic(dt);
            if (!p2Beast) player2.UpdateLogic(dt);
            if (!p1Beast) player1.TryHit(player2);
            if (!p2Beast) player2.TryHit(player1);
            UpdateCamera(dt);


            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var proj = _projectiles[i];
                var target = proj.Owner == player1 ? player2 : player1;
                proj.Update(dt, proj.Owner, target, CurrentMap.Obstacles, MapLibrary.Width, false);

                if (!proj.IsActive)
                {
                    double px = Canvas.GetLeft(proj.Sprite);
                    if (!double.IsNaN(px) && px > 0 && px < MapLibrary.Width - 30)
                        SoundManager.PlaySfx("shuriken_hit.wav");

                    GameCanvas.Children.Remove(proj.Sprite);
                    _projectiles.RemoveAt(i);
                }
            }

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

            if (player1.Hp != _shownHp1 || player2.Hp != _shownHp2)
            {
                _shownHp1 = player1.Hp;
                _shownHp2 = player2.Hp;
                UpdateHud(player1.Hp, player2.Hp, _maxHealth);
            }

            UpdateChakra(player1.Chakra, player2.Chakra, player1.MaxChakra);
            UpdateGuard(player1.Guard, player2.Guard, player1.MaxGuard, player1.ShowGuardBar, player2.ShowGuardBar);


            bool freezeTimer = p1Beast || p2Beast;
            if (MatchSeconds > 0 && !freezeTimer)
            {
                _timeLeft -= dt;
                int secs = (int)Math.Ceiling(Math.Max(0, _timeLeft));
                if (secs != _shownTime)
                {
                    _shownTime = secs;
                    Hud.SetTime(secs);
                }
            }

            if (player1.IsDead && player2.IsDead)
                FinishRound(0, "HÒA HIỆP!");
            else if (player1.IsDead)
                FinishRound(2, $"K.O.! {P2CustomName.ToUpper()} THẮNG HIỆP!");
            else if (player2.IsDead)
                FinishRound(1, $"K.O.! {P1CustomName.ToUpper()} THẮNG HIỆP!");
            else if (MatchSeconds > 0 && !freezeTimer && _timeLeft <= 0)
            {
                if (player1.Hp > player2.Hp)
                    FinishRound(1, $"HẾT GIỜ! {P1CustomName.ToUpper()} THẮNG HIỆP!");
                else if (player2.Hp > player1.Hp)
                    FinishRound(2, $"HẾT GIỜ! {P2CustomName.ToUpper()} THẮNG HIỆP!");
                else
                    FinishRound(0, "HẾT GIỜ! HÒA HIỆP!");
            }
        }


        private bool UpdateNarutoBeastSkill(Entities.Fighter self, Entities.Fighter target, bool isP1, double dt)
        {
            if (self is not Entities.Naruto naruto) return false;
            Key keyS = isP1 ? Key.S : Key.Down;
            Key keyU = isP1 ? Key.U : Key.D4;
            naruto.BeastSkill.TryTriggerFromInput(keyS, keyU, _matchElapsed);
            return naruto.BeastSkill.Update(dt, target);
        }

        private void FinishRound(int roundWinner, string bannerText)
        {
            if (roundWinner == 1) _p1Wins++;
            else if (roundWinner == 2) _p2Wins++;

            Hud.SetMatchScore(_p1Wins, _p2Wins, _currentRound);

            if (_p1Wins >= WinsRequired)
            {
                ShowGameOver(PlayerLabel(1, SelectedP1), 1);
                return;
            }
            if (_p2Wins >= WinsRequired)
            {
                ShowGameOver(PlayerLabel(2, SelectedP2), 2);
                return;
            }

            _currentRound++;

            _roundBannerText.Text = bannerText;
            _roundBanner.Visibility = Visibility.Visible;
            _roundTransitioning = true;
            _roundTransitionTimer = 1.6;
        }


        private void DetachFighterEffects(Entities.Fighter? fighter)
        {
            if (fighter is Entities.Naruto naruto)
                naruto.BeastSkill.DetachFromCanvas(GameCanvas);
        }


        public void ShowMenu()
        {
            StopDemo();
            StopLoop();
            ResetCamera();
            DetachFighterEffects(player1);
            DetachFighterEffects(player2);
            _roundTransitioning = false;
            _roundTransitionTimer = 0;
            _roundBanner.Visibility = Visibility.Collapsed;
            Hud.Visibility = Visibility.Collapsed;
            GameCanvas.Children.Clear();
            _projectiles.Clear();
            _effects.Clear();

            SoundManager.PlayMusic(BgMusic);
            _volumeControl.MoveTo(top: true);
            var titleView = new TitleView();
            titleView.PlayClicked += ShowCharacterSelect;
            _screenHost.Content = titleView;
        }

        public void ShowCharacterSelect()
        {
            SoundManager.PlayMusic(BgMusic);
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
            SoundManager.PlayMusic(BgMusic);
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
            _p1Wins = 0;
            _p2Wins = 0;
            _currentRound = 1;

            CurrentMap = MapLibrary.Get(SelectedMap);
            MapRenderer.Draw(MapLayer, CurrentMap);

            _screenHost.Content = null;
            Hud.Visibility = Visibility.Visible;
            Hud.SetNames($"{P1CustomName} ({CharacterSelectView.DisplayName(SelectedP1)})",
                         $"{P2CustomName} ({CharacterSelectView.DisplayName(SelectedP2)})");

            GameStarted?.Invoke(SelectedP1, SelectedP2, SelectedMap);

            SoundManager.PlayMusic(BgMusic);
            _volumeControl.MoveTo(top: false);

            StartRound();
            if (DemoMode) StartDemo();
        }

        private void StartRound()
        {
            ResetCamera();
            DetachFighterEffects(player1);
            DetachFighterEffects(player2);
            GameCanvas.Children.Clear();
            _projectiles.Clear();
            _effects.Clear();

            _roundTransitioning = false;
            _roundTransitionTimer = 0;
            _roundBanner.Visibility = Visibility.Collapsed;

            _shownHp1 = -1;
            _shownHp2 = -1;
            _timeLeft = MatchSeconds;
            _shownTime = MatchSeconds;
            if (MatchSeconds > 0) Hud.SetTime(MatchSeconds);
            else Hud.SetTimeInfinite();

            Hud.SetMatchScore(_p1Wins, _p2Wins, _currentRound);
            UpdateHud(_maxHealth, _maxHealth, _maxHealth);

            player1 = CreateFighter(SelectedP1);
            player2 = CreateFighter(SelectedP2);
            player1.AssignPlayer(1, CurrentMap.P1Spawn.X);
            player2.AssignPlayer(2, CurrentMap.P2Spawn.X);
            player1.DisplayName = P1CustomName;
            player2.DisplayName = P2CustomName;
            player1.Opponent = player2;
            player2.Opponent = player1;
            player1.OnNotEnoughChakra += () => Hud.WarnLowChakra(1);
            player2.OnNotEnoughChakra += () => Hud.WarnLowChakra(2);

            GameCanvas.Children.Add(player1.Sprite);
            GameCanvas.Children.Add(player1.NameTag);
            GameCanvas.Children.Add(player2.Sprite);
            GameCanvas.Children.Add(player2.NameTag);

            HookFighterSounds(player1);
            HookFighterSounds(player2);

            if (player1 is Entities.Naruto n1) n1.BeastSkill.AttachToCanvas(GameCanvas, MapLibrary.Width, n1.GroundY);
            if (player2 is Entities.Naruto n2) n2.BeastSkill.AttachToCanvas(GameCanvas, MapLibrary.Width, n2.GroundY);


            UpdateChakra(player1.Chakra, player2.Chakra, player1.MaxChakra);
            UpdateGuard(player1.Guard, player2.Guard, player1.MaxGuard, player1.ShowGuardBar, player2.ShowGuardBar);

            StartLoop();
        }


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
                s.OnSpawnEffect += AddEffect;
                return s;
            }

            var n = new Entities.Naruto
            {
                StageWidth = MapLibrary.Width,
                Platforms = CurrentMap.Obstacles
            };
            n.OnSpawnProjectile += AddProjectile;
            n.OnSpawnEffect += AddEffect;
            n.BeastSkill.OnSound += name => SoundManager.PlaySfx(name + ".wav");
            return n;
        }

        private string PlayerLabel(int index, string characterId)
        {
            string customName = index == 1 ? P1CustomName : P2CustomName;
            string name = string.IsNullOrWhiteSpace(customName) ? $"PLAYER {index}" : customName.Trim();
            return $"{name} ({CharacterSelectView.DisplayName(characterId).ToUpper()})";
        }


        private void AddProjectile(Entities.Projectile proj)
        {
            _projectiles.Add(proj);
            GameCanvas.Children.Add(proj.Sprite);
        }


        private void AddEffect(Entities.DustEffect effect)
        {
            _effects.Add(effect);
            GameCanvas.Children.Add(effect.Sprite);
        }


        private void HookFighterSounds(Entities.Fighter f)
        {
            f.OnStateChanged += (oldState, newState) => PlayStateSound(f, oldState, newState);
            f.OnSound += name => SoundManager.PlaySfx(name + ".wav");
            f.OnDamaged += (amount, isUltimate, lightHit) => PlayHitSound(f, amount, isUltimate, lightHit);
            f.OnBlockedHit += guardBroken =>
                SoundManager.PlaySfx(guardBroken ? "guard_break.wav" : "block.wav");

            f.OnTeleport += () => SoundManager.PlaySfx("teleport.wav", 1.0, 250);
        }


        private static void PlayStateSound(Entities.Fighter f, Entities.FighterState oldState, Entities.FighterState state)
        {
            bool isNaruto = f is Entities.Naruto;

            switch (state)
            {

                case Entities.FighterState.JumpAttack:
                case Entities.FighterState.CrouchAttack:
                    SoundManager.PlaySfx("swing.wav"); break;

                case Entities.FighterState.Jump:

                    if (oldState == Entities.FighterState.Idle || oldState == Entities.FighterState.Run)
                        SoundManager.PlaySfx("jump.wav");
                    break;

                case Entities.FighterState.Dash:
                    SoundManager.PlaySfx("dash.wav"); break;


                case Entities.FighterState.Special1:
                    if (isNaruto) SoundManager.PlaySfx("toad_summon.wav");
                    break;

                case Entities.FighterState.Special2:
                    SoundManager.PlaySfx(isNaruto ? "air_combo.wav" : "combo_swing.wav"); break;

                case Entities.FighterState.Ultimate:
                    SoundManager.PlaySfx(isNaruto ? "rasengan_charge.wav" : "chidori_charge.wav"); break;

                case Entities.FighterState.Transform:
                    SoundManager.PlaySfx("transform.wav"); break;

                case Entities.FighterState.BeastBeam:

                    break;

                case Entities.FighterState.Dead:
                    SoundManager.PlaySfx("ko.wav"); break;

                case Entities.FighterState.Idle:
                case Entities.FighterState.Run:

                    if (oldState == Entities.FighterState.Jump ||
                        oldState == Entities.FighterState.JumpAttack ||
                        oldState == Entities.FighterState.JumpThrow)
                        SoundManager.PlaySfx("land.wav");
                    break;
            }
        }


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


        public void ShowGameOver(string? winnerName, int winnerIndex = 0)
        {
            StopDemo();
            StopLoop();
            _roundTransitioning = false;
            _roundBanner.Visibility = Visibility.Collapsed;

            var over = new GameOverView(winnerName, winnerIndex, _p1Wins, _p2Wins);
            over.ReplayClicked += StartGame;
            over.MenuClicked += ShowMenu;
            _screenHost.Content = over;
        }

        public void UpdateHud(double p1Health, double p2Health, double maxHealth = 300)
        {
            _maxHealth = maxHealth;
            Hud.SetHealth(p1Health, p2Health, maxHealth);
        }

        public void UpdateChakra(double p1Chakra, double p2Chakra, double maxChakra = 200)
        {
            Hud.SetChakra(p1Chakra, p2Chakra, maxChakra);
        }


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

                if (p2 <= 0) ShowGameOver("Player 1", 1);
                else if (p1 <= 0) ShowGameOver("Player 2", 2);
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

                ImmAssociateContext(hwnd, IntPtr.Zero);
            }
            ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
        }

        protected override void OnClosed(EventArgs e)
        {
            StopDemo();
            StopLoop();
            ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;
            base.OnClosed(e);
        }

        private void OnThreadPreprocessMessage(ref MSG msg, ref bool handled)
        {
            if (!IsActive || Keyboard.FocusedElement is TextBox)
                return;

            int message = msg.message;


            if (message == WM_CHAR || message == WM_DEADCHAR || message == WM_SYSCHAR)
            {
                handled = true;
                return;
            }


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
    }
}
