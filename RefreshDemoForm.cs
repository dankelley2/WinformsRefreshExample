// BounceDemoForm.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RefreshRateExample
{
    /// <summary>
    /// Tracks the floating-point position and velocity for one bouncing control.
    /// </summary>
    internal class BounceActor
    {
        public Control Control { get; }
        public float X;
        public float Y;
        public float Vx;
        public float Vy;

        // Called on every wall bounce so each actor can react (e.g. change colour)
        public Action OnBounce;

        public BounceActor(Control control, float x, float y, float vx, float vy, Action onBounce = null)
        {
            Control = control;
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
            OnBounce = onBounce;
        }

        /// <summary>
        /// Advances position and bounces off the edges of <paramref name="bounds"/>.
        /// Returns true when the handle is ready so the caller can post a BeginInvoke.
        /// </summary>
        public bool Step(float dt, Size bounds)
        {
            X += Vx * dt;
            Y += Vy * dt;

            int maxX = bounds.Width  - Control.Width;
            int maxY = bounds.Height - Control.Height;

            bool bounced = false;

            if (X <= 0)        { X = 0;    Vx =  Math.Abs(Vx); bounced = true; }
            else if (X >= maxX){ X = maxX; Vx = -Math.Abs(Vx); bounced = true; }

            if (Y <= 0)        { Y = 0;    Vy =  Math.Abs(Vy); bounced = true; }
            else if (Y >= maxY){ Y = maxY; Vy = -Math.Abs(Vy); bounced = true; }

            if (bounced)
                OnBounce?.Invoke();

            return Control.IsHandleCreated;
        }
    }

    public class RefreshDemoForm : Form
    {
        private readonly List<BounceActor> _actors = new List<BounceActor>();
        private readonly FastLoop _fastLoop;
        private TextBox _textBox;
        private readonly Queue<double> _frameTimes = new Queue<double>();

        private static readonly Random _rng = new Random();

        public RefreshDemoForm()
        {
            this.Text = "Bouncing Controls Demo ( Uncapped Refresh Rate )";
            this.ClientSize = new Size(900, 650);
            this.BackColor = Color.Black;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // --- TextBox "DVD" ---
            var textBox = new TextBox
            {
                Text = "FRAME RATE - 0 FPS",
                Font = new Font(FontFamily.GenericSansSerif, 18f, FontStyle.Bold),
                ForeColor = Color.LimeGreen,
                BackColor = Color.Black,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                TabStop = false,
            };
            textBox.Size = TextRenderer.MeasureText("FRAME RATE - 0000 FPS", textBox.Font);
            _textBox = textBox;
            this.Controls.Add(textBox);
            _actors.Add(new BounceActor(textBox, 80, 60, 210f, 155f,
                () => textBox.ForeColor = RandomColor()));

            // --- TabControl with two tabs ---
            var tabControl = new TabControl
            {
                Size = new Size(220, 90),
                Font = new Font(FontFamily.GenericSansSerif, 9f),
            };
            var tab1 = new TabPage("Settings");
            tab1.Controls.Add(new Label
            {
                Text = "Nothing to see here",
                AutoSize = true,
                Location = new Point(6, 8),
                ForeColor = Color.DimGray,
            });
            var tab2 = new TabPage("About");
            tab2.Controls.Add(new Label
            {
                Text = "Bouncing since 2025",
                AutoSize = true,
                Location = new Point(6, 8),
                ForeColor = Color.DimGray,
            });
            tabControl.TabPages.Add(tab1);
            tabControl.TabPages.Add(tab2);
            this.Controls.Add(tabControl);
            _actors.Add(new BounceActor(tabControl, 300, 200, -170f, 190f,
                () => { tabControl.SelectedIndex = _rng.Next(tabControl.TabCount); }));

            // --- CheckBox ---
            var checkBox = new CheckBox
            {
                Text = "Check me!",
                Font = new Font(FontFamily.GenericSansSerif, 11f),
                ForeColor = Color.DeepSkyBlue,
                BackColor = Color.Black,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
            };
            checkBox.Size = checkBox.PreferredSize;
            this.Controls.Add(checkBox);
            _actors.Add(new BounceActor(checkBox, 500, 350, 140f, -220f,
                () => { checkBox.ForeColor = RandomColor(); checkBox.Checked = !checkBox.Checked; }));

            _fastLoop = new FastLoop(GameLoop);
        }

        private void GameLoop(double elapsedTime)
        {
            float dt = (float)elapsedTime;
            Size bounds = ClientSize;

            // Maintain a rolling 10-frame window of elapsed times
            _frameTimes.Enqueue(elapsedTime);
            if (_frameTimes.Count > 50)
                _frameTimes.Dequeue();

            double avgElapsed = 0;
            foreach (var t in _frameTimes) avgElapsed += t;
            avgElapsed /= _frameTimes.Count;
            int fps = avgElapsed > 0 ? (int)Math.Round(1.0 / avgElapsed) : 0;

            foreach (var actor in _actors)
            {
                if (!actor.Step(dt, bounds))
                    continue;

                // Capture locals so the lambda closes over the right values
                int nx = (int)actor.X;
                int ny = (int)actor.Y;
                Control ctrl = actor.Control;

                if (ctrl == _textBox)
                {
                    string fpsText = $"FRAME RATE - {fps} FPS";
                    ctrl.BeginInvoke(new Action(() =>
                    {
                        ctrl.Text = fpsText;
                        ctrl.Location = new Point(nx, ny);
                    }));
                }
                else
                {
                    ctrl.BeginInvoke(new Action(() => ctrl.Location = new Point(nx, ny)));
                }
            }
        }

        private static Color RandomColor()
        {
            return Color.FromArgb(
                _rng.Next(80, 256),
                _rng.Next(80, 256),
                _rng.Next(80, 256));
        }
    }
}
