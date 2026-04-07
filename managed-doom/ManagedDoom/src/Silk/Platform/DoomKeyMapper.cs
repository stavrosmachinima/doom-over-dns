using Silk.NET.Input;

namespace ManagedDoom.Silk
{
    internal static class DoomKeyMapper
    {
        public static DoomKey FromWin32VirtualKey(int vk)
        {
            if (vk >= 0x41 && vk <= 0x5A)
            {
                return DoomKey.A + (vk - 0x41);
            }

            if (vk >= 0x30 && vk <= 0x39)
            {
                return DoomKey.Num0 + (vk - 0x30);
            }

            if (vk >= 0x70 && vk <= 0x7E)
            {
                return DoomKey.F1 + (vk - 0x70);
            }

            if (vk >= 0x60 && vk <= 0x69)
            {
                return DoomKey.Numpad0 + (vk - 0x60);
            }

            return vk switch
            {
                0x20 => DoomKey.Space,
                0x1B => DoomKey.Escape,
                0x0D => DoomKey.Enter,
                0x09 => DoomKey.Tab,
                0x08 => DoomKey.Backspace,
                0x2D => DoomKey.Insert,
                0x2E => DoomKey.Delete,
                0x27 => DoomKey.Right,
                0x25 => DoomKey.Left,
                0x28 => DoomKey.Down,
                0x26 => DoomKey.Up,
                0x21 => DoomKey.PageUp,
                0x22 => DoomKey.PageDown,
                0x24 => DoomKey.Home,
                0x23 => DoomKey.End,
                0x13 => DoomKey.Pause,
                0xA0 => DoomKey.LShift,
                0xA1 => DoomKey.RShift,
                0xA2 => DoomKey.LControl,
                0xA3 => DoomKey.RControl,
                0xA4 => DoomKey.LAlt,
                0xA5 => DoomKey.RAlt,
                0x5B => DoomKey.LSystem,
                0x5C => DoomKey.RSystem,
                0x5D => DoomKey.Menu,
                0xBA => DoomKey.Semicolon,
                0xBB => DoomKey.Equal,
                0xBC => DoomKey.Comma,
                0xBD => DoomKey.Hyphen,
                0xBE => DoomKey.Period,
                0xBF => DoomKey.Slash,
                0xC0 => DoomKey.Tilde,
                0xDB => DoomKey.LBracket,
                0xDC => DoomKey.Backslash,
                0xDD => DoomKey.RBracket,
                0xDE => DoomKey.Quote,
                0x6A => DoomKey.Multiply,
                0x6B => DoomKey.Add,
                0x6D => DoomKey.Subtract,
                0x6F => DoomKey.Divide,
                _ => DoomKey.Unknown
            };
        }

        public static DoomKey FromSilkKey(Key key)
        {
            return key switch
            {
                Key.A => DoomKey.A,
                Key.B => DoomKey.B,
                Key.C => DoomKey.C,
                Key.D => DoomKey.D,
                Key.E => DoomKey.E,
                Key.F => DoomKey.F,
                Key.G => DoomKey.G,
                Key.H => DoomKey.H,
                Key.I => DoomKey.I,
                Key.J => DoomKey.J,
                Key.K => DoomKey.K,
                Key.L => DoomKey.L,
                Key.M => DoomKey.M,
                Key.N => DoomKey.N,
                Key.O => DoomKey.O,
                Key.P => DoomKey.P,
                Key.Q => DoomKey.Q,
                Key.R => DoomKey.R,
                Key.S => DoomKey.S,
                Key.T => DoomKey.T,
                Key.U => DoomKey.U,
                Key.V => DoomKey.V,
                Key.W => DoomKey.W,
                Key.X => DoomKey.X,
                Key.Y => DoomKey.Y,
                Key.Z => DoomKey.Z,
                Key.Number0 => DoomKey.Num0,
                Key.Number1 => DoomKey.Num1,
                Key.Number2 => DoomKey.Num2,
                Key.Number3 => DoomKey.Num3,
                Key.Number4 => DoomKey.Num4,
                Key.Number5 => DoomKey.Num5,
                Key.Number6 => DoomKey.Num6,
                Key.Number7 => DoomKey.Num7,
                Key.Number8 => DoomKey.Num8,
                Key.Number9 => DoomKey.Num9,
                Key.Space => DoomKey.Space,
                Key.Escape => DoomKey.Escape,
                Key.Enter => DoomKey.Enter,
                Key.Tab => DoomKey.Tab,
                Key.Backspace => DoomKey.Backspace,
                Key.Insert => DoomKey.Insert,
                Key.Delete => DoomKey.Delete,
                Key.Right => DoomKey.Right,
                Key.Left => DoomKey.Left,
                Key.Down => DoomKey.Down,
                Key.Up => DoomKey.Up,
                Key.PageUp => DoomKey.PageUp,
                Key.PageDown => DoomKey.PageDown,
                Key.Home => DoomKey.Home,
                Key.End => DoomKey.End,
                Key.Pause => DoomKey.Pause,
                Key.ShiftLeft => DoomKey.LShift,
                Key.ShiftRight => DoomKey.RShift,
                Key.ControlLeft => DoomKey.LControl,
                Key.ControlRight => DoomKey.RControl,
                Key.AltLeft => DoomKey.LAlt,
                Key.AltRight => DoomKey.RAlt,
                Key.SuperLeft => DoomKey.LSystem,
                Key.SuperRight => DoomKey.RSystem,
                Key.Menu => DoomKey.Menu,
                Key.LeftBracket => DoomKey.LBracket,
                Key.RightBracket => DoomKey.RBracket,
                Key.Semicolon => DoomKey.Semicolon,
                Key.Comma => DoomKey.Comma,
                Key.Period => DoomKey.Period,
                Key.Apostrophe => DoomKey.Quote,
                Key.Slash => DoomKey.Slash,
                Key.BackSlash => DoomKey.Backslash,
                Key.GraveAccent => DoomKey.Tilde,
                Key.Equal => DoomKey.Equal,
                Key.Minus => DoomKey.Hyphen,
                Key.Keypad0 => DoomKey.Numpad0,
                Key.Keypad1 => DoomKey.Numpad1,
                Key.Keypad2 => DoomKey.Numpad2,
                Key.Keypad3 => DoomKey.Numpad3,
                Key.Keypad4 => DoomKey.Numpad4,
                Key.Keypad5 => DoomKey.Numpad5,
                Key.Keypad6 => DoomKey.Numpad6,
                Key.Keypad7 => DoomKey.Numpad7,
                Key.Keypad8 => DoomKey.Numpad8,
                Key.Keypad9 => DoomKey.Numpad9,
                Key.KeypadMultiply => DoomKey.Multiply,
                Key.KeypadAdd => DoomKey.Add,
                Key.KeypadSubtract => DoomKey.Subtract,
                Key.KeypadDivide => DoomKey.Divide,
                Key.F1 => DoomKey.F1,
                Key.F2 => DoomKey.F2,
                Key.F3 => DoomKey.F3,
                Key.F4 => DoomKey.F4,
                Key.F5 => DoomKey.F5,
                Key.F6 => DoomKey.F6,
                Key.F7 => DoomKey.F7,
                Key.F8 => DoomKey.F8,
                Key.F9 => DoomKey.F9,
                Key.F10 => DoomKey.F10,
                Key.F11 => DoomKey.F11,
                Key.F12 => DoomKey.F12,
                Key.F13 => DoomKey.F13,
                Key.F14 => DoomKey.F14,
                Key.F15 => DoomKey.F15,
                _ => DoomKey.Unknown
            };
        }

        public static DoomMouseButton FromSilkMouseButton(MouseButton button)
        {
            return button switch
            {
                MouseButton.Left => DoomMouseButton.Mouse1,
                MouseButton.Right => DoomMouseButton.Mouse2,
                MouseButton.Middle => DoomMouseButton.Mouse3,
                MouseButton.Button4 => DoomMouseButton.Mouse4,
                MouseButton.Button5 => DoomMouseButton.Mouse5,
                _ => DoomMouseButton.Unknown
            };
        }
    }
}
