using System.Runtime.InteropServices;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the two vibration motors of an Xbox-compatible game controller (XInput, part of
    /// Windows; no driver or library to install). The left motor is the heavy, low one; the
    /// right motor the light, sharp one. PlayStation controllers work through Steam or DS4Windows,
    /// which present them as XInput controllers.
    /// </summary>
    internal static class GamepadRumble
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct XInputVibration { public ushort Left; public ushort Right; }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputGamepad { public ushort Buttons; public byte LeftTrigger, RightTrigger; public short LX, LY, RX, RY; }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState { public uint Packet; public XInputGamepad Gamepad; }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")] private static extern int SetState14(int user, ref XInputVibration v);
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] private static extern int GetState14(int user, out XInputState s);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputSetState")] private static extern int SetState91(int user, ref XInputVibration v);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] private static extern int GetState91(int user, out XInputState s);

        private static bool _old;          // xinput1_4 missing: use the older DLL
        private static int _user = -1;     // which of the four controller slots answers
        private static ushort _lastL = ushort.MaxValue, _lastR = ushort.MaxValue;

        /// <summary>Finds a connected controller; true when there is one.</summary>
        public static bool Find()
        {
            for (int i = 0; i < 4; i++)
            {
                try
                {
                    int r = _old ? GetState91(i, out _) : GetState14(i, out _);
                    if (r == 0) { _user = i; return true; }
                }
                catch (DllNotFoundException) when (!_old) { _old = true; i = -1; }
                catch (Exception ex) { AppLog.Info("Game controller: " + ex.Message); return false; }
            }
            _user = -1;
            return false;
        }

        public static bool Connected => _user >= 0;

        /// <summary>Sets both motors, 0..1. Repeated values are not sent again.</summary>
        public static void Set(double left, double right)
        {
            if (_user < 0) return;
            ushort l = (ushort)(Math.Clamp(left, 0, 1) * 65535), r = (ushort)(Math.Clamp(right, 0, 1) * 65535);
            if (l == _lastL && r == _lastR) return;
            var v = new XInputVibration { Left = l, Right = r };
            try
            {
                int res = _old ? SetState91(_user, ref v) : SetState14(_user, ref v);
                if (res != 0) { _user = -1; return; }   // unplugged
                _lastL = l; _lastR = r;
            }
            catch (Exception ex) { AppLog.Info("Game controller: " + ex.Message); _user = -1; }
        }

        public static void Stop() { if (_user >= 0) { _lastL = _lastR = ushort.MaxValue; Set(0, 0); } }
    }
}
