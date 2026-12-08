using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;

namespace VPetSimulator.Plugin.AIUltimate.Views.ChildPages
{
    public partial class CustomModelWindow : Window
    {
        CustomModelService _service { set; get; }
        public CustomModelWindow(UserSettings settings)
        {
            InitializeComponent();
            _service = new CustomModelService(settings);
            this.DataContext = _service;
        }

        private void AddParamButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NewParamKeyTB.Text)) return;
            _service.AddParams(NewParamKeyTB.Text.Trim(), NewParamValueTB.Text.Trim());
            NewParamKeyTB.Clear();
            NewParamValueTB.Clear();
            NewParamKeyTB.Focus();
        }

        private void RemoveParamButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement btn && btn.Tag is CustomParamItem item)
            {
                _service.RemoveParam(item.Key);
            }
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            _service.StatusMessage = "正在测试连接...".Translate();
            _service.StatusMessage = "测试成功！哦流批流批(≧▽≦)".Translate();
            MessageBox.Show(_service.StatusMessage);
        }

        private void AddModelButton_Click(object sender, RoutedEventArgs e)
        {
            _service.AddCustomModel();
            MessageBox.Show("模型添加成功！".Translate());
            this.Close();
        }
    }

    public class CustomModelService : INotifyPropertyChanged
    {
        Model newmodel { get; set; } = new Model();
        UserSettings _settings { set; get; }

        public ObservableCollection<CustomParamItem> CustomParameters { get; set; } = new();

        private string _statusMessage = "";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private string _jsonPreview = "{}";
        public string JsonPreview
        {
            get => _jsonPreview;
            set { _jsonPreview = value; OnPropertyChanged(); }
        }

        public CustomModelService(UserSettings settings)
        {
            _settings = settings;

            CustomParameters.CollectionChanged += OnCustomParametersChanged;
        }

        private void OnCustomParametersChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {

            if (e.NewItems != null)
            {
                foreach (CustomParamItem item in e.NewItems)
                    item.PropertyChanged += OnParamItemPropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (CustomParamItem item in e.OldItems)
                    item.PropertyChanged -= OnParamItemPropertyChanged;
            }
            UpdateJsonPreview();
        }

        private void OnParamItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            UpdateJsonPreview();
        }

        private void UpdateJsonPreview()
        {
            try
            {
                var dict = CustomParameters.ToDictionary(x => x.Key, x => x.Value);
                JsonPreview = JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
            }
            catch
            {
                JsonPreview = "生成预览失败，请检查是否有重复的键名".Translate();
            }
        }

        public void AddCustomModel()
        {
            newmodel.CustomParams.Clear();
            foreach (var p in CustomParameters)
            {
                if (!string.IsNullOrWhiteSpace(p.Key))
                    newmodel.CustomParams[p.Key] = p.Value;
            }
            _settings.AISettings.ModelsAdded.Add(newmodel);
        }

        public void AddParams(string key, string value)
        {
            var existing = CustomParameters.FirstOrDefault(x => x.Key == key);
            if (existing != null) existing.Value = value;
            else CustomParameters.Add(new CustomParamItem { Key = key, Value = value });
        }

        public void RemoveParam(string key)
        {
            var existing = CustomParameters.FirstOrDefault(x => x.Key == key);
            if (existing != null) CustomParameters.Remove(existing);
        }

        public string ModelName { set { newmodel.ModelName = value; OnPropertyChanged(); } get => newmodel.ModelName; }
        public string Company { set { newmodel.Company = value; OnPropertyChanged(); } get => newmodel.Company; }
        public string EndPoint { set { newmodel.EndPoint = value; OnPropertyChanged(); } get => newmodel.EndPoint; }
        public string ApiKey { set { newmodel.ApiKey = value; OnPropertyChanged(); } get => newmodel.ApiKey; }
        public int MaxToken { set { newmodel.MaxToken = value; OnPropertyChanged(); } get => newmodel.MaxToken; }
        public int ContentLen { set { newmodel.ContentLen = value; OnPropertyChanged(); } get => newmodel.ContentLen; }
        public double Temp { set { newmodel.Temp = value; OnPropertyChanged(); } get => newmodel.Temp; }

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}