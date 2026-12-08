using LinePutScript.Localization.WPF;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Views.ChildPages;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{
    public class CompanyLogoConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string company = value as string ?? "";
            string fileName = "default.png";

            switch (company.ToLower())
            {
                case "openai": fileName = "openai.png"; break;
                case "deepseek": fileName = "DP.png"; break;
                case "moonshot": fileName = "moonshot.png"; break;
                case "bigmodel": fileName = "glm.png"; break;
                case "bytedance": fileName = "huoshan.png"; break;
                case "aliyun": fileName = "qwen.png"; break;
                case "baidu": fileName = "Baidu.png"; break;
                case "minimax": fileName = "minimax.png"; break;
                case "google": fileName = "gemini.png"; break;
                case "xai": fileName = "grok.PNG"; break;
                case "ollama": fileName = "ollama.png"; break;

            }

            try
            {

                string uri = $"pack://application:,,,/VPetSimulator.Plugin.AIUltimate;component/icon/{fileName}";
                return new BitmapImage(new Uri(uri));
            }
            catch
            {

                try
                {
                    return new BitmapImage(new Uri("pack://application:,,,/VPetSimulator.Plugin.AIUltimate;component/icon/default.png"));
                }
                catch
                {
                    return null;
                }
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    public partial class ModelView : UserControl
    {

        public static readonly DependencyProperty ModelProperty =
            DependencyProperty.Register("Model", typeof(Model), typeof(ModelView), new PropertyMetadata(null, OnDataChanged));

        public Model Model
        {
            get => (Model)GetValue(ModelProperty);
            set => SetValue(ModelProperty, value);
        }

        public static readonly DependencyProperty UserSettingsProperty =
            DependencyProperty.Register("UserSettings", typeof(UserSettings), typeof(ModelView), new PropertyMetadata(null, OnDataChanged));

        public UserSettings UserSettings
        {
            get => (UserSettings)GetValue(UserSettingsProperty);
            set => SetValue(UserSettingsProperty, value);
        }

        public ModelView()
        {
            InitializeComponent();
        }

        private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ModelView view)
            {
                if (view.Model != null)
                {
                    var service = new ModelViewService(view.UserSettings, view.Model);

                    if (view.RootGrid != null)
                    {
                        view.RootGrid.DataContext = service;
                    }
                }
            }
        }

        private void ModelEditButton_Click(object sender, RoutedEventArgs e)
        {

            if (Model == null)
            {
                MessageBox.Show("错误：当前模型数据为 null！".Translate());
                return;
            }
            if (UserSettings == null)
            {
                MessageBox.Show("错误：UserSettings 没有传进来，无法打开编辑窗口！请检查 XAML 绑定。".Translate());
                return;
            }

            var editWindow = new ModelEditWindow(Model, UserSettings)
            {
                Owner = Window.GetWindow(this)
            };
            editWindow.ShowDialog();
        }

    }

    public class ModelViewService : INotifyPropertyChanged
    {
        Model _modelInfo;
        public ModelViewService(UserSettings userSettings, Model model)
        {
            _modelInfo = model;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public string ModelName
        {
            get => _modelInfo.ModelName;
            set { _modelInfo.ModelName = value; OnPropertyChanged(); }
        }

        public string ModelRemark
        {
            get
            {
                if (!string.IsNullOrEmpty(_modelInfo.Remark))
                {
                    return _modelInfo.Remark;
                }
                else
                {
                    return _modelInfo.ModelName;
                }
            }
            set { _modelInfo.Remark = value; OnPropertyChanged(); }
        }
        public string ModelCompany
        {
            get => _modelInfo.Company;
            set { _modelInfo.Company = value; OnPropertyChanged(); }
        }
    }
}