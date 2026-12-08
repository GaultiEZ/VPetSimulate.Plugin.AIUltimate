using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{
    public partial class ModelIntro : UserControl
    {
        public ObservableCollection<CustomParameter> CustomParameters { get; set; } = new();
        private ModelIntroService _service { get; set; }

        public static readonly DependencyProperty ModelProperty =
            DependencyProperty.Register("Model", typeof(Model), typeof(ModelIntro), new PropertyMetadata(null, OnPropertyChanged));

        public Model Model
        {
            get => (Model)GetValue(ModelProperty);
            set => SetValue(ModelProperty, value);
        }

        public static readonly DependencyProperty UserSettingsProperty =
            DependencyProperty.Register("UserSettings", typeof(UserSettings), typeof(ModelIntro), new PropertyMetadata(null, OnPropertyChanged));

        public UserSettings UserSettings
        {
            get => (UserSettings)GetValue(UserSettingsProperty);
            set => SetValue(UserSettingsProperty, value);
        }

        public ModelIntro()
        {
            InitializeComponent();
        }

        public ModelIntro(Model model, UserSettings settings)
        {
            InitializeComponent();

            this.Model = model;
            this.UserSettings = settings;
        }

        private static void OnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModelIntro intro)
            {
                intro.TryInitializeService();
            }
        }

        private void TryInitializeService()
        {

            if (this.Model == null || this.UserSettings == null) return;

            if (_service == null || _service._modelInfo != this.Model)
            {
                _service = new ModelIntroService(this.UserSettings, this.Model);
                this.DataContext = _service;
                LoadParamsFromModel();
            }
        }

        private void LoadParamsFromModel()
        {
            CustomParameters.Clear();
            var props = _service.GetCustomParams();
            if (props == null) return;

            foreach (var kvp in props)
            {
                CustomParameters.Add(new CustomParameter { Key = kvp.Key, Value = kvp.Value?.ToString() ?? "" });
            }
        }

        private async void AddModelButton_Click(object sender, RoutedEventArgs e)
        {
            if (_service == null) return;
            if (await Invoker.TestApiAvailabilityAsync(_service.EndPoint, _service.ApiKey))
            {
                _service.AddModel();
                Logger.Info("Model Add Success!" + $" Model Info:{_service.ModelName}");
            }
        }

        private void AddParamBtn_Click(object sender, RoutedEventArgs e)
        {
            NewParamKeyTB.Clear();
            NewParamValueTB.Clear();
            AddParamPopup.IsOpen = true;
            NewParamKeyTB.Focus();
        }

        private void ConfirmAddParam_Click(object sender, RoutedEventArgs e)
        {
            if (_service == null) return;
            string key = NewParamKeyTB.Text.Trim();
            string value = NewParamValueTB.Text.Trim();
            if (string.IsNullOrEmpty(key)) return;

            _service.AddOrUpdateParameter(key, value);
            LoadParamsFromModel();
            AddParamPopup.IsOpen = false;
        }

        private void RemoveParamButton_Click(object sender, RoutedEventArgs e)
        {
            if (_service == null) return;
            if (sender is FrameworkElement btn && btn.Tag is CustomParameter param)
            {
                _service.RemoveParameter(param.Key);
                LoadParamsFromModel();
            }
        }
    }

    public class ModelIntroService : INotifyPropertyChanged
    {
        public Model _modelInfo { get; set; }
        private UserSettings _settings { get; set; }
        public ModelIntroService(UserSettings settings, Model model) { _modelInfo = model; _settings = settings; }

        public void AddModel()
        {
            if (!_settings.AISettings.ModelsAdded.Contains(_modelInfo))
            {
                _settings.AISettings.ModelsAdded.Add(_modelInfo);
            }
        }
        public string NameTitle => _modelInfo.Name;
        public string Company => _modelInfo.Company;
        public string EndPoint { get => _modelInfo.EndPoint; set { _modelInfo.EndPoint = value; OnPropertyChanged(); } }
        public string ModelName { get => _modelInfo.ModelName; set { _modelInfo.ModelName = value; OnPropertyChanged(); } }
        public int ContentLen { get => _modelInfo.ContentLen; set { _modelInfo.ContentLen = value; OnPropertyChanged(); } }
        public int MaxToken { get => _modelInfo.MaxToken; set { _modelInfo.MaxToken = value; OnPropertyChanged(); } }
        public double Temp { get => _modelInfo.Temp; set { _modelInfo.Temp = value; OnPropertyChanged(); } }
        public string ApiKey { get => _modelInfo.ApiKey; set { _modelInfo.ApiKey = value; OnPropertyChanged(); } }
        public int MaxLen { get => _modelInfo.MaxLen; set { _modelInfo.MaxLen = value; OnPropertyChanged(); } }

        public Dictionary<string, string> GetCustomParams() => _modelInfo.CustomParams;

        public void RemoveParameter(string key) => _modelInfo.CustomParams.Remove(key);
        public void AddOrUpdateParameter(string key, string value)
        {
            if (_modelInfo.CustomParams.ContainsKey(key)) _modelInfo.CustomParams[key] = value;
            else _modelInfo.CustomParams.Add(key, value);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class CustomParameter
    {
        public string Key { get; set; }
        public string Value { get; set; }
    }
}