using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using VPetSimulate.Plugin.AIUltimate.Voice;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;
using VPetSimulator.Plugin.AIUltimate.Views.ChildPages;
using VPetSimulator.Plugin.AIUltimate.Views.Controler;
using VPetSimulator.Plugin.AIUltimate.Voice;

namespace VPetSimulator.Plugin.AIUltimate.Views
{
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

    }
    public partial class Setter : Window
    {

        public SetterService _service { get; set; }
        ModelListWindow ModelListWindow { get; set; }
        StellarGaze StellarGaze { get; set; }
        private HotkeyManager _hotkeyManager;

        private UserSettings _currentSettings;

        public Setter(UserSettings settings, SetterPage initialPage = SetterPage.Default, HotkeyManager hotkeyManager = null)
        {
            InitializeComponent();
            _currentSettings = settings;
            _service = new SetterService(settings);
            this.DataContext = _service;

            int index = (int)initialPage;
            if (index >= 0 && index < TabControl.Items.Count)
            {
                TabControl.SelectedIndex = index;
            }
            _hotkeyManager = hotkeyManager;

            TabControl.SelectionChanged += TabControl_SelectionChanged;
            this.Closed += (s, e) => STTHelper.Instance.StopVolumePreview();
        }

        private bool TripleConfirm(string context)
        {
            var r1 = MessageBoxX.Show("要删除你们之间已有的记忆吗? (；・∀・)".Translate(), "清空{0}".Translate(context), MessageBoxButton.YesNo, MessageBoxIcon.Warning);
            if (r1 != MessageBoxResult.Yes) return false;

            var r2 = MessageBoxX.Show("真的要删吗？(´・ω・`)".Translate(), "清空{0}".Translate(context), MessageBoxButton.YesNo, MessageBoxIcon.Question);
            if (r2 != MessageBoxResult.Yes) return false;

            var r3 = MessageBoxX.Show("那真的要删了哦 (╬ Ò ‸ Ó)".Translate(), "危险操作".Translate(), MessageBoxButton.YesNo, MessageBoxIcon.Error);
            return r3 == MessageBoxResult.Yes;
        }

        private void ClearLocalChat_Click(object sender, RoutedEventArgs e)
        {
            if (!TripleConfirm("本地聊天记录".Translate())) return;

            _currentSettings.AISettings.Messages.Messages.Clear();
            _currentSettings.AISettings.ArchivedMessages.Clear();
            _service.SaveSettings();
            MessageBoxX.Show("本地聊天记录已全部清空啦！".Translate(), "完成".Translate());
        }

        private void ClearQQChat_Click(object sender, RoutedEventArgs e)
        {
            if (!TripleConfirm("QQ聊天记录".Translate())) return;

            _currentSettings.BridgeSettings.PrivateChatHistory.Clear();
            _currentSettings.BridgeSettings.GroupChatHistory.Clear();
            _service.SaveSettings();
            MessageBoxX.Show("QQ 聊天记录已全部清空啦！".Translate(), "完成".Translate());
        }
        private void DeleteQQImpression_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is QQUserImpression imp)
            {

                var result = Panuon.WPF.UI.MessageBoxX.Show(
                    "确定要彻底抹除 AI 对 {0} 的印象吗？".Translate(imp.Nickname),
                    "清除记忆".Translate(),
                    MessageBoxButton.YesNo,
                    MessageBoxIcon.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _service.DeleteQQImpression(imp);
                }
            }
        }
        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

            if (TabControl.SelectedIndex == 4)
            {
                STTHelper.Instance.StartVolumePreview();
            }
            else
            {
                STTHelper.Instance.StopVolumePreview();
            }
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            StellarGaze = new StellarGaze(_currentSettings, _currentSettings.WorldModel);
            StellarGaze.ShowDialog();
        }

        private void ModelAddButton_Click(object sender, RoutedEventArgs e)
        {
            ModelListWindow = new ModelListWindow(_currentSettings);
            ModelListWindow.ShowDialog();
        }

        private void DelModelButton_Click(object sender, RoutedEventArgs e)
        {
            if (ModelCreatedList.SelectedItem is Model model)
            {
                _service.DeleteModel(model);
            }
            else
            {
                MessageBox.Show("请先选择要删除的模型哦！（；´д｀）ゞ".Translate());
            }
        }

        private void STTTestButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("STT 功能尚未完全配置哦~".Translate());
        }

        private void TestVoiceButton_Click(object sender, RoutedEventArgs e)
        {

            if (VoiceList.SelectedItem is Voice.Voice selectedVoice)
            {
                _service.TestTTS("今天天气真好".Translate(), selectedVoice.ShortName);
            }
            else
            {
                MessageBox.Show("请先在下方的列表中选择一个音色哦！".Translate());
            }
        }
        private void AddSTTProvider_Click(object sender, RoutedEventArgs e) => _service.AddSTTProvider();
        private void RemoveSTTProvider_Click(object sender, RoutedEventArgs e) => _service.RemoveSTTProvider();

        private async void RefreshVoiceListButton_Click(object sender, RoutedEventArgs e)
        {

            var voiceList = await _service.GetVoives();

            _service.Voices = voiceList;

            var currentVoice = _service.Voices.FirstOrDefault(v => v.ShortName == _service.CurrentVoiceName);
            if (currentVoice != null)
            {
                _service.SelectedVoice = currentVoice;
            }
            else if (_service.Voices.Any())
            {

                _service.SelectedVoice = _service.Voices.First();
            }
        }

        private void OpenPersonalityManager_Click(object sender, RoutedEventArgs e)
        {

        }

        private void RefreshProcessButton_Click(object sender, RoutedEventArgs e) => _service.RefreshProcesses();
        private void AddMappingButton_Click(object sender, RoutedEventArgs e) => _service.AddMapping();
        private void RemoveMappingButton_Click(object sender, RoutedEventArgs e) => _service.RemoveMapping();

        private void ExportsettingsButton_Click(object sender, RoutedEventArgs e)
        {
            _service.SaveSettings();
            _service.OpenSpecificFolder();
        }

        private void ImportsettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择要导入的 AIUltimate 设置文件".Translate(),
                Filter = string.Join("|",
                    "JSON 文件 (*.json)".Translate(), "*.json",
                    "所有文件 (*.*)".Translate(), "*.*"),
                DefaultExt = ".json"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    string jsonContent = File.ReadAllText(openFileDialog.FileName);
                    var newSettings = System.Text.Json.JsonSerializer.Deserialize<UserSettings>(jsonContent);

                    if (newSettings != null)
                    {
                        _service.ImpSettings(newSettings);
                        MessageBox.Show("设置导入成功！(๑•̀ㅂ•́)و✧重启设置页就能看到了！".Translate(), "成功".Translate(), MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("文件内容为空或格式不正确哦。".Translate(), "提示".Translate(), MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导入失败啦，可能是文件损坏了：\n{0}".Translate(ex.Message), "错误".Translate(), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ResetsettingsButton_Click(object sender, RoutedEventArgs e)
        {

            var result1 = Panuon.WPF.UI.MessageBoxX.Show(
                "警告：该操作将重置所有插件设置，包括模型配置、API Key 以及所有个性化选项。\n确定要继续吗？(；・∀・)".Translate(),
                "重置设置".Translate(),
                MessageBoxButton.YesNo,
                MessageBoxIcon.Warning);

            if (result1 != MessageBoxResult.Yes) return;

            var result2 = Panuon.WPF.UI.MessageBoxX.Show(
                "再次确认：重置后，你当前的所有数据将被清空且无法恢复。真的不再考虑一下吗？(´・ω・`)".Translate(),
                "操作确认".Translate(),
                MessageBoxButton.YesNo,
                MessageBoxIcon.Question);

            if (result2 != MessageBoxResult.Yes) return;

            var result3 = Panuon.WPF.UI.MessageBoxX.Show(
                "最后一次警告：点击“是”后，数据将立刻被彻底销毁！请确认你的操作！(╬ Ò ‸ Ó)".Translate(),
                "危险操作".Translate(),
                MessageBoxButton.YesNo,
                MessageBoxIcon.Error);

            if (result3 != MessageBoxResult.Yes) return;

            try
            {
                _service.ResetSettings();
                this.DataContext = _service;
                Panuon.WPF.UI.MessageBoxX.Show(
                    "设置已成功重置为默认状态。一切重新开始啦 (๑•̀ㅂ•́)و✧".Translate(),
                    "重置成功".Translate(),
                    MessageBoxButton.OK);
            }
            catch (Exception ex)
            {
                Panuon.WPF.UI.MessageBoxX.Show("重置失败：{0}".Translate(ex.Message), "系统错误".Translate(), MessageBoxButton.OK, Panuon.WPF.UI.MessageBoxIcon.Error);
            }
        }

        private void CreateBackupButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _service.CreateBackup();
                MessageBox.Show("备份创建成功！".Translate(), "提示".Translate(), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("备份失败：{0}".Translate(ex.Message));
            }
        }

        private void ExportBackupButton_Click(object sender, RoutedEventArgs e)
        {
            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "导出备份文件".Translate(),
                Filter = string.Join("|", "JSON 文件 (*.json)".Translate(), "*.json"),
                FileName = $"AIUltimate_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.json"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    File.Copy(_service.SettingsFilePath, saveFileDialog.FileName, true);
                    MessageBox.Show("备份导出成功！".Translate(), "成功".Translate(), MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：{0}".Translate(ex.Message));
                }
            }
        }

        private void OpenBackupFolderButton_Click(object sender, RoutedEventArgs e)
        {
            _service.OpenSpecificFolder();
        }

        private Point _startPoint;

        private void ScenarioButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(null);
        }

        private void ScenarioButton_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                Point currentPoint = e.GetPosition(null);

                if (Math.Abs(currentPoint.X - _startPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(currentPoint.Y - _startPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    if (sender is Button btn && btn.Tag is string tag)
                    {

                        DragDrop.DoDragDrop(btn, tag, DragDropEffects.Copy);
                    }
                }
            }
        }
        private void DeleteZone_DragEnter(object sender, DragEventArgs e) { }
        private void DeleteZone_DragOver(object sender, DragEventArgs e) { }
        private void DeleteZone_Drop(object sender, DragEventArgs e) { }
        private void HotkeyTB_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;

            uint modifiers = 0;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) modifiers |= 0x0002;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) modifiers |= 0x0004;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) modifiers |= 0x0001;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) modifiers |= 0x0008;

            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin)
            {
                return;
            }

            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);

            _currentSettings.sTTSetting.HotkeyModifiers = modifiers;
            _currentSettings.sTTSetting.HotkeyKey = vk;
            _service.OnPropertyChanged(nameof(SetterService.STTHotkeyText));

            _hotkeyManager?.Register(modifiers, vk);
        }
    }

    public class SetterService : INotifyPropertyChanged
    {

        private int _currentVolume = 0;
        public int CurrentVolume
        {
            get => _currentVolume;
            set { _currentVolume = value; OnPropertyChanged(); }
        }
        private  UserSettings _settings;
        private const string SettingsFileName = "AIUltimateSettings.json";
        private const string BackupFolderName = "AIUltimate_Backups";

        public SetterService(UserSettings settings)
        {
            _settings = settings;

            UpdateWatchModelFlag();
            STTHelper.Instance.OnVolumeChanged += (vol) =>
            {
                CurrentVolume = vol;
            };
        }
        public UserSettings CurrentSettings => _settings;

        public string SettingsFilePath => Path.Combine(Environment.CurrentDirectory, SettingsFileName);
        private void UpdateWatchModelFlag()
        {
            if (_settings.AISettings.ModelsAdded != null)
            {

                foreach (var m in _settings.AISettings.ModelsAdded)
                {
                    m.IsCheck = false;
                }
            }

            if (_settings.WatchFuncSetting.Watcher != null)
            {
                _settings.WatchFuncSetting.Watcher.IsCheck = true;
            }
        }
        public void SaveSettings()
        {
            FileControler.SaveFiles(_settings, SettingsFileName);
        }

        public void ResetSettings()
        {
            _settings = new UserSettings();
            SaveSettings();
        }

        public void ImpSettings(UserSettings settings)
        {
            _settings = settings;
            SaveSettings();
        }

        public void CreateBackup()
        {
            SaveSettings();
            string backupDir = Path.Combine(Environment.CurrentDirectory, BackupFolderName);
            if (!Directory.Exists(backupDir)) Directory.CreateDirectory(backupDir);

            string backupFile = Path.Combine(backupDir, $"Backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.Copy(SettingsFilePath, backupFile, true);
        }

        public async Task<List<Voice.Voice>> GetVoives()
        {
            return await EdgeTtsHelper.GetAvailableVoicesAsync();
        }
        public async void TestTTS(string text, string voicename)
        {
            EdgeTtsHelper.DefaultVoiceName = voicename;
            EdgeTtsHelper.Rate = _settings.TTSSettings.Rate;
            EdgeTtsHelper.Volume = (int)_settings.TTSSettings.Volume;
            EdgeTtsHelper.Pitch = (int)_settings.TTSSettings.Pitch;

            await EdgeTtsHelper.SpeakAsync(text);
        }

        public void OpenSpecificFolder()
        {
            try
            {
                string targetPath = Environment.CurrentDirectory;
                if (!Directory.Exists(targetPath)) return;

                Process.Start(new ProcessStartInfo
                {
                    FileName = targetPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开文件夹失败：{0}".Translate(ex.Message));
            }
        }

        public void DeleteModel(Model model)
        {
            _settings.AISettings.ModelsAdded.Remove(model);
            if (_settings.AISettings.CurrentModel == model)
            {
                _settings.AISettings.CurrentModel = _settings.AISettings.ModelsAdded.FirstOrDefault();
            }
            OnPropertyChanged(nameof(ModelsAdded));
        }

        public bool IsEnableDIYSystemMessage { get => _settings.IsEnableDIYSystemMessage; set { _settings.IsEnableDIYSystemMessage = value; OnPropertyChanged(); } }
        public string DIYSystemMessage { get => _settings.DIYSystemMessage; set { _settings.DIYSystemMessage = value; OnPropertyChanged(); } }

        public string PetName { get => _settings.PetInfo.Name; set { _settings.PetInfo.Name = value; OnPropertyChanged(); } }
        public string AdoptDay { get => _settings.PetInfo.ImportantDay; set { _settings.PetInfo.ImportantDay = value; OnPropertyChanged(); } }
        public string PetNickName { get => _settings.PetInfo.NickName; set { _settings.PetInfo.NickName = value; OnPropertyChanged(); } }
        public string PetLooks { get => _settings.PetInfo.Looks; set { _settings.PetInfo.Looks = value; OnPropertyChanged(); } }
        public string PetSpeakStyle { get => _settings.PetInfo.SpeakStyle; set { _settings.PetInfo.SpeakStyle = value; OnPropertyChanged(); } }
        public string PetHobby { get => _settings.PetInfo.Hobby; set { _settings.PetInfo.Hobby = value; OnPropertyChanged(); } }
        public string PetPersonality { get => _settings.PetInfo.Personality; set { _settings.PetInfo.Personality = value; OnPropertyChanged(); } }
        public string PetMoreSet { get => _settings.PetInfo.Else; set { _settings.PetInfo.Else = value; OnPropertyChanged(); } }

        public string MasterName { get => _settings.MasterInfo.Name; set { _settings.MasterInfo.Name = value; OnPropertyChanged(); } }
        public string MasterBirthday { get => _settings.MasterInfo.ImportantDay; set { _settings.MasterInfo.ImportantDay = value; OnPropertyChanged(); } }
        public string MasterNickName { get => _settings.MasterInfo.NickName; set { _settings.MasterInfo.NickName = value; OnPropertyChanged(); } }
        public string MasterHobby { get => _settings.MasterInfo.Hobby; set { _settings.MasterInfo.Hobby = value; OnPropertyChanged(); } }
        public string MasterPersonality { get => _settings.MasterInfo.Personality; set { _settings.MasterInfo.Personality = value; OnPropertyChanged(); } }
        public string MasterMoreSet { get => _settings.MasterInfo.Else; set { _settings.MasterInfo.Else = value; OnPropertyChanged(); } }

        public ObservableCollection<Model> ModelsAdded { get => _settings.AISettings.ModelsAdded; set { _settings.AISettings.ModelsAdded = value; OnPropertyChanged(); } }
        public Model CurrentModel { get => _settings.AISettings.CurrentModel; set { _settings.AISettings.CurrentModel = value; OnPropertyChanged(); } }
        public bool EnableViolateContent { get => _settings.EnableViolateContent; set { _settings.EnableViolateContent = value; OnPropertyChanged(); } }

        public ObservableCollection<ProviderSettings> STTProviders => new(_settings.sTTSetting.ProvidersSettings.Values);
        public bool IsCallPetEnable { get => _settings.CallPetSetting.IsCallPet; set { _settings.CallPetSetting.IsCallPet = value; OnPropertyChanged(); } }
        public string CallPetNames { get => _settings.CallPetSetting.CallPetNames; set { _settings.CallPetSetting.CallPetNames = value; OnPropertyChanged(); } }

        public string CallPetPresetResponse { get => _settings.CallPetSetting.RequestContent; set { _settings.CallPetSetting.RequestContent = value; OnPropertyChanged(); } }

        public bool IsCallPetModePresetWithHistory
        {
            get => _settings.CallPetSetting.RequestModeIndex == 1;
            set { if (value) { _settings.CallPetSetting.RequestModeIndex = 1; OnPropertyChanged(); OnPropertyChanged(nameof(IsCallPetModePresetNoHistory)); OnPropertyChanged(nameof(IsCallPetModeStartChat)); } }
        }

        public bool IsCallPetModePresetNoHistory
        {
            get => _settings.CallPetSetting.RequestModeIndex == 2;
            set { if (value) { _settings.CallPetSetting.RequestModeIndex = 2; OnPropertyChanged(); OnPropertyChanged(nameof(IsCallPetModePresetWithHistory)); OnPropertyChanged(nameof(IsCallPetModeStartChat)); } }
        }

        public bool IsCallPetModeStartChat
        {
            get => _settings.CallPetSetting.RequestModeIndex == 3;
            set { if (value) { _settings.CallPetSetting.RequestModeIndex = 3; OnPropertyChanged(); OnPropertyChanged(nameof(IsCallPetModePresetWithHistory)); OnPropertyChanged(nameof(IsCallPetModePresetNoHistory)); } }
        }
        public ProviderSettings SelectedSTTProvider
        {
            get => _settings.sTTSetting.ProvidersSettings.ContainsKey(_settings.sTTSetting.CurrentProviderIndex)
                ? _settings.sTTSetting.ProvidersSettings[_settings.sTTSetting.CurrentProviderIndex] : null;
            set
            {
                if (value != null)
                {
                    var index = _settings.sTTSetting.ProvidersSettings.FirstOrDefault(x => x.Value == value).Key;
                    _settings.sTTSetting.CurrentProviderIndex = index;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(STTProviderType));
                    OnPropertyChanged(nameof(STTApiKey));
                    OnPropertyChanged(nameof(STTSecret));
                    OnPropertyChanged(nameof(STTAppId));
                    OnPropertyChanged(nameof(STTEndpoint));
                }
            }
        }
        public bool IsAutoSend { get => _settings.sTTSetting.IsAutoSend; set { _settings.sTTSetting.IsAutoSend = value; OnPropertyChanged(); } }

        public int STTSilenceThreshold
        {
            get => SelectedSTTProvider?.SilenceThreshold ?? 300;
            set { if (SelectedSTTProvider != null) { SelectedSTTProvider.SilenceThreshold = value; OnPropertyChanged(); } }
        }

        public double STTSilenceTimeout
        {
            get => SelectedSTTProvider?.SilenceTimeoutSec ?? 1.5;
            set { if (SelectedSTTProvider != null) { SelectedSTTProvider.SilenceTimeoutSec = value; OnPropertyChanged(); } }
        }
        public string STTHotkeyText
        {
            get
            {
                string mods = "";
                if ((_settings.sTTSetting.HotkeyModifiers & 0x0002) != 0) mods += "Ctrl + ";
                if ((_settings.sTTSetting.HotkeyModifiers & 0x0004) != 0) mods += "Shift + ";
                if ((_settings.sTTSetting.HotkeyModifiers & 0x0001) != 0) mods += "Alt + ";

                Key key = KeyInterop.KeyFromVirtualKey((int)_settings.sTTSetting.HotkeyKey);
                return $"{mods}{key}";
            }
        }

        private static readonly string[] SttProviderKeys =
        {
            "OpenAI Whisper", "本地 Whisper 兼容接口", "百度短语音", "腾讯云语音识别", "讯飞语音听写"
        };

        public List<string> STTProviderTypes => SttProviderKeys.Select(key => key.Translate()).ToList();

        private static string ToSttProviderKey(string displayName)
        {
            return SttProviderKeys.FirstOrDefault(key => key.Translate() == displayName) ?? displayName;
        }

        public string STTProviderType
        {
            get => string.IsNullOrEmpty(SelectedSTTProvider?.ProviderType) ? null : SelectedSTTProvider.ProviderType.Translate();
            set
            {
                if (SelectedSTTProvider != null)
                {
                    string providerKey = ToSttProviderKey(value);
                    SelectedSTTProvider.ProviderType = providerKey;
                    OnPropertyChanged();

                    switch (providerKey)
                    {
                        case "本地 Whisper 兼容接口":
                            STTEndpoint = "http://127.0.0.1:8000/v1/audio/transcriptions";
                            break;
                        case "OpenAI Whisper":
                            STTEndpoint = "https://api.openai.com/v1/audio/transcriptions";
                            break;
                        case "百度短语音":
                            STTEndpoint = "https://vop.baidu.com/server_api";
                            break;
                        case "腾讯云语音识别":
                            STTEndpoint = "https://asr.tencentcloudapi.com";
                            break;
                        case "讯飞语音听写":
                            STTEndpoint = "wss://iat-api.xfyun.cn/v2/iat";
                            break;
                        default:
                            STTEndpoint = "";
                            break;
                    }
                }
            }
        }
        public string STTApiKey { get => SelectedSTTProvider?.ApiKey; set { if (SelectedSTTProvider != null) { SelectedSTTProvider.ApiKey = value; OnPropertyChanged(); } } }
        public string STTSecret { get => SelectedSTTProvider?.Secret; set { if (SelectedSTTProvider != null) { SelectedSTTProvider.Secret = value; OnPropertyChanged(); } } }
        public string STTAppId { get => SelectedSTTProvider?.AppId; set { if (SelectedSTTProvider != null) { SelectedSTTProvider.AppId = value; OnPropertyChanged(); } } }
        public string STTEndpoint { get => SelectedSTTProvider?.Endpoint; set { if (SelectedSTTProvider != null) { SelectedSTTProvider.Endpoint = value; OnPropertyChanged(); } } }

        public void AddSTTProvider()
        {
            var newIndex = _settings.sTTSetting.ProvidersSettings.Count == 0 ? 0 : _settings.sTTSetting.ProvidersSettings.Keys.Max() + 1;
            var newProvider = new ProviderSettings { ProviderType = "OpenAI Whisper" };
            _settings.sTTSetting.ProvidersSettings.Add(newIndex, newProvider);
            OnPropertyChanged(nameof(STTProviders));
            SelectedSTTProvider = newProvider;
        }

        public void RemoveSTTProvider()
        {
            if (SelectedSTTProvider == null || _settings.sTTSetting.ProvidersSettings.Count <= 1) return;
            _settings.sTTSetting.ProvidersSettings.Remove(_settings.sTTSetting.CurrentProviderIndex);
            OnPropertyChanged(nameof(STTProviders));
            SelectedSTTProvider = _settings.sTTSetting.ProvidersSettings.FirstOrDefault().Value;
        }

        public bool IsInitiativeActive { get => _settings.IsActiveTalk; set { _settings.IsActiveTalk = value; OnPropertyChanged(); } }
        public bool IsRndActiveInterval { get => _settings.IsRndActiveInterval; set { _settings.IsRndActiveInterval = value; OnPropertyChanged(); } }
        public int ActiveFrequency { get => _settings.IntervalActive; set { _settings.IntervalActive = value; OnPropertyChanged(); } }
        public bool IsBiologicalActionEnabled { get => _settings.PersonalitySettings.IsBiologicalActionEnabled; set { _settings.PersonalitySettings.IsBiologicalActionEnabled = value; OnPropertyChanged(); } }

        public int MaxBackupCount { get => _settings.CacheFileNum; set { _settings.CacheFileNum = value; OnPropertyChanged(); } }
        public int ModelCount => _settings.AISettings.ModelsAdded.Count;
        public string LastSaveTime => "刚刚".Translate();

        public bool IsTTSEnable { get => _settings.TTSSettings.IsOn; set { _settings.TTSSettings.IsOn = value; OnPropertyChanged(); } }
        public double VoiceRate { get => _settings.TTSSettings.Rate; set { _settings.TTSSettings.Rate = (int)value; OnPropertyChanged(); } }
        public double VoiceVolume { get => _settings.TTSSettings.Volume; set { _settings.TTSSettings.Volume = value; OnPropertyChanged(); } }

        public double VoicePitch { get => _settings.TTSSettings.Pitch; set { _settings.TTSSettings.Pitch = value; OnPropertyChanged(); } }
        public bool IsTTSAutoPlay { get => _settings.TTSSettings.AutoPlay; set { _settings.TTSSettings.AutoPlay = value; OnPropertyChanged(); } }
        public bool IsTTSInterrupt { get => _settings.TTSSettings.EnableBreak; set { _settings.TTSSettings.EnableBreak = value; OnPropertyChanged(); } }

        public string CurrentVoiceName => _settings.TTSSettings.VoiceName ?? "zh-CN-XiaoxiaoNeural";
        public string CurrentVoiceGender => "Female";
        public string CurrentVoiceLocale => "zh-CN";
        private List<Voice.Voice> _voices = new();
        public List<Voice.Voice> Voices
        {
            get => _voices;
            set { _voices = value; OnPropertyChanged(); }
        }

        private Voice.Voice _selectedVoice;
        public Voice.Voice SelectedVoice
        {
            get => _selectedVoice;
            set
            {
                if (value != null)
                {
                    _selectedVoice = value;
                    _settings.TTSSettings.VoiceName = value.ShortName;
                    OnPropertyChanged(nameof(SelectedVoice));
                    OnPropertyChanged(nameof(CurrentVoiceName));
                }
            }
        }

        public List<string> VoiceLocales { get; set; } = new List<string> { "全部".Translate(), "中文".Translate(), "英文".Translate(), "日文".Translate() };
        public string SelectedVoiceLocale { get; set; }
        public string TTSEngineStatus { get; set; } = "未初始化".Translate();
        public string TTSLastPlay { get; set; } = "从未播放".Translate();

        public bool IsWaitLoad { get => _settings.TTSSettings.IsWaitLoad; set { _settings.TTSSettings.IsWaitLoad = value; OnPropertyChanged(); } }

        public bool IsWatchModeEnable { get => _settings.WatchFuncSetting.IsOn; set { _settings.WatchFuncSetting.IsOn = value; OnPropertyChanged(); } }
        public Model WatchModel { get => _settings.WatchFuncSetting.Watcher; set { _settings.WatchFuncSetting.Watcher = value; OnPropertyChanged(); UpdateWatchModelFlag(); } }

        private List<string> _runningProcesses = new List<string>();
        public List<string> RunningProcesses { get => _runningProcesses; set { _runningProcesses = value; OnPropertyChanged(); } }

        private string _selectedProcess;
        public string SelectedProcess { get => _selectedProcess; set { _selectedProcess = value; OnPropertyChanged(); } }

        private string _activityDescription;
        public string ActivityDescription { get => _activityDescription; set { _activityDescription = value; OnPropertyChanged(); } }

        public ObservableCollection<ProcessMappingItem> ProcessMappings { get; set; } = new();

        private ProcessMappingItem _selectedMapping;
        public ProcessMappingItem SelectedMapping { get => _selectedMapping; set { _selectedMapping = value; OnPropertyChanged(); } }

        public void RefreshProcesses()
        {
            var processes = System.Diagnostics.Process.GetProcesses()
                .Where(p => p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrEmpty(p.MainWindowTitle))
                .Select(p => p.ProcessName)
                .Distinct()
                .OrderBy(p => p)
                .ToList();
            RunningProcesses = processes;
        }

        public void AddMapping()
        {
            if (string.IsNullOrWhiteSpace(SelectedProcess) || string.IsNullOrWhiteSpace(ActivityDescription))
                return;

            _settings.WatchFuncSetting.ProcessMappings[SelectedProcess] = ActivityDescription;

            LoadMappingsToUI();
            ActivityDescription = string.Empty;
        }

        public void RemoveMapping()
        {
            if (SelectedMapping == null) return;

            _settings.WatchFuncSetting.ProcessMappings.Remove(SelectedMapping.ProcessName);
            LoadMappingsToUI();
        }

        public void LoadMappingsToUI()
        {
            ProcessMappings.Clear();
            foreach (var kvp in _settings.WatchFuncSetting.ProcessMappings)
            {
                ProcessMappings.Add(new ProcessMappingItem
                {
                    ProcessName = kvp.Key,
                    Activity = kvp.Value
                });
            }
        }

        public bool IsMemorySummarizeEnabled { get => _settings.PersonalitySettings.IsMemorySummarizeEnabled; set { _settings.PersonalitySettings.IsMemorySummarizeEnabled = value; OnPropertyChanged(); } }
        public int MemorySummarizeInterval { get => _settings.PersonalitySettings.MemorySummarizeInterval; set { _settings.PersonalitySettings.MemorySummarizeInterval = value; OnPropertyChanged(); } }
        public bool IsInsideJokeEnabled { get => _settings.PersonalitySettings.IsInsideJokeEnabled; set { _settings.PersonalitySettings.IsInsideJokeEnabled = value; OnPropertyChanged(); } }
        public bool IsValueEvaluationEnabled { get => _settings.PersonalitySettings.IsValueEvaluationEnabled; set { _settings.PersonalitySettings.IsValueEvaluationEnabled = value; OnPropertyChanged(); } }
        public bool IsAdvancedStateEnabled { get => _settings.PluginAttributeSettings.IsOn; set { _settings.PluginAttributeSettings.IsOn = value; OnPropertyChanged(); } }

        public bool IsQQBridgeEnabled
        {
            get => _settings.BridgeSettings.IsQQBridgeEnabled;
            set
            {
                _settings.BridgeSettings.IsQQBridgeEnabled = value;
                OnPropertyChanged();

                if (value)
                {
                    OneBotService.Instance.Start(_settings.BridgeSettings);
                }
                else
                {
                    OneBotService.Instance.Stop();
                }
            }
        }

        public string BridgeWebSocketUrl { get => _settings.BridgeSettings.WebSocketUrl; set { _settings.BridgeSettings.WebSocketUrl = value; OnPropertyChanged(); } }
        public string BridgeAccessToken { get => _settings.BridgeSettings.AccessToken; set { _settings.BridgeSettings.AccessToken = value; OnPropertyChanged(); } }
        public string BridgeBotQQ { get => _settings.BridgeSettings.BotQQ; set { _settings.BridgeSettings.BotQQ = value; OnPropertyChanged(); } }
        public string BridgeMasterQQ { get => _settings.BridgeSettings.MasterQQ; set { _settings.BridgeSettings.MasterQQ = value; OnPropertyChanged(); } }

        public bool BridgeEnablePrivate { get => _settings.BridgeSettings.EnablePrivateChat; set { _settings.BridgeSettings.EnablePrivateChat = value; OnPropertyChanged(); } }
        public bool BridgeEnableGroup { get => _settings.BridgeSettings.EnableGroupChat; set { _settings.BridgeSettings.EnableGroupChat = value; OnPropertyChanged(); } }

        public ObservableCollection<QQUserImpression> QQImpressions
        {
            get => new ObservableCollection<QQUserImpression>(_settings.BridgeSettings.UserImpressions);
        }

        public void DeleteQQImpression(QQUserImpression imp)
        {
            if (imp == null) return;
            _settings.BridgeSettings.UserImpressions.Remove(imp);
            OnPropertyChanged(nameof(QQImpressions));
            SaveSettings();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

    }

    public class ProcessMappingItem
    {
        public string ProcessName { get; set; }
        public string Activity { get; set; }
        public string DisplayText => $"{ProcessName} -> {Activity}";
    }

    public enum SetterPage
    {
        Default = 0,
        Model = 1,
        System = 2,
        Interaction = 3,
        STT = 4,
        Others = 5,
        File = 6,
        Voice = 7,
        QualityCheck = 8,
        Watch = 9,
        Personality = 10,
        Bridge = 11
    }
}