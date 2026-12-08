using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;
using Panuon.WPF.UI;
using GLAIStudio.AINetSupportCSS;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{
    public partial class ChatHistoryView : UserControl
    {
        private readonly bool _isDevMode;
        private readonly UserSettings _settings;

        public ChatHistoryView(UserSettings settings, bool isDevMode = false)
        {
            InitializeComponent();
            _settings = settings;
            _isDevMode = isDevMode;
            LoadHistory();
        }

        private void LoadHistory()
        {
            var messages = _settings.AISettings.Messages?.Messages;
            if (messages == null) return;

            var displayList = new List<MessageModel>();
            string masterTag = "[主人说]\n".Translate();

            foreach (var msg in messages)
            {
                if (_isDevMode)
                {
                    if (msg.Role == "tool")
                        displayList.Add(new MessageModel { Role = "tool", Content = "🔧 [工具返回] {0}".Translate(msg.GetContentAsString()), IsToolCall = true, Original = msg });
                    else if (msg.ToolCalls != null && msg.ToolCalls.Count > 0)
                    {
                        string toolNames = string.Join(", ", msg.ToolCalls.Select(t => t.Function.Name));
                        displayList.Add(new MessageModel { Role = msg.Role, Content = msg.GetContentAsString() + "\n\n[调用工具: {0}]".Translate(toolNames), IsToolCall = true, Original = msg });
                    }
                    else
                        displayList.Add(new MessageModel { Role = msg.Role, Content = msg.GetContentAsString(), IsToolCall = false, Original = msg });
                }
                else
                {
                    if (msg.Role == "system" || msg.Role == "tool") continue;
                    if (msg.ToolCalls != null && msg.ToolCalls.Count > 0) continue;

                    string content = msg.GetContentAsString();
                    if (msg.Role == "user" && content.Contains(masterTag))
                        content = content.Substring(content.LastIndexOf(masterTag) + masterTag.Length);

                    if (!string.IsNullOrWhiteSpace(content))
                        displayList.Add(new MessageModel { Role = msg.Role, Content = content.Trim(), IsToolCall = false, Original = msg });
                }
            }

            ChatList.ItemsSource = displayList;
            Dispatcher.InvokeAsync(() => ChatScrollViewer.ScrollToEnd(), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void EditMessage_Click(object sender, RoutedEventArgs e)
        {
            if (((MenuItem)sender).DataContext is MessageModel model)
            {

                string newContent = Microsoft.VisualBasic.Interaction.InputBox("修改这条消息（仅支持纯文本）".Translate(), "修改消息".Translate(), model.Content);
                if (!string.IsNullOrEmpty(newContent) && newContent != model.Content)
                {
                    model.Original.Content = newContent;
                    _settings.AISettings.Messages.Messages.FirstOrDefault(m => m == model.Original).Content = newContent;

                    var archived = _settings.AISettings.ArchivedMessages.FirstOrDefault(m => m == model.Original);
                    if (archived != null) archived.Content = newContent;

                    if (VPetSimulator.Plugin.AIUltimate.AIUltimate.Instance != null)
                        VPetSimulator.Plugin.AIUltimate.AIUltimate.Instance.Save();

                    LoadHistory();
                }
            }
        }

        private void DeleteMessage_Click(object sender, RoutedEventArgs e)
        {
            if (((MenuItem)sender).DataContext is MessageModel model)
            {
                var result = Panuon.WPF.UI.MessageBoxX.Show("确定要删除这条消息吗？".Translate(), "删除".Translate(), MessageBoxButton.YesNo, Panuon.WPF.UI.MessageBoxIcon.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _settings.AISettings.Messages.Messages.Remove(model.Original);
                    _settings.AISettings.ArchivedMessages.Remove(model.Original);

                    if (VPetSimulator.Plugin.AIUltimate.AIUltimate.Instance != null)
                        VPetSimulator.Plugin.AIUltimate.AIUltimate.Instance.Save();

                    LoadHistory();
                }
            }
        }
    }

}