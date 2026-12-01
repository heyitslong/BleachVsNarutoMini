using System.Collections.Generic;
using System.Windows.Input;

namespace BleachVsNarutoMini.Engine
{
    public static class InputManager
    {
        private static readonly HashSet<Key> PressedKeys = new HashSet<Key>();
        private static bool _inputSuppressed;

        public static void SetInputSuppressed(bool suppressed)
        {
            _inputSuppressed = suppressed;
            if (suppressed)
                PressedKeys.Clear();
        }

        public static void KeyDown(Key key)
        {
            if (!PressedKeys.Contains(key))
                PressedKeys.Add(key);
        }

        public static void KeyUp(Key key)
        {
            if (PressedKeys.Contains(key))
                PressedKeys.Remove(key);
        }

        public static bool IsKeyDown(Key key)
        {
            if (_inputSuppressed || key == Key.None) return false;

            // Poll trạng thái bàn phím hiện tại để dự phòng nếu sự kiện KeyDown bị bỏ lỡ.
            return Keyboard.IsKeyDown(key) || PressedKeys.Contains(key);
        }
        public static void Clear()
        {
            PressedKeys.Clear();
        }
    }
}
