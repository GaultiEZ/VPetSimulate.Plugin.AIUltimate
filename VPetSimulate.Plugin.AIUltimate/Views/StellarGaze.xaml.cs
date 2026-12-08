using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Views.Controler;

namespace VPetSimulator.Plugin.AIUltimate.Views
{
    public partial class StellarGaze : Window
    {
        private readonly UserSettings _settings;
        private readonly WorldModel _worldModel;
        private bool _isMenuOpen = false;

        public bool IsDevMode => DevModeCheckBox.IsChecked == true;

        public StellarGaze(UserSettings settings, WorldModel worldModel)
        {
            InitializeComponent();
            _settings = settings;
            _worldModel = worldModel;

            this.Loaded += (s, e) => {
                InitStarfield();
                NavButton_Click(new Button { Tag = "Memory" }, null);
            };
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void CloseWindowBtn_Click(object sender, RoutedEventArgs e) => this.Close();

        private void ToggleMenu_Click(object sender, RoutedEventArgs e)
        {
            _isMenuOpen = !_isMenuOpen;
            if (_isMenuOpen) ((Storyboard)Resources["OpenMenuAnim"]).Begin();
            else ((Storyboard)Resources["CloseMenuAnim"]).Begin();
        }

        private void DevMode_Changed(object sender, RoutedEventArgs e)
        {
            if (MainViewContainer.Content is ChatHistoryView)
            {
                MainViewContainer.Content = new ChatHistoryView(_settings, IsDevMode);
            }
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string page)
            {
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.2));
                fadeOut.Completed += (s, _) => {
                    switch (page)
                    {
                        case "Memory":
                            MainViewContainer.Content = new MemoryStarsView(_settings);
                            break;
                        case "Chat":
                            MainViewContainer.Content = new ChatHistoryView(_settings, IsDevMode);
                            break;
                        case "Persona":
                            MainViewContainer.Content = new PersonaView(_settings, _worldModel);
                            break;
                    }
                    var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.3));
                    MainViewContainer.BeginAnimation(OpacityProperty, fadeIn);
                };
                MainViewContainer.BeginAnimation(OpacityProperty, fadeOut);
            }
        }

        private void InitStarfield() {  }
        private Ellipse CreateStar(double size, double opacity, Color color) => new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(color), Opacity = opacity };
        private void ApplyStarAnimations(Ellipse star, double startX, double startY, double maxWidth, double maxHeight, Random rand) {  }
    }
}