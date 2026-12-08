using LinePutScript.Localization.WPF;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VPetSimulator.Plugin.AIUltimate.Files;
using System.Collections.Specialized;
using System.Text.Json;

namespace VPetSimulator.Plugin.AIUltimate.Views.ChildPages
{
    public partial class ModelEditWindow : Window
    {
        Setter setter { set; get; }
        public ModelEditWindowService ModelEditWindowService { set; get; }

        public ModelEditWindow(Model modelInfo, UserSettings settings)
        {
            InitializeComponent();
            setter = new Setter(settings, SetterPage.Interaction);
            ModelEditWindowService = new ModelEditWindowService(modelInfo);
            this.DataContext = ModelEditWindowService;
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {

        }

        private void NumericTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !double.TryParse(e.Text, out _) && e.Text != "." && e.Text != "-";
        }

        private void IntegerTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !int.TryParse(e.Text, out _) && e.Text != "-";
        }

        private void NoThinkCB_Checked(object sender, RoutedEventArgs e) {  }
        private void NoThinkCB_Unchecked(object sender, RoutedEventArgs e) { }
        private void StreamOutputCB_CheckedChanged(object sender, RoutedEventArgs e) { }
        private void RemarksTB_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) { }

        private void AddParamButton_Click(object sender, RoutedEventArgs e)
        {
            string key = NewParamKeyTB.Text.Trim();
            string value = NewParamValueTB.Text.Trim();

            if (string.IsNullOrEmpty(key)) return;

            ModelEditWindowService.AddOrUpdateParameter(key, value);

            NewParamKeyTB.Clear();
            NewParamValueTB.Clear();
        }

        private void RemoveParamButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement btn && btn.Tag is CustomParamItem param)
            {
                ModelEditWindowService.RemoveParameter(param.Key);
            }
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            ModelEditWindowService.TestApiAvailabilityAsync().ContinueWith(task =>
            {
                bool isAvailable = task.Result;
                Dispatcher.Invoke(() =>
                {
                    if (isAvailable)
                        MessageBox.Show("测试成功！哦流批流批(≧▽≦)".Translate(), "Test Result".Translate(), MessageBoxButton.OK, MessageBoxImage.Information);
                    else
                        MessageBox.Show("测试失败啦，不妨再检查一下哪里有问题吧(°□°;)?".Translate(), "Test Result".Translate(), MessageBoxButton.OK, MessageBoxImage.Error);
                });
            });
        }

        private void GoToInteractionButton_Click(object sender, RoutedEventArgs e)
        {
            setter.ShowDialog();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            ModelEditWindowService.CancelEdit();
            this.Close();
        }
    }

    public class ModelEditWindowService : INotifyPropertyChanged
    {
        Model _modelInfo { set; get; }
        Model _infocopy { set; get; }

        public ObservableCollection<CustomParamItem> CustomParameters { get; set; } = new();

        private string _jsonPreview = "{}";
        public string JsonPreview
        {
            get => _jsonPreview;
            set { _jsonPreview = value; OnPropertyChanged(); }
        }

        public ModelEditWindowService(Model modelInfo)
        {
            _modelInfo = modelInfo;
            _infocopy = _modelInfo.Clone();

            CustomParameters.CollectionChanged += OnCustomParametersChanged;

            LoadParamsFromModel();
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
            SaveParamsToModel();
            UpdateJsonPreview();
        }

        private void OnParamItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {

            SaveParamsToModel();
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

        private void LoadParamsFromModel()
        {

            CustomParameters.CollectionChanged -= OnCustomParametersChanged;

            CustomParameters.Clear();
            if (_modelInfo.CustomParams != null)
            {
                foreach (var kvp in _modelInfo.CustomParams)
                {
                    var item = new CustomParamItem { Key = kvp.Key, Value = kvp.Value };
                    item.PropertyChanged += OnParamItemPropertyChanged;
                    CustomParameters.Add(item);
                }
            }

            CustomParameters.CollectionChanged += OnCustomParametersChanged;
            UpdateJsonPreview();
        }

        public void AddOrUpdateParameter(string key, string value)
        {
            var existing = CustomParameters.FirstOrDefault(p => p.Key == key);
            if (existing != null)
            {
                existing.Value = value;
            }
            else
            {
                CustomParameters.Add(new CustomParamItem { Key = key, Value = value });
            }
        }

        public void RemoveParameter(string key)
        {
            var existing = CustomParameters.FirstOrDefault(p => p.Key == key);
            if (existing != null)
            {
                CustomParameters.Remove(existing);
            }
        }

        private void SaveParamsToModel()
        {
            _modelInfo.CustomParams.Clear();
            foreach (var param in CustomParameters)
            {
                if (!string.IsNullOrWhiteSpace(param.Key))
                    _modelInfo.CustomParams[param.Key] = param.Value;
            }
        }

        public void CancelEdit()
        {
            _modelInfo.CopyFrom(_infocopy);
            LoadParamsFromModel();
        }

        public async Task<bool> TestApiAvailabilityAsync()
        {
            return await Invoker.TestApiAvailabilityAsync(_modelInfo.EndPoint, _modelInfo.ApiKey, cancellationToken: default);
        }

        public string ModelName { get => _modelInfo.ModelName; set { _modelInfo.ModelName = value; OnPropertyChanged(); } }
        public string Company { get => _modelInfo.Company; set { _modelInfo.Company = value; OnPropertyChanged(); } }

        public string Endpoint { get => _modelInfo.EndPoint; set { _modelInfo.EndPoint = value; OnPropertyChanged(); } }

        public string ApiKey { get => _modelInfo.ApiKey; set { _modelInfo.ApiKey = value; OnPropertyChanged(); } }
        public string Remark { get => _modelInfo.Remark; set { _modelInfo.Remark = value; OnPropertyChanged(); } }

        public double Temperature { get => _modelInfo.Temp; set { _modelInfo.Temp = value; OnPropertyChanged(); } }
        public int ContentLen { get => _modelInfo.ContentLen; set { _modelInfo.ContentLen = value; OnPropertyChanged(); } }
        public int MaxToken { get => _modelInfo.MaxToken; set { _modelInfo.MaxToken = value; OnPropertyChanged(); } }

        public int MaxLen { get => _modelInfo.MaxLen; set { _modelInfo.MaxLen = value; OnPropertyChanged(); } }

        public bool IsNoThinkAnimation { get => _modelInfo.IsNoThinkAnimation; set { _modelInfo.IsNoThinkAnimation = value; OnPropertyChanged(); } }
        public bool IsStreamOutput { get => _modelInfo.IsStreamOutput; set { _modelInfo.IsStreamOutput = value; OnPropertyChanged(); } }

        public bool IsVision
        {
            get => _modelInfo.IsVision;
            set { _modelInfo.IsVision = value; OnPropertyChanged(); }
        }

        public bool IsChat
        {
            get => _modelInfo.IsChat;
            set { _modelInfo.IsChat = value; OnPropertyChanged(); }
        }

        public bool IsSelfDeciding
        {
            get => _modelInfo.IsSelfDeciding;
            set { _modelInfo.IsSelfDeciding = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
    public class CustomParamItem : INotifyPropertyChanged
    {
        private string _key;
        public string Key
        {
            get => _key;
            set { _key = value; OnPropertyChanged(); }
        }

        private string _value;
        public string Value
        {
            get => _value;
            set { _value = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}