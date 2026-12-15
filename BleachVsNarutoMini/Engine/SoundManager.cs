using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;

namespace BleachVsNarutoMini.Engine
{
    // =================================================================
    //  QUẢN LÝ ÂM THANH: nhạc nền (lặp lại) + hiệu ứng âm thanh (SFX)
    //    SoundManager.PreloadFolder("back_ground_music.wav");  // gọi 1 lần lúc mở game
    //    SoundManager.PlayMusic("back_ground_music.wav");      // nhạc nền
    //    SoundManager.PlaySfx("swing.wav");                    // tiếng động ngắn
    //    SoundManager.StopMusic();
    //    SoundManager.ToggleMute();
    // =================================================================
    public static class SoundManager
    {
        private const int SlotsPerSound = 2;        // số bộ phát cho mỗi tiếng (để cùng một tiếng chồng lên nhau được)

        private sealed class Slot
        {
            public readonly MediaPlayer Player = new MediaPlayer();
            public bool Busy;
        }

        private static readonly string SoundDir =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds");

        // Mỗi tên file ứng với một nhóm bộ phát đã mở sẵn (null = không tìm thấy file)
        private static readonly Dictionary<string, List<Slot>?> Pools = new Dictionary<string, List<Slot>?>();
        private static readonly Dictionary<string, DateTime> LastPlayed = new Dictionary<string, DateTime>();

        private static MediaPlayer? _music;
        private static string? _currentMusic;
        private static bool _muted;
        private static double _musicVolume = 0.35;
        private static double _sfxVolume = 0.8;

        // Bắn ra mỗi khi âm lượng hoặc trạng thái tắt tiếng thay đổi (nút âm lượng dùng để cập nhật hiển thị)
        public static event Action? Changed;

        // Âm lượng từ 0.0 đến 1.0. Đổi giá trị là áp dụng ngay cho bài nhạc đang phát.
        public static double MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Math.Clamp(value, 0.0, 1.0);
                if (_music != null) _music.Volume = _muted ? 0 : _musicVolume;
                if (Changed != null) Changed();
            }
        }

        public static double SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Math.Clamp(value, 0.0, 1.0);
                if (Changed != null) Changed();
            }
        }

        public static bool IsMuted => _muted;

        // ---------------------------------------------------------------
        //  NẠP SẴN TIẾNG ĐỘNG
        // ---------------------------------------------------------------
        // Nạp sẵn mọi file .wav trong Assets/Sounds, trừ các file liệt kê ở "exclude"
        // (ví dụ file nhạc nền). Gọi một lần lúc mở game.
        public static void PreloadFolder(params string[] exclude)
        {
            if (!Directory.Exists(SoundDir))
            {
                System.Diagnostics.Debug.WriteLine("[SoundManager] Khong tim thay thu muc am thanh: " + SoundDir);
                return;
            }

            foreach (string path in Directory.GetFiles(SoundDir, "*.wav"))
            {
                string name = Path.GetFileName(path);
                if (Array.IndexOf(exclude, name) >= 0) continue;
                GetPool(name);
            }
        }

        // Lấy (hoặc tạo) nhóm bộ phát của một tiếng. Mỗi bộ phát mở file đúng một lần.
        private static List<Slot>? GetPool(string file)
        {
            List<Slot>? pool;
            if (Pools.TryGetValue(file, out pool)) return pool;

            string? path = Resolve(file);
            if (path == null)
            {
                Pools[file] = null;          // nhớ là không có file, khỏi báo lỗi lặp lại
                return null;
            }

            pool = new List<Slot>();
            for (int i = 0; i < SlotsPerSound; i++)
            {
                var slot = new Slot();
                slot.Player.MediaEnded += (s, e) => slot.Busy = false;
                slot.Player.MediaFailed += (s, e) => slot.Busy = false;
                slot.Player.Open(new Uri(path));
                pool.Add(slot);
            }
            Pools[file] = pool;
            return pool;
        }

        // ---------------------------------------------------------------
        //  NHẠC NỀN
        // ---------------------------------------------------------------
        // Đang phát đúng bài này rồi thì không phát lại từ đầu
        // (nhờ vậy nhạc liền mạch khi chuyển màn hình).
        public static void PlayMusic(string file, bool loop = true)
        {
            if (_music != null && _currentMusic == file) return;
            StopMusic();

            string? path = Resolve(file);
            if (path == null) return;

            var player = new MediaPlayer();
            player.Volume = _muted ? 0 : _musicVolume;
            if (loop)
            {
                player.MediaEnded += (s, e) =>
                {
                    player.Position = TimeSpan.Zero;
                    player.Play();
                };
            }
            player.Open(new Uri(path));
            player.Play();

            _music = player;
            _currentMusic = file;
        }

        public static void StopMusic()
        {
            if (_music != null)
            {
                _music.Stop();
                _music.Close();
            }
            _music = null;
            _currentMusic = null;
        }

        // ---------------------------------------------------------------
        //  HIỆU ỨNG ÂM THANH
        // ---------------------------------------------------------------
        // minGapMs: cùng một tiếng không phát lại trong khoảng này (tránh bị chồng, rè)
        public static void PlaySfx(string file, double volume = 1.0, int minGapMs = 40)
        {
            if (_muted) return;

            var now = DateTime.UtcNow;
            DateTime last;
            if (LastPlayed.TryGetValue(file, out last) && (now - last).TotalMilliseconds < minGapMs) return;

            List<Slot>? pool = GetPool(file);
            if (pool == null || pool.Count == 0) return;
            LastPlayed[file] = now;

            // Chọn bộ phát đang rảnh; nếu tất cả đang bận thì phát lại từ đầu bộ đầu tiên
            Slot? slot = pool.Find(s => !s.Busy);
            if (slot == null) slot = pool[0];

            slot.Busy = true;
            slot.Player.Volume = Math.Clamp(volume * _sfxVolume, 0.0, 1.0);
            slot.Player.Position = TimeSpan.Zero;       // tua về đầu (file đã mở sẵn nên không bị trễ)
            slot.Player.Play();
        }

        // ---------------------------------------------------------------
        //  TẮT / BẬT TIẾNG
        // ---------------------------------------------------------------
        public static bool ToggleMute()
        {
            _muted = !_muted;
            if (_music != null) _music.Volume = _muted ? 0 : _musicVolume;
            if (Changed != null) Changed();
            return _muted;
        }

        // Tìm file trong Assets/Sounds; không thấy thì ghi vào cửa sổ Output rồi bỏ qua (không làm game lỗi)
        private static string? Resolve(string file)
        {
            string path = Path.Combine(SoundDir, file);
            if (File.Exists(path)) return path;

            System.Diagnostics.Debug.WriteLine("[SoundManager] Khong tim thay file am thanh: " + path);
            return null;
        }
    }
}