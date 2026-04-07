using System;
using System.Numerics;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;

namespace ManagedDoom.Silk
{
    internal sealed class LinuxWindow : IDoomWindow
    {
        private readonly IWindow window;
        private readonly IInputContext inputContext;
        private readonly bool[] keys;
        private readonly bool[] mouseButtons;

        private IMouse primaryMouse;
        private Vector2 lastMousePosition;
        private float mouseDeltaX;
        private float mouseDeltaY;
        private bool mouseGrabbed;
        private bool hasFocus;

        public LinuxWindow(int width, int height, string title, bool fullscreen)
        {
            var options = WindowOptions.Default;
            options.Size = new Vector2D<int>(width, height);
            options.Title = title;
            options.WindowState = fullscreen ? WindowState.Fullscreen : WindowState.Normal;

            window = Window.Create(options);
            window.Initialize();

            hasFocus = true;
            keys = new bool[(int)DoomKey.Count];
            mouseButtons = new bool[(int)DoomMouseButton.Count];

            window.Resize += size => Resize?.Invoke(size.X, size.Y);
            window.FocusChanged += focused =>
            {
                hasFocus = focused;
                if (!focused)
                {
                    Array.Clear(keys);
                    Array.Clear(mouseButtons);
                    mouseDeltaX = 0;
                    mouseDeltaY = 0;
                }
            };

            inputContext = window.CreateInput();
            foreach (var keyboard in inputContext.Keyboards)
            {
                keyboard.KeyDown += (_, key, _) =>
                {
                    var doomKey = DoomKeyMapper.FromSilkKey(key);
                    if (doomKey == DoomKey.Unknown)
                    {
                        return;
                    }

                    var index = (int)doomKey;
                    if (!keys[index])
                    {
                        keys[index] = true;
                        KeyDown?.Invoke(doomKey);
                    }
                };

                keyboard.KeyUp += (_, key, _) =>
                {
                    var doomKey = DoomKeyMapper.FromSilkKey(key);
                    if (doomKey == DoomKey.Unknown)
                    {
                        return;
                    }

                    keys[(int)doomKey] = false;
                    KeyUp?.Invoke(doomKey);
                };
            }

            if (inputContext.Mice.Count > 0)
            {
                primaryMouse = inputContext.Mice[0];
                lastMousePosition = primaryMouse.Position;
                primaryMouse.MouseDown += (_, button) =>
                {
                    var doomButton = DoomKeyMapper.FromSilkMouseButton(button);
                    if (doomButton != DoomMouseButton.Unknown)
                    {
                        mouseButtons[(int)doomButton] = true;
                    }
                };
                primaryMouse.MouseUp += (_, button) =>
                {
                    var doomButton = DoomKeyMapper.FromSilkMouseButton(button);
                    if (doomButton != DoomMouseButton.Unknown)
                    {
                        mouseButtons[(int)doomButton] = false;
                    }
                };
                primaryMouse.MouseMove += (_, position) =>
                {
                    if (!mouseGrabbed)
                    {
                        lastMousePosition = position;
                        return;
                    }

                    mouseDeltaX += position.X - lastMousePosition.X;
                    mouseDeltaY += position.Y - lastMousePosition.Y;
                    lastMousePosition = position;
                };
            }
        }

        public event Action<DoomKey> KeyDown;
        public event Action<DoomKey> KeyUp;
        public event Action<int, int> Resize;

        public bool IsClosing => window.IsClosing;
        public int Width => window.Size.X;
        public int Height => window.Size.Y;
        public bool HasFocus => hasFocus;

        public bool IsKeyDown(DoomKey key)
        {
            return key != DoomKey.Unknown && keys[(int)key];
        }

        public bool IsMouseButtonDown(int button)
        {
            return button >= 0 && button < mouseButtons.Length && mouseButtons[button];
        }

        public (float deltaX, float deltaY) GetMouseDelta()
        {
            var dx = mouseDeltaX;
            var dy = mouseDeltaY;
            mouseDeltaX = 0;
            mouseDeltaY = 0;
            return (dx, dy);
        }

        public void Close()
        {
            window.Close();
        }

        public void GrabCursor()
        {
            mouseGrabbed = true;
            if (primaryMouse != null)
            {
                lastMousePosition = primaryMouse.Position;
            }
            mouseDeltaX = 0;
            mouseDeltaY = 0;
        }

        public void ReleaseCursor()
        {
            mouseGrabbed = false;
            mouseDeltaX = 0;
            mouseDeltaY = 0;
        }

        public GL CreateGlApi()
        {
            return GL.GetApi(window);
        }

        public void RunLoop(Action onUpdate, Action onRender, Action onClose, int targetFps)
        {
            var stepSeconds = 1D / Math.Max(1, targetFps);
            var accumulator = 0D;

            window.Update += delta =>
            {
                accumulator += delta;
                while (accumulator >= stepSeconds)
                {
                    onUpdate();
                    accumulator -= stepSeconds;
                    if (window.IsClosing)
                    {
                        break;
                    }
                }
            };

            window.Render += _ => onRender();

            try
            {
                window.Run();
            }
            finally
            {
                onClose();
            }
        }

        public void Dispose()
        {
            inputContext.Dispose();
            window.Dispose();
        }
    }
}
