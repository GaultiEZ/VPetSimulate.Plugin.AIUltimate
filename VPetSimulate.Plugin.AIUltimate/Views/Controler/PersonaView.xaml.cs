using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{
    public partial class PersonaView : UserControl
    {
        private readonly UserSettings _settings;
        private readonly WorldModel _worldModel;
        private DispatcherTimer _refreshTimer;

        private readonly string[] _labels =
        {
            "效价".Translate(), "感性".Translate(), "安全".Translate(), "活力".Translate(),
            "愤怒".Translate(), "恐惧".Translate(), "害羞".Translate(), "欲望".Translate()
        };
        private const int _sides = 8;
        private const double _radius = 180;
        private readonly Point _center = new Point(250, 250);

        public PersonaView(UserSettings settings, WorldModel worldModel)
        {
            InitializeComponent();
            _settings = settings;
            _worldModel = worldModel;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            UpdateView();

            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _refreshTimer.Tick += (s, ev) => UpdateView();
            _refreshTimer.Start();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _refreshTimer?.Stop();
        }

        private void UpdateView()
        {
            if (_worldModel == null) return;

            DrawRadar();
            UpdateStatusBars();
            UpdateJokes();

            if (_worldModel.IsChaos)
            {
                ChaosAlert.Visibility = Visibility.Visible;
                var pulse = new System.Windows.Media.Animation.DoubleAnimation(0.2, 0.8, TimeSpan.FromSeconds(1)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
                ChaosAlert.BeginAnimation(UIElement.OpacityProperty, pulse);
            }
            else
            {
                ChaosAlert.Visibility = Visibility.Collapsed;
                ChaosAlert.BeginAnimation(UIElement.OpacityProperty, null);
            }
        }

        private void DrawRadar()
        {
            RadarCanvas.Children.Clear();

            double[] values = {
                Math.Clamp((_worldModel.Valence.Value + 100) / 200.0, 0, 1),
                Math.Clamp((_worldModel.Sentimentality.Value + 100) / 200.0, 0, 1),
                Math.Clamp((_worldModel.Security.Value + 100) / 200.0, 0, 1),
                Math.Clamp((_worldModel.Energy.Value + 100) / 200.0, 0, 1),
                Math.Clamp(_worldModel.Anger.Value / 100.0, 0, 1),
                Math.Clamp(_worldModel.Fear.Value / 100.0, 0, 1),
                Math.Clamp(_worldModel.Shyness.Value / 100.0, 0, 1),
                Math.Clamp(_worldModel.Attachment.Value / 100.0, 0, 1)
            };

            for (int i = 1; i <= 4; i++)
            {
                double r = _radius * (i / 4.0);
                Polygon poly = new Polygon
                {
                    Stroke = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
                    StrokeThickness = 1,
                    Fill = i == 4 ? new SolidColorBrush(Color.FromArgb(10, 255, 255, 255)) : null
                };
                for (int j = 0; j < _sides; j++) poly.Points.Add(GetPoint(j, r));
                RadarCanvas.Children.Add(poly);
            }

            for (int i = 0; i < _sides; i++)
            {
                Point p = GetPoint(i, _radius);
                RadarCanvas.Children.Add(new Line { X1 = _center.X, Y1 = _center.Y, X2 = p.X, Y2 = p.Y, Stroke = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)), StrokeThickness = 1 });

                TextBlock label = new TextBlock { Text = _labels[i], Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 200)), FontSize = 13, FontWeight = FontWeights.Bold };
                Point labelPos = GetPoint(i, _radius + 30);
                label.SetValue(Canvas.LeftProperty, labelPos.X - 15);
                label.SetValue(Canvas.TopProperty, labelPos.Y - 10);
                RadarCanvas.Children.Add(label);
            }

            Polygon dataPoly = new Polygon
            {
                Stroke = new SolidColorBrush(Color.FromRgb(0xC0, 0xA0, 0x62)),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(70, 0xC0, 0xA0, 0x62))
            };
            for (int i = 0; i < _sides; i++) dataPoly.Points.Add(GetPoint(i, _radius * values[i]));
            RadarCanvas.Children.Add(dataPoly);

            for (int i = 0; i < _sides; i++)
            {
                Point p = GetPoint(i, _radius * values[i]);
                Ellipse dot = new Ellipse { Width = 6, Height = 6, Fill = Brushes.White };
                dot.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0xC0, 0xA0, 0x62), BlurRadius = 10, ShadowDepth = 0 };
                dot.SetValue(Canvas.LeftProperty, p.X - 3);
                dot.SetValue(Canvas.TopProperty, p.Y - 3);
                RadarCanvas.Children.Add(dot);
            }
        }

        private void UpdateStatusBars()
        {
            StatusBarsGrid.Children.Clear();
            StatusBarsGrid.RowDefinitions.Clear();
            StatusBarsGrid.ColumnDefinitions.Clear();
            StatusBarsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StatusBarsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var save = AIUltimate.GameSave;

            double food = save?.StrengthFood ?? 0;
            double maxFood = save?.StrengthMax ?? 100;
            double drink = save?.StrengthDrink ?? 0;
            double stamina = save?.Strength ?? 0;
            double maxStamina = save?.StrengthMax ?? 100;
            double health = save?.Health ?? 0;

            if (maxFood <= 0) maxFood = 100;
            if (maxStamina <= 0) maxStamina = 100;

            var bars = new[]
            {
                ("兴趣".Translate(), _worldModel.Interest.Value, 100, "#4A90E2"),
                ("表现欲".Translate(), _worldModel.Expressiveness.Value, 100, "#4A90E2"),
                ("饥饿".Translate(), food, maxFood, "#E74C3C"),
                ("口渴".Translate(), drink, maxFood, "#E74C3C"),
                ("体力".Translate(), stamina, maxStamina, "#2ECC71"),
                ("健康".Translate(), health, 100, "#2ECC71"),
                ("超载".Translate(), _worldModel.Overload.Value, 100, "#9B59B6")
            };

            for (int i = 0; i < bars.Length; i++)
            {
                var (name, val, max, colorHex) = bars[i];
                StatusBarsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                TextBlock label = new TextBlock { Text = name, Foreground = Brushes.LightGray, Margin = new Thickness(0, 0, 10, 5), FontSize = 11 };
                Grid.SetRow(label, i);
                Grid.SetColumn(label, 0);
                StatusBarsGrid.Children.Add(label);

                Grid barContainer = new Grid { Height = 14, Margin = new Thickness(0, 0, 0, 5) };
                barContainer.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), CornerRadius = new CornerRadius(7) });

                Border fill = new Border { CornerRadius = new CornerRadius(7), HorizontalAlignment = HorizontalAlignment.Left };

                double percent = Math.Clamp((val / max) * 100, 0, 100);
                fill.Width = (percent / 100.0) * 200;
                fill.Background = (Brush)new BrushConverter().ConvertFromString(colorHex);
                barContainer.Children.Add(fill);

                Grid.SetRow(barContainer, i);
                Grid.SetColumn(barContainer, 1);
                StatusBarsGrid.Children.Add(barContainer);
            }
        }

        private void UpdateJokes()
        {
            var jokes = _settings.AISettings.InsideJokes;
            if (!string.IsNullOrWhiteSpace(jokes))
            {
                var jokeList = jokes.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(j => j.Trim().TrimStart('-', '*', ' ').Trim())
                                    .Where(j => !string.IsNullOrEmpty(j))
                                    .ToList();
                InsideJokesList.ItemsSource = jokeList;
            }
            else
            {
                InsideJokesList.ItemsSource = new[] { "还没有产生专属的默契呢……".Translate() };
            }
        }

        private Point GetPoint(int index, double r)
        {
            double angle = Math.PI * 2 * index / _sides - Math.PI / 2;
            return new Point(_center.X + r * Math.Cos(angle), _center.Y + r * Math.Sin(angle));
        }
    }

}