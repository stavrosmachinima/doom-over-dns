using System;
using System.Runtime.ExceptionServices;
using ManagedDoom.UserInput;

namespace ManagedDoom.Silk
{
    public class SilkUserInput : IUserInput, IDisposable
    {
        private Config config;
        private IDoomWindow window;

        private bool[] weaponKeys;
        private int turnHeld;

        private bool useMouse;
        private bool mouseGrabbed;
        private float mouseDeltaX;
        private float mouseDeltaY;

        public SilkUserInput(Config config, IDoomWindow window, SilkDoom doom, bool useMouse)
        {
            try
            {
                Console.Write("Initialize user input: ");

                this.config = config;
                this.window = window;
                this.useMouse = useMouse;

                window.KeyDown += key => doom.KeyDown(key);
                window.KeyUp += key => doom.KeyUp(key);

                weaponKeys = new bool[7];
                turnHeld = 0;

                Console.WriteLine("OK");
            }
            catch (Exception e)
            {
                Console.WriteLine("Failed");
                Dispose();
                ExceptionDispatchInfo.Throw(e);
            }
        }

        public void BuildTicCmd(TicCmd cmd)
        {
            var keyForward = IsPressed(config.key_forward);
            var keyBackward = IsPressed(config.key_backward);
            var keyStrafeLeft = IsPressed(config.key_strafeleft);
            var keyStrafeRight = IsPressed(config.key_straferight);
            var keyTurnLeft = IsPressed(config.key_turnleft);
            var keyTurnRight = IsPressed(config.key_turnright);
            var keyFire = IsPressed(config.key_fire);
            var keyUse = IsPressed(config.key_use);
            var keyRun = IsPressed(config.key_run);
            var keyStrafe = IsPressed(config.key_strafe);

            // Number keys 1-7 for weapon selection.
            weaponKeys[0] = window.IsKeyDown(DoomKey.Num1);
            weaponKeys[1] = window.IsKeyDown(DoomKey.Num2);
            weaponKeys[2] = window.IsKeyDown(DoomKey.Num3);
            weaponKeys[3] = window.IsKeyDown(DoomKey.Num4);
            weaponKeys[4] = window.IsKeyDown(DoomKey.Num5);
            weaponKeys[5] = window.IsKeyDown(DoomKey.Num6);
            weaponKeys[6] = window.IsKeyDown(DoomKey.Num7);

            cmd.Clear();

            var strafe = keyStrafe;
            var speed = keyRun ? 1 : 0;
            var forward = 0;
            var side = 0;

            if (config.game_alwaysrun)
            {
                speed = 1 - speed;
            }

            if (keyTurnLeft || keyTurnRight)
            {
                turnHeld++;
            }
            else
            {
                turnHeld = 0;
            }

            int turnSpeed;
            if (turnHeld < PlayerBehavior.SlowTurnTics)
            {
                turnSpeed = 2;
            }
            else
            {
                turnSpeed = speed;
            }

            if (strafe)
            {
                if (keyTurnRight)
                {
                    side += PlayerBehavior.SideMove[speed];
                }
                if (keyTurnLeft)
                {
                    side -= PlayerBehavior.SideMove[speed];
                }
            }
            else
            {
                if (keyTurnRight)
                {
                    cmd.AngleTurn -= (short)PlayerBehavior.AngleTurn[turnSpeed];
                }
                if (keyTurnLeft)
                {
                    cmd.AngleTurn += (short)PlayerBehavior.AngleTurn[turnSpeed];
                }
            }

            if (keyForward)
            {
                forward += PlayerBehavior.ForwardMove[speed];
            }
            if (keyBackward)
            {
                forward -= PlayerBehavior.ForwardMove[speed];
            }

            if (keyStrafeLeft)
            {
                side -= PlayerBehavior.SideMove[speed];
            }
            if (keyStrafeRight)
            {
                side += PlayerBehavior.SideMove[speed];
            }

            if (keyFire)
            {
                cmd.Buttons |= TicCmdButtons.Attack;
            }

            if (keyUse)
            {
                cmd.Buttons |= TicCmdButtons.Use;
            }

            // Check weapon keys.
            for (var i = 0; i < weaponKeys.Length; i++)
            {
                if (weaponKeys[i])
                {
                    cmd.Buttons |= TicCmdButtons.Change;
                    cmd.Buttons |= (byte)(i << TicCmdButtons.WeaponShift);
                    break;
                }
            }

            UpdateMouse();
            var ms = 0.5F * config.mouse_sensitivity;
            var mx = (int)MathF.Round(ms * mouseDeltaX);
            var my = (int)MathF.Round(ms * -mouseDeltaY);
            forward += my;
            if (strafe)
            {
                side += mx * 2;
            }
            else
            {
                cmd.AngleTurn -= (short)(mx * 0x8);
            }

            if (forward > PlayerBehavior.MaxMove)
            {
                forward = PlayerBehavior.MaxMove;
            }
            else if (forward < -PlayerBehavior.MaxMove)
            {
                forward = -PlayerBehavior.MaxMove;
            }
            if (side > PlayerBehavior.MaxMove)
            {
                side = PlayerBehavior.MaxMove;
            }
            else if (side < -PlayerBehavior.MaxMove)
            {
                side = -PlayerBehavior.MaxMove;
            }

            cmd.ForwardMove += (sbyte)forward;
            cmd.SideMove += (sbyte)side;
        }

        private bool IsPressed(KeyBinding keyBinding)
        {
            foreach (var key in keyBinding.Keys)
            {
                if (window.IsKeyDown(key))
                {
                    return true;
                }
            }

            if (mouseGrabbed && useMouse)
            {
                foreach (var mouseButton in keyBinding.MouseButtons)
                {
                    if (window.IsMouseButtonDown((int)mouseButton))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void Reset()
        {
            if (!useMouse) return;

            mouseDeltaX = 0;
            mouseDeltaY = 0;
        }

        public void GrabMouse()
        {
            if (!useMouse) return;

            if (!mouseGrabbed)
            {
                window.GrabCursor();
                mouseGrabbed = true;
                mouseDeltaX = 0;
                mouseDeltaY = 0;
            }
        }

        public void ReleaseMouse()
        {
            if (!useMouse) return;

            if (mouseGrabbed)
            {
                window.ReleaseCursor();
                mouseGrabbed = false;
            }
        }

        private void UpdateMouse()
        {
            if (!useMouse) return;

            if (mouseGrabbed)
            {
                var (dx, dy) = window.GetMouseDelta();
                mouseDeltaX = dx;
                mouseDeltaY = dy;

                if (config.mouse_disableyaxis)
                {
                    mouseDeltaY = 0;
                }
            }
            else
            {
                mouseDeltaX = 0;
                mouseDeltaY = 0;
            }
        }

        public void Dispose()
        {
            Console.WriteLine("Shutdown user input.");

            if (mouseGrabbed)
            {
                window.ReleaseCursor();
                mouseGrabbed = false;
            }
        }

        public int MaxMouseSensitivity
        {
            get
            {
                return 15;
            }
        }

        public int MouseSensitivity
        {
            get
            {
                return config.mouse_sensitivity;
            }

            set
            {
                config.mouse_sensitivity = value;
            }
        }
    }
}
