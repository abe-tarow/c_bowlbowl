using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace DigDug
{
    public class GameForm : Form
    {
        private readonly GameEngine _engine;
        private readonly GameRenderer _renderer;
        private readonly InputState _input;
        private readonly Timer _loopTimer;
        private readonly Stopwatch _clock;
        private long _lastTicks;

        public GameForm()
        {
            Text = "DIG DUG - C# Windows Client";
            ClientSize = new Size(GameConfig.ClientWidth, GameConfig.ClientHeight);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = GameConfig.HudBgColor;
            KeyPreview = true;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
            UpdateStyles();

            _engine = new GameEngine(false);
            _renderer = new GameRenderer();
            _input = new InputState();
            _clock = Stopwatch.StartNew();
            _lastTicks = _clock.ElapsedTicks;

            _loopTimer = new Timer();
            _loopTimer.Interval = 16; // ~60 FPS
            _loopTimer.Tick += OnGameTick;
            _loopTimer.Start();
        }

        private void OnGameTick(object sender, EventArgs e)
        {
            long now = _clock.ElapsedTicks;
            float dt = (float)(now - _lastTicks) / Stopwatch.Frequency;
            _lastTicks = now;

            _engine.Update(dt, _input);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            _renderer.Render(e.Graphics, _engine);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.M)
            {
                _engine.ToggleMute();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.P || e.KeyCode == Keys.Escape)
            {
                if (_engine.State == GameState.Playing || _engine.State == GameState.Paused)
                {
                    _engine.TogglePause();
                }
                e.Handled = true;
                return;
            }

            if (_engine.State == GameState.Title || _engine.State == GameState.GameOver)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    _engine.StartNewGame();
                    e.Handled = true;
                    return;
                }
            }

            switch (e.KeyCode)
            {
                case Keys.Up:
                case Keys.W:
                    _input.Up = true;
                    _input.LastDirPressed = Direction.Up;
                    break;
                case Keys.Down:
                case Keys.S:
                    _input.Down = true;
                    _input.LastDirPressed = Direction.Down;
                    break;
                case Keys.Left:
                case Keys.A:
                    _input.Left = true;
                    _input.LastDirPressed = Direction.Left;
                    break;
                case Keys.Right:
                case Keys.D:
                    _input.Right = true;
                    _input.LastDirPressed = Direction.Right;
                    break;
                case Keys.Space:
                case Keys.Z:
                case Keys.J:
                    if (!_input.PumpHeld)
                    {
                        _input.PumpJustPressed = true;
                    }
                    _input.PumpHeld = true;
                    break;
            }

            e.Handled = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);

            switch (e.KeyCode)
            {
                case Keys.Up:
                case Keys.W:
                    _input.Up = false;
                    break;
                case Keys.Down:
                case Keys.S:
                    _input.Down = false;
                    break;
                case Keys.Left:
                case Keys.A:
                    _input.Left = false;
                    break;
                case Keys.Right:
                case Keys.D:
                    _input.Right = false;
                    break;
                case Keys.Space:
                case Keys.Z:
                case Keys.J:
                    _input.PumpHeld = false;
                    break;
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // Clear stuck keys and auto-pause on focus loss
            _input.Up = false;
            _input.Down = false;
            _input.Left = false;
            _input.Right = false;
            _input.PumpHeld = false;
            if (_engine.State == GameState.Playing)
            {
                _engine.TogglePause();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_loopTimer != null)
                {
                    _loopTimer.Stop();
                    _loopTimer.Dispose();
                }
                if (_renderer != null) _renderer.Dispose();
                if (_engine != null && _engine.Sound != null) _engine.Sound.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
