using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{
    public partial class MemoryStarsView : UserControl
    {
        private readonly UserSettings _settings;
        private DateTime _currentMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        private bool _isInitialized = false;

        public MemoryStarsView(UserSettings settings)
        {
            InitializeComponent();
            _settings = settings;
            UpdateDateDisplay();
            StartMoonAnimation();
        }

        private void StarCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                RenderMemories();
                _isInitialized = true;
            }
        }

        private void StartMoonAnimation()
        {
            var scaleAnim = new DoubleAnimation(1.0, 1.1, TimeSpan.FromSeconds(2))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            MoonScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            MoonScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
        }

        private void UpdateDateDisplay()
        {
            DateText.Text = "{0}年 {1}月".Translate(_currentMonth.Year, _currentMonth.Month);
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(-1);
            UpdateDateDisplay();
            RenderMemories();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(1);
            UpdateDateDisplay();
            RenderMemories();
        }

        private void RenderMemories()
        {
            if (!_isInitialized && ActualWidth == 0) return;

            var toRemove = StarCanvas.Children.OfType<Ellipse>().Where(x => x != Moon).ToList();
            foreach (var star in toRemove) StarCanvas.Children.Remove(star);

            MemoryDetailPopup.Visibility = Visibility.Collapsed;

            var memories = _settings.AISettings.memories;
            if (memories == null) return;

            var validMemories = memories.Where(m => m.Level <= 3 &&
                m.CreatedAt.Year == _currentMonth.Year &&
                m.CreatedAt.Month == _currentMonth.Month).ToList();

            double centerX = ActualWidth > 0 ? ActualWidth / 2 : 540;
            double centerY = ActualHeight > 0 ? ActualHeight / 2 : 360;

            Canvas.SetLeft(Moon, centerX - Moon.Width / 2);
            Canvas.SetTop(Moon, centerY - Moon.Height / 2);

            int count = validMemories.Count;
            if (count == 0) return;

            validMemories = validMemories.OrderBy(m => m.Level).ToList();

            for (int i = 0; i < count; i++)
            {
                var memory = validMemories[i];
                var rand = new Random(memory.MemoryContent.GetHashCode() + i);

                double angle = (i / (double)count) * Math.PI * 2 + rand.NextDouble() * 0.5;
                double maxRadius = Math.Min(centerX, centerY) - 80;
                double minRadius = 120;
                double distanceWeight = Math.Clamp(memory.Level / 3.0, 0, 1);
                double radius = minRadius + distanceWeight * (maxRadius - minRadius);

                double x = centerX + radius * Math.Cos(angle);
                double y = centerY + radius * Math.Sin(angle);

                AddStar(x, y, memory);
            }
        }

        private void AddStar(double x, double y, SingleMemory memory)
        {
            double starSize;
            Color starColor;

            switch (memory.Level)
            {
                case 0: starSize = 28; starColor = Color.FromRgb(255, 215, 0); break;
                case 1: starSize = 18; starColor = Colors.White; break;
                case 2: starSize = 12; starColor = Color.FromRgb(173, 216, 230); break;
                default: starSize = 6; starColor = Color.FromRgb(112, 128, 144); break;
            }

            Ellipse star = new Ellipse
            {
                Width = starSize,
                Height = starSize,
                Fill = new SolidColorBrush(starColor),
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = memory,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };

            star.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = starColor,
                BlurRadius = starSize * 2,
                ShadowDepth = 0,
                Opacity = 0.9
            };

            Canvas.SetLeft(star, x - starSize / 2);
            Canvas.SetTop(star, y - starSize / 2);

            var floatX = new DoubleAnimation(-3, 3, TimeSpan.FromSeconds(2 + memory.Level * 0.5))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            var floatY = new DoubleAnimation(-3, 3, TimeSpan.FromSeconds(1.5 + memory.Level * 0.5))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };

            TranslateTransform tt = new TranslateTransform();
            star.RenderTransform = tt;
            tt.BeginAnimation(TranslateTransform.XProperty, floatX);
            tt.BeginAnimation(TranslateTransform.YProperty, floatY);

            if (memory.Level <= 2)
            {
                DoubleAnimation fadeAnim = new DoubleAnimation(0.5, 1.0, TimeSpan.FromSeconds(1.5 + memory.Level))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                star.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
            }
            else star.Opacity = 0.5;

            star.MouseLeftButtonDown += (s, e) => ShowMemoryDetail(memory);
            StarCanvas.Children.Add(star);
        }

        private void ShowMemoryDetail(SingleMemory memory)
        {
            MemoryDetailPopup.Visibility = Visibility.Visible;

            MemoryTitle.Text = memory.Level switch
            {
                0 => "⭐ 永恒的记忆（固化）".Translate(),
                1 => "✨ 清晰的回忆".Translate(),
                2 => "☁️ 有些模糊的记忆".Translate(),
                3 => "🌫️ 努力回想才记起的事".Translate(),
                _ => "回忆".Translate()
            };
            MemoryContent.Text = memory.MemoryContent;
            MemoryMeta.Text = "创建于 {0:MM-dd HH:mm} · 提及 {1} 次".Translate(memory.CreatedAt, memory.MentionCount);

            memory.Mention();

            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (s, e) => { timer.Stop(); RenderMemories(); };
            timer.Start();
        }
    }
}