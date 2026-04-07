using System;
using Silk.NET.OpenGL;

namespace ManagedDoom.Silk
{
    public interface IDoomWindow : IDisposable
    {
        event Action<DoomKey> KeyDown;
        event Action<DoomKey> KeyUp;
        event Action<int, int> Resize;

        bool IsClosing { get; }
        int Width { get; }
        int Height { get; }
        bool HasFocus { get; }

        bool IsKeyDown(DoomKey key);
        bool IsMouseButtonDown(int button);
        (float deltaX, float deltaY) GetMouseDelta();

        void Close();
        void GrabCursor();
        void ReleaseCursor();
        GL CreateGlApi();
        void RunLoop(Action onUpdate, Action onRender, Action onClose, int targetFps);
    }
}
