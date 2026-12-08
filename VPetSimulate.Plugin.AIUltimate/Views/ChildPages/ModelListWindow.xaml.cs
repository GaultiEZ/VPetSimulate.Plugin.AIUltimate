using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Views.Controler;

namespace VPetSimulator.Plugin.AIUltimate.Views.ChildPages
{
    public partial class ModelListWindow : Window
    {
        ModelListWindowService _service { set; get; }
        CustomModelWindow customModelWindow { set; get; }
        UserSettings _settings { set; get; }

        public ModelListWindow(UserSettings settings)
        {
            InitializeComponent();
            _settings = settings;
            _service = new ModelListWindowService(settings);

            LoadCompanyListBox();

            RefreshList(_service.GetModelList());
        }

        private void RefreshList(List<Model> models)
        {

            var dataList = models.Select(m => new ModelListItem { Model = m, Settings = _settings }).ToList();
            ModelList.ItemsSource = dataList;
        }

        private void CompanyListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CompanyListBox.SelectedItem == null) return;

            string selectedCompany = CompanyListBox.SelectedItem.ToString();
            var filteredList = selectedCompany == "None" ? _service.GetModelList() : _service.GetFliterModel(selectedCompany);

            RefreshList(filteredList);
        }

        public void LoadCompanyListBox()
        {
            CompanyListBox.Items.Clear();
            CompanyListBox.Items.Add("None");
            foreach (var item in _service.GetAllCompany())
            {
                CompanyListBox.Items.Add(item);
            }
            CompanyListBox.SelectedIndex = 0;
        }

        private void OpenOllamaModelButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Ollama 模型添加功能开发中~".Translate());
        }

        private void OpenCustomModelButton_Click(object sender, RoutedEventArgs e)
        {
            if (customModelWindow == null) customModelWindow = new CustomModelWindow(_settings);
            customModelWindow.ShowDialog();
            RefreshList(_service.GetModelList());
        }

        private System.Timers.Timer _searchTimer;
        private void TextBlock_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {

        }
    }

    public class ModelListItem
    {
        public Model Model { get; set; }
        public UserSettings Settings { get; set; }
    }

    public class ModelListWindowService
    {
        public UserSettings _settings { set; get; }
        public ModelListWindowService(UserSettings settings) { _settings = settings; }

        public List<Model> ModelList { get; } = Models.List;

        public List<Model> GetModelList() => ModelList;

        public List<string> GetAllCompany() => Models.GetAllCompany();

        public List<Model> GetFliterModel(string key)
        {
            return ModelList.Where(m => m.Company == key).ToList();
        }

        public List<Model> GetModelSearch(string searchword)
        {
            if (string.IsNullOrWhiteSpace(searchword)) return ModelList;
            return ModelList.Where(m => (m.ModelName != null && m.ModelName.Contains(searchword, StringComparison.OrdinalIgnoreCase)) || (m.Company != null && m.Company.Contains(searchword, StringComparison.OrdinalIgnoreCase))).ToList();
        }
    }
}