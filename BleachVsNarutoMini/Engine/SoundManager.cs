using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;

namespace BleachVsNarutoMini.Engine
{


    public static class SoundManager
    {
        private const int SlotsPerSound = 2;

        private sealed class Slot
        {
            public readonly MediaPlayer Player = new MediaPlayer();
            public bool Busy;
        }

        private static readonly string SoundDir =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds");


        private static readonly Dictionary<string, List<Slot>?> Pools = new Dictionary<string, List<Slot>?>();
        private static readonly Dictionary<string, DateTime> LastPlayed = new Dictionary<string, DateTime>();

        private static MediaPlayer? _music;
        private static string? _currentMusic;
        private static bool _muted;
        private static double _musicVolume = 0.35;
        private static double _sfxVolume = 0.8;


        public static event Action? Changed;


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


        private static List<Slot>? GetPool(string file)
        {
            List<Slot>? pool;
            if (Pools.TryGetValue(file, out pool)) return pool;

            string? path = Resolve(file);
            if (path == null)
            {
                Pools[file] = null;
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


        public static void PlaySfx(string file, double volume = 1.0, int minGapMs = 40)
        {
            if (_muted) return;

            var now = DateTime.UtcNow;
            DateTime last;
            if (LastPlayed.TryGetValue(file, out last) && (now - last).TotalMilliseconds < minGapMs) return;

            List<Slot>? pool = GetPool(file);
            if (pool == null || pool.Count == 0) return;
            LastPlayed[file] = now;


            Slot? slot = pool.Find(s => !s.Busy);
            if (slot == null) slot = pool[0];

            slot.Busy = true;
            slot.Player.Volume = Math.Clamp(volume * _sfxVolume, 0.0, 1.0);
            slot.Player.Position = TimeSpan.Zero;
            slot.Player.Play();
        }


        public static bool ToggleMute()
        {
            _muted = !_muted;
            if (_music != null) _music.Volume = _muted ? 0 : _musicVolume;
            if (Changed != null) Changed();
            return _muted;
        }


        private static string? Resolve(string file)
        {
            string path = Path.Combine(SoundDir, file);
            if (File.Exists(path)) return path;

            System.Diagnostics.Debug.WriteLine("[SoundManager] Khong tim thay file am thanh: " + path);
            return null;
        }
    }
}
