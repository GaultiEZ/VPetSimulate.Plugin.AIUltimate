using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{
    public class ProgressTimer
    {
        private readonly System.Timers.Timer _timer;

        private double _currentProgress;

        private double _speedMultiplier = 1.0;

        public double CurrentProgress
        {
            get
            {
                return _currentProgress;
            }
            private set
            {
                _currentProgress = Math.Clamp(value, 0.0, 100.0);
                this.ProgressChanged?.Invoke(this, _currentProgress);
            }
        }

        public double SpeedMultiplier
        {
            get
            {
                return _speedMultiplier;
            }
            set
            {
                _speedMultiplier = Math.Max(0.05, value);
            }
        }

        public event Action action;

        public event EventHandler<double> ProgressChanged;

        public ProgressTimer(Action action)
        {
            _timer = new System.Timers.Timer(1000.0);
            _timer.Elapsed += OnTimerElapsed;
            this.action += action;
        }

        private void OnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            CurrentProgress += 1.0 * SpeedMultiplier;
            if (CurrentProgress >= 100.0)
            {
                _timer.Stop();
                this.action();
            }
        }

        public void Start()
        {
            CurrentProgress = 0.0;
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
        }

        public void Reset()
        {
            _timer.Stop();
            CurrentProgress = 0.0;
            _timer.Start();
        }
    }
}
