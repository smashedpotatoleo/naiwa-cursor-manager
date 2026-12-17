using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NaiwaCursorManager
{
    public class SmoothSnapSlider : Control
    {
        private readonly float _dpiScale;
        private int _minimum = 1;
        private int _maximum = 15;
        private double _position = 1.0;
        private double _snapStartPos = 1.0;
        private double _snapTargetPos = 1.0;
        private int _snapStep;
        private const int SnapTotalSteps = 10;

        private bool _isDragging;
        private bool _isHovering;
        private int _lastNotifiedTick = 1;

        private readonly System.Windows.Forms.Timer _snapTimer;

        public event EventHandler<int> ValuePreviewChanged;
        public event EventHandler<int> ValueCommitted;

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_position < _minimum) _position = _minimum;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_position > _maximum) _position = _maximum;
                Invalidate();
            }
        }

        public int Value
        {
            get { return ClampTick((int)Math.Round(_position)); }
            set
            {
                int clamped = ClampTick(value);
                _snapTimer.Stop();
                _position = clamped;
                _lastNotifiedTick = clamped;
                Invalidate();
            }
        }

        public SmoothSnapSlider(float dpiScale)
        {
            _dpiScale = dpiScale < 1f ? 1f : dpiScale;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true
            );
            Cursor = Cursors.Hand;
            BackColor = Color.White;

            _snapTimer = new System.Windows.Forms.Timer { Interval = 14 };
            _snapTimer.Tick += OnSnapTimerTick;
        }

        private float S(float px)
        {
            return px * _dpiScale;
        }

        private int ClampTick(int tick)
        {
            if (tick < _minimum) return _minimum;
            if (tick > _maximum) return _maximum;
            return tick;
        }

        private float GetTrackLeft()
        {
            return S(12f);
        }

        private float GetTrackRight()
        {
            return Math.Max(GetTrackLeft() + 10f, Width - S(12f));
        }

        private double XToPosition(int x)
        {
            float left = GetTrackLeft();
            float right = GetTrackRight();
            double ratio = (x - left) / (right - left);
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            return _minimum + ratio * (_maximum - _minimum);
        }

        private float PositionToX(double pos)
        {
            float left = GetTrackLeft();
            float right = GetTrackRight();
            double ratio = (pos - _minimum) / (_maximum - _minimum);
            return left + (float)(ratio * (right - left));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovering = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            Focus();
            _snapTimer.Stop();
            _isDragging = true;
            Capture = true;
            UpdatePositionFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging) return;
            UpdatePositionFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_isDragging) return;

            _isDragging = false;
            Capture = false;

            int targetTick = ClampTick((int)Math.Round(_position));
            StartSnapAnimation(targetTick);

            if (ValueCommitted != null)
            {
                ValueCommitted(this, targetTick);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int delta = e.Delta > 0 ? 1 : -1;
            int targetTick = ClampTick(Value + delta);
            if (targetTick != Value)
            {
                StartSnapAnimation(targetTick);
                if (ValuePreviewChanged != null) ValuePreviewChanged(this, targetTick);
                if (ValueCommitted != null) ValueCommitted(this, targetTick);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int target = Value;
            if (e.KeyCode == Keys.Left) target = ClampTick(Value - 1);
            else if (e.KeyCode == Keys.Right) target = ClampTick(Value + 1);
            else return;

            if (target != Value)
            {
                StartSnapAnimation(target);
                if (ValuePreviewChanged != null) ValuePreviewChanged(this, target);
                if (ValueCommitted != null) ValueCommitted(this, target);
            }
        }

        private void UpdatePositionFromMouse(int mouseX)
        {
            _position = XToPosition(mouseX);
            Invalidate();

            int nearestTick = ClampTick((int)Math.Round(_position));
            if (nearestTick != _lastNotifiedTick)
            {
                _lastNotifiedTick = nearestTick;
                if (ValuePreviewChanged != null)
                {
                    ValuePreviewChanged(this, nearestTick);
                }
            }
        }

        private void StartSnapAnimation(int targetTick)
        {
            _snapStartPos = _position;
            _snapTargetPos = targetTick;
            _lastNotifiedTick = targetTick;

            if (Math.Abs(_snapTargetPos - _snapStartPos) < 0.005)
            {
                _position = _snapTargetPos;
                Invalidate();
                return;
            }

            _snapStep = 0;
            _snapTimer.Start();
        }

        private void OnSnapTimerTick(object sender, EventArgs e)
        {
            _snapStep++;
            if (_snapStep >= SnapTotalSteps)
            {
                _position = _snapTargetPos;
                _snapTimer.Stop();
            }
            else
            {
                double t = (double)_snapStep / SnapTotalSteps;
                // Cubic ease-out for silky snap feel
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                _position = _snapStartPos + (_snapTargetPos - _snapStartPos) * eased;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float left = GetTrackLeft();
            float right = GetTrackRight();
            float trackY = S(16f);
            float trackHeight = S(5f);
            float thumbX = PositionToX(_position);
            int nearestTick = ClampTick((int)Math.Round(_position));

            // Background track
            using (GraphicsPath bgPath = CreateRoundedRect(left, trackY - trackHeight / 2f, right - left, trackHeight, trackHeight / 2f))
            using (var bgBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                g.FillPath(bgBrush, bgPath);
            }

            // Active filled track
            float activeW = Math.Max(0f, thumbX - left);
            if (activeW > 0.5f)
            {
                using (GraphicsPath activePath = CreateRoundedRect(left, trackY - trackHeight / 2f, activeW, trackHeight, trackHeight / 2f))
                using (var activeBrush = new SolidBrush(Color.FromArgb(34, 197, 94)))
                {
                    g.FillPath(activeBrush, activePath);
                }
            }

            // Tick dots below the track
            float tickY = trackY + S(15f);
            for (int i = _minimum; i <= _maximum; i++)
            {
                float tx = PositionToX(i);
                bool isNearest = (i == nearestTick);
                float dotRadius = isNearest ? S(2.6f) : S(1.6f);
                Color dotColor = isNearest
                    ? Color.FromArgb(22, 163, 74)
                    : Color.FromArgb(180, 190, 204);

                using (var dotBrush = new SolidBrush(dotColor))
                {
                    g.FillEllipse(dotBrush, tx - dotRadius, tickY - dotRadius, dotRadius * 2f, dotRadius * 2f);
                }
            }

            // Hover / drag halo ring
            if (_isDragging || _isHovering)
            {
                float haloR = _isDragging ? S(13f) : S(11f);
                using (var haloBrush = new SolidBrush(Color.FromArgb(_isDragging ? 55 : 32, 34, 197, 94)))
                {
                    g.FillEllipse(haloBrush, thumbX - haloR, trackY - haloR, haloR * 2f, haloR * 2f);
                }
            }

            // Thumb shadow
            float thumbR = S(8.5f);
            using (var shadowBrush = new SolidBrush(Color.FromArgb(35, 15, 23, 42)))
            {
                g.FillEllipse(shadowBrush, thumbX - thumbR, trackY - thumbR + S(1.2f), thumbR * 2f, thumbR * 2f);
            }

            // Thumb body (white center + green border)
            using (var thumbBrush = new SolidBrush(Color.White))
            using (var thumbPen = new Pen(Color.FromArgb(22, 163, 74), S(2.4f)))
            {
                g.FillEllipse(thumbBrush, thumbX - thumbR, trackY - thumbR, thumbR * 2f, thumbR * 2f);
                g.DrawEllipse(thumbPen, thumbX - thumbR, trackY - thumbR, thumbR * 2f, thumbR * 2f);
            }
        }

        private static GraphicsPath CreateRoundedRect(float x, float y, float width, float height, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d > width) d = width;
            if (d > height) d = height;
            if (d <= 0.1f)
            {
                path.AddRectangle(new RectangleF(x, y, width, height));
                return path;
            }
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _snapTimer.Stop();
                _snapTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
