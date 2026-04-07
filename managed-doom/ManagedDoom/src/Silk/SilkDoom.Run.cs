using System;
namespace ManagedDoom.Silk
{
    public partial class SilkDoom : IDisposable
    {
        public void Run()
        {
            config.video_fpsscale = Math.Clamp(config.video_fpsscale, 1, 100);
            var targetFps = 35 * fpsScale;
            window.RunLoop(OnUpdate, OnRender, OnClose, targetFps);
            Quit();
        }
    }
}
