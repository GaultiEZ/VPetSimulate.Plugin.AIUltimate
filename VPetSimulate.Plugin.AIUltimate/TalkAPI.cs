
using GLAIStudio.AINetSupportCSS;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlTypes;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VPet_Simulator.Core;
using VPet_Simulator.Windows;
using VPet_Simulator.Windows.Interface;
using VPetSimulate.Plugin.AIUltimate.Voice;
using VPetSimulator.Plugin.AIUltimate;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;
using VPetSimulator.Plugin.AIUltimate.Voice;
using static VPet_Simulator.Core.GraphInfo;
using Timer = System.Timers.Timer;

namespace VPetSimulator.Plugin.AIUltimate
{
    public class Model
    {
        public string Name { get; set; }
        public string Remark { get; set; }
        public string ModelName { get; set; }
        public string EndPoint { get; set; }
        public string ApiKey { get; set; } = null;
        public double Temp { get; set; } = 0.7;
        public int MaxToken { get; set; } = 4000;
        public int ContentLen { get; set; } = 4000;
        public string Company { get; set; }
        public bool IsNoThinkAnimation { get; set; } = false;

        public bool IsStreamOutput { get; set; } = true;
        public int MaxLen { get; set; } = 4000;

        public bool IsChat { get; set; } = true;

        public bool IsSelfDeciding { set; get; } = false;

        public bool IsVision { set; get; } = false;

        public bool IsCheck { set; get; } = false;

        public Dictionary<string,string> CustomParams = new Dictionary<string, string>(){};

        public void CopyFrom(Model model)
        {
            Name = model.Name;
            Remark = model.Remark;
            ModelName = model.ModelName;
            EndPoint = model.EndPoint;
            ApiKey = model.ApiKey;
            Temp = model.Temp;
            MaxToken = model.MaxToken;
            Company = model.Company;
            ContentLen = model.ContentLen;
            MaxLen = model.MaxLen;
            IsNoThinkAnimation = model.IsNoThinkAnimation;
            IsStreamOutput = model.IsStreamOutput;
            IsChat = model.IsChat;
            IsSelfDeciding = model.IsSelfDeciding;
            IsCheck = model.IsCheck;
            IsVision = model.IsVision;

            CustomParams.Clear();
            foreach (var kvp in model.CustomParams)
            {
                CustomParams[kvp.Key] = kvp.Value;
            }

        }

        public Model Clone()
        {
            return new Model
            {
                Name = this.Name,
                Remark = this.Remark,
                ModelName = this.ModelName,
                EndPoint = this.EndPoint,
                ApiKey = this.ApiKey,
                Temp = this.Temp,
                MaxToken = this.MaxToken,
                Company = this.Company,
                ContentLen = this.ContentLen,
                MaxLen = this.MaxLen,
                IsNoThinkAnimation = this.IsNoThinkAnimation,
                IsStreamOutput = this.IsStreamOutput,
                IsVision = this.IsVision,
                IsChat = this.IsChat,
                IsSelfDeciding = this.IsSelfDeciding
            };

        }
    }

    public class TalkAPI : TalkBox
    {
        MessageBar MsgBar { set; get; }
        AIUltimate Aim3 { set; get; }
        public ComboBox CbModel { get; private set; }
        public ComboBox CbMode { get; private set; }
        public ChatService ChatService { set; get; }
        public string ImagePath { get; set; } = null;
        public StatusComposer StatusComposer { set; get; }
        public bool IsContinuousMode { get; private set; } = false;
        private System.Windows.Threading.DispatcherTimer _autoSendTimer;
        private string _lastSTTText = string.Empty;
        private bool _isUpdatingFromSTT = false;
        public HotkeyManager HotkeyManager { get; private set; }
        Label LNameAIU { set; get; }

        public Button btnMic { get; private set; }
        private static bool _isQQSubscribed = false;
        private volatile bool _responseCompleted = true;
        public TalkAPI(MainPlugin mainPlugin, Invoker invoker) : base(mainPlugin)
        {

            Logger.Info("Initializing TalkAPI...");
            StatusComposer = new StatusComposer(mainPlugin as AIUltimate);
            Aim3 = mainPlugin as AIUltimate;

            Inject(this);

            ChatService = new ChatService(Aim3.Settings, invoker);
            MsgBar = (MessageBar)(mainPlugin as AIUltimate).MW.Main.MsgBar;
            LNameAIU = MessageBarHelper.GetNameLabel(MsgBar);

            _autoSendTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1.5)
            };
            _autoSendTimer.Tick += (s, e) =>
            {
                _autoSendTimer.Stop();

                if (!string.IsNullOrWhiteSpace(this.tbTalk.Text))
                {
                    Logger.Info("[AutoSend] 触发自动发送，内容: {0}".Translate(this.tbTalk.Text));

                    if (this.btnSend.Command != null && this.btnSend.Command.CanExecute(this.btnSend.CommandParameter))
                    {
                        this.btnSend.Command.Execute(this.btnSend.CommandParameter);
                    }
                    else
                    {
                        this.btnSend.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }

                    this.tbTalk.Text = "";
                    _lastSTTText = "";
                }
            };
            Aim3.OnExternalActionRequired += ActionRequired;

            this.tbTalk.TextChanged += (s, e) =>
            {
                if (!_isUpdatingFromSTT)
                {
                    _autoSendTimer.Stop();

                }
            };

            Application.Current.Dispatcher.Invoke(() =>
            {
                var hostWindow = Window.GetWindow(this);
                if (hostWindow != null)
                {
                    HotkeyManager = new HotkeyManager(hostWindow, ToggleContinuousMode);

                    HotkeyManager.Register(Aim3.Settings.sTTSetting.HotkeyModifiers, Aim3.Settings.sTTSetting.HotkeyKey);
                }
            });

            STTHelper.Instance.OnTranscriptionReceived += (recognizedText) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {

                    if (string.IsNullOrWhiteSpace(recognizedText))
                    {
                        Logger.Info("[STT] 识别结果为空，重新开启录音".Translate());
                        if (IsContinuousMode && !STTHelper.Instance.IsRecording)
                            StartRecordingInternal();
                        return;
                    }

                    Logger.Info("[STT] 识别成功，填入文本框: {0}".Translate(recognizedText));
                    _isUpdatingFromSTT = true;
                    this.tbTalk.Text = recognizedText;
                    this.tbTalk.CaretIndex = this.tbTalk.Text.Length;
                    _isUpdatingFromSTT = false;

                    if (IsContinuousMode || Aim3.Settings.TTSSettings.IsAutoSend)
                    {
                        Logger.Info("[AutoSend] 启动 1.5 秒倒计时...".Translate());
                        _autoSendTimer.Start();
                    }
                });
            };

            STTHelper.Instance.OnError += (errorMsg) =>
            {
                Application.Current.Dispatcher.Invoke(() => MessageBoxX.Show(errorMsg, "语音识别提示".Translate()));
                if (IsContinuousMode) ToggleContinuousMode();
            };

            if (!_isQQSubscribed)
            {
                OneBotService.Instance.OnQQMessageReceived += (text, senderQQ, nickname, isGroup, groupId) =>
                {
                    Logger.Info("[QQ] 接收到消息，即将进入 RespondToQQAsync 处理...".Translate());
                    _ = RespondToQQAsync(text, senderQQ, nickname, isGroup, groupId);
                };
                _isQQSubscribed = true;
            }

            if (Aim3.Settings.BridgeSettings.IsQQBridgeEnabled)
            {
                OneBotService.Instance.Start(Aim3.Settings.BridgeSettings);
            }
        }

        private async Task RespondToQQAsync(string text, string senderQQ, string nickname, bool isGroup, string groupId)
        {
            try
            {
                Model model = ChatService.ChooseModel();
                if (model == null) return;

                Logger.Info("[QQ] 准备请求 AI 回复...".Translate());

                List<Message> fullHistory;
                if (isGroup)
                {
                    if (!Aim3.Settings.BridgeSettings.GroupChatHistory.ContainsKey(groupId))
                        Aim3.Settings.BridgeSettings.GroupChatHistory[groupId] = new List<Message>();
                    fullHistory = Aim3.Settings.BridgeSettings.GroupChatHistory[groupId];
                }
                else
                {
                    fullHistory = Aim3.Settings.BridgeSettings.PrivateChatHistory;
                }

                int contextLimit = isGroup ? 32 : 25;
                var targetOai = new OpenAIMessage();

                string sysPrompt = StatusComposer.BuildSystemPrompt();
                if (isGroup)
                    sysPrompt += "\n\n[额外场景：你目前正在通过手机QQ群聊与他人交流。]".Translate();
                else
                    sysPrompt += "\n\n[额外场景：你目前正在通过手机QQ私聊和主人交流。]".Translate();

                targetOai.Messages.Add(new Message { Role = "system", Content = sysPrompt });

                targetOai.Messages.AddRange(fullHistory.TakeLast(contextLimit));

                string prefix = StatusComposer.ComposePrefix(text);
                string roleTag = isGroup ? "\n[群友 {0}({1}) 说]\n".Translate(nickname, senderQQ) : "\n[主人说]\n".Translate();

                if (isGroup)
                    prefix += "\n[当前场景：QQ群聊 ({0})，与你对话的群友是 {1} (QQ号: {2})。你可以使用工具查看或更新你对他的印象。]".Translate(groupId, nickname, senderQQ);

                string fulltext = prefix + roleTag + text;

                Aim3.Invoker.ApplyModelInfo(model);
                Dictionary<string, object> customparams = ParseCustomParams(model.CustomParams);
                List<OpenAITool> tools = Aim3.GetAvailableTools();

                int maxToolLoops = 5;
                int currentLoop = 0;
                string aiReply = "";

                while (currentLoop < maxToolLoops)
                {
                    currentLoop++;
                    using Stream stream = await Aim3.Invoker.Invoke(fulltext, null, customparams, tools, targetOai);
                    using StreamReader reader = new StreamReader(stream);

                    var pendingToolCalls = new Dictionary<int, ToolCall>();
                    var currentAssistantContent = new StringBuilder();
                    bool hasToolCalls = false;

                    while (!reader.EndOfStream)
                    {
                        string line = await reader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string regularLine = ChatService.ProcessRegularContent(line);
                        if (!string.IsNullOrEmpty(regularLine))
                        {
                            currentAssistantContent.Append(regularLine);
                        }

                        if (line.StartsWith("data: ") && !line.Contains("[DONE]"))
                        {
                            try
                            {
                                using var doc = JsonDocument.Parse(line.Substring(6));
                                if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                                {
                                    var delta = choices[0].GetProperty("delta");
                                    if (delta.TryGetProperty("tool_calls", out var toolCallsElem))
                                    {
                                        hasToolCalls = true;
                                        foreach (var tcElem in toolCallsElem.EnumerateArray())
                                        {
                                            int index = tcElem.GetProperty("index").GetInt32();
                                            if (!pendingToolCalls.TryGetValue(index, out var toolCall))
                                            {
                                                toolCall = new ToolCall { Function = new FunctionCall() };
                                                pendingToolCalls[index] = toolCall;
                                            }
                                            if (tcElem.TryGetProperty("id", out var idElem)) toolCall.Id = idElem.GetString();
                                            if (tcElem.TryGetProperty("function", out var funcElem))
                                            {
                                                if (funcElem.TryGetProperty("name", out var nameElem)) toolCall.Function.Name = nameElem.GetString();
                                                if (funcElem.TryGetProperty("arguments", out var argsElem)) toolCall.Function.Arguments += argsElem.GetString();
                                            }
                                        }
                                    }
                                }
                            }
                            catch { }
                        }
                    }

                    if (hasToolCalls && pendingToolCalls.Count > 0)
                    {
                        var assistantMsg = new Message
                        {
                            Role = "assistant",
                            Content = currentAssistantContent.Length > 0 ? currentAssistantContent.ToString() : null,
                            ToolCalls = pendingToolCalls.Values.ToList()
                        };
                        targetOai.Messages.Add(assistantMsg);

                        foreach (var tc in pendingToolCalls.Values)
                        {
                            string toolResult = "";
                            try { toolResult = await ToolRouter.ExecuteToolAsync(tc.Function.Name, tc.Function.Arguments, Aim3); }
                            catch (Exception ex) { toolResult = "崩溃：{0}".Translate(ex.Message); }

                            if (tc.Function.Name == "capture_screen" && toolResult.StartsWith("data:image"))
                            {
                                targetOai.Messages.Add(new Message { Role = "tool", ToolCallId = tc.Id, Content = "截图成功，请查看图片。".Translate() });
                                if (model.IsVision)
                                {
                                    targetOai.Messages.Add(new Message
                                    {
                                        Role = "user",
                                        Content = new List<Message.ContentItem>
                                        {
                                            new Message.ContentItem { Type = "text", Text = "（屏幕画面如下）".Translate() },
                                            new Message.ContentItem { Type = "image_url", ImageUrl = new Message.ImageUrl { Url = toolResult } }
                                        }
                                    });
                                }
                            }
                            else
                            {
                                targetOai.Messages.Add(new Message { Role = "tool", ToolCallId = tc.Id, Content = toolResult });
                            }
                        }
                        fulltext = "";
                    }
                    else
                    {
                        aiReply = currentAssistantContent.ToString().Trim();
                        targetOai.Messages.Add(new Message { Role = "assistant", Content = aiReply });
                        break;
                    }
                }

                foreach (var msg in targetOai.Messages)
                {
                    if (msg.Content is List<Message.ContentItem> items && items.Any(x => x.Type == "image_url"))
                    {
                        msg.Content = "（你查看了QQ发送的截图，并基于此作出了回应）".Translate();
                    }
                }

                var newHistory = targetOai.Messages.Where(m => m.Role != "system").ToList();
                if (isGroup)
                {
                    if (newHistory.Count > 32) newHistory = newHistory.TakeLast(32).ToList();
                    Aim3.Settings.BridgeSettings.GroupChatHistory[groupId] = newHistory;
                }
                else
                {
                    if (newHistory.Count > 12800) newHistory = newHistory.TakeLast(12800).ToList();
                    Aim3.Settings.BridgeSettings.PrivateChatHistory = newHistory;
                }
                Aim3.Save();

                if (!string.IsNullOrEmpty(aiReply))
                {
                    string targetId = isGroup ? groupId : senderQQ;
                    var sentences = SplitIntoShortSentences(aiReply);
                    for (int i = 0; i < sentences.Count; i++)
                    {
                        await OneBotService.Instance.SendMessageAsync(sentences[i], targetId, isGroup);
                        if (i < sentences.Count - 1)
                        {
                            int delayMs = Math.Clamp(800 + (sentences[i].Length * 120), 1000, 3500);
                            await Task.Delay(delayMs);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[QQ] 处理消息失败: {0}\n{1}".Translate(ex.Message, ex.StackTrace), ex);
            }
        }
        private void StartRecordingInternal()
        {
            STTHelper.Instance.StopVolumePreview();

            var provider = GetCurrentProvider();
            if (provider != null)
            {

                if (STTHelper.Instance.IsRecording)
                {
                    STTHelper.Instance.ToggleRecording(provider);
                }

                Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    await Task.Delay(200);
                    STTHelper.Instance.ToggleRecording(provider);
                    UpdateMicUI(true);
                    Logger.Info("[STT] 麦克风已开启".Translate());
                });
            }
        }

        public void ToggleContinuousMode()
        {
            IsContinuousMode = !IsContinuousMode;

            Application.Current.Dispatcher.Invoke(() =>
            {
                if (IsContinuousMode)
                {
                    Logger.Info("[STT] 进入连续交流模式".Translate());
                    MessageBoxX.Show("🎤 连续交流模式已开启！\n说完话后会自动发送并等待回复。\n再次按下快捷键可退出。".Translate(), "连续交流".Translate());

                    if (!STTHelper.Instance.IsRecording)
                    {
                        StartRecordingInternal();
                    }
                }
                else
                {
                    Logger.Info("[STT] 退出连续交流模式".Translate());
                    _autoSendTimer.Stop();
                    if (STTHelper.Instance.IsRecording)
                    {
                        STTHelper.Instance.ToggleRecording(GetCurrentProvider());
                    }
                    UpdateMicUI(false);
                }
            });
        }

        private ProviderSettings GetCurrentProvider()
        {
            if (Aim3.Settings.sTTSetting.ProvidersSettings.TryGetValue(Aim3.Settings.sTTSetting.CurrentProviderIndex, out var provider)
                && !string.IsNullOrWhiteSpace(provider.ProviderType))
            {
                return provider;
            }
            return null;
        }

        private void UpdateMicUI(bool isRecording)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (this.btnMic != null)
                {
                    this.btnMic.Content = isRecording ? "🔴" : "🎤";
                    this.btnMic.ToolTip = isRecording ? "正在录音...".Translate() : "语音输入".Translate();
                }
            });
        }
        private async Task SafeTalkToMsgAsync()
        {
            try
            {
                await TalkToMsg();
                await Aim3.DisplayEndSayAsync();
            }
            catch (Exception ex)
            {
                Logger.Error("[SafeTalkToMsgAsync] 播放异常: {0}".Translate(ex.Message), ex);
            }
            finally
            {

                if (IsContinuousMode)
                {
                    Logger.Info("[STT] 连续模式：AI 播报完毕，开启下一轮...".Translate());
                    await Task.Delay(500);
                    if (!STTHelper.Instance.IsRecording)
                    {
                        StartRecordingInternal();
                    }
                }
            }
        }
        private async Task WaitForTTS()
        {
            if (!Aim3.Settings.TTSSettings.IsWaitLoad)
            {
                Logger.Info("[WaitForTTS]已返回".Translate());
                return;

            }
            Logger.Info("[WaitForTTS]开始等待TTS加载".Translate());
            while (!EdgeTtsHelper.IsPlayStart)
            {
                await Task.Delay(20);
            }
            Logger.Info("[WaitForTTS]出循环了".Translate());
        }

        public override string APIName => "AIUltimate";

        private bool streaming { set; get; }

        public async Task ActionRequired()
        {
            await WaitForTTS();
            Aim3.ResumeAction();
            _ = SafeTalkToMsgAsync();
        }
        public override async void Responded(string text)
        {

            try
            {
                _responseCompleted = false;
                Logger.Info("=== 开始处理用户回复 ===".Translate());

                Model model = ChatService.ChooseModel();
                if (model == null)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                        MessageBoxX.Show("那个...你没有创建模型啦... (＞﹏＜)".Translate()));
                    return;
                }
                if (!Aim3.Settings.IsEnableDIYSystemMessage)
                {
                    Aim3.Invoker.UpdateSystemMessage(StatusComposer.BuildSystemPrompt());
                }
                string prefix = StatusComposer.ComposePrefix(text);
                string fulltext = prefix + "\n[主人说]\n".Translate() + text;

                ChatService.ApplyModelInfo(model);
                Logger.Info($"[User Message] {fulltext}");

                StringBuilder myBuilder = ChatService.CreateBuilder();
                Dictionary<string, object> customparams = ParseCustomParams(model.CustomParams);
                List<OpenAITool> tools = Aim3.GetAvailableTools();
                if (!Aim3.SkipTalkAnimation)
                {
                    await PlayAnimationStep(model);
                }
                else
                {

                    Application.Current.Dispatcher.Invoke(() => {
                        MsgBar.Visibility = Visibility.Visible;
                        MsgBar.Opacity = 0.8;
                    });

                    _ = SafeTalkToMsgAsync();

                    Aim3.SkipTalkAnimation = false;
                }

                int maxToolLoops = 50;
                for (int currentLoop = 0; currentLoop < maxToolLoops; currentLoop++)
                {
                    using Stream stream = await ChatService.Invoke(fulltext, ImagePath, customparams, tools);
                    streaming = true;

                    var (hasToolCalls, currentAssistantContent, pendingToolCalls) = await ProcessStreamAsync(stream, myBuilder);

                    if (hasToolCalls && pendingToolCalls.Count > 0)
                    {
                        await ExecuteAndAppendToolCallsAsync(pendingToolCalls, currentAssistantContent);
                        fulltext = "";
                    }
                    else
                    {
                        break;
                    }
                }
                foreach (var msg in Aim3.Invoker.CurrentMessage.Messages)
                {

                    if (msg.Content is List<Message.ContentItem> items)
                    {
                        if (items.Any(x => x.Type == "image_url"))
                        {

                            msg.Content = "（你查看了屏幕截图 如果还想确认细节 需要重新查看）".Translate();
                        }
                    }
                }
                _responseCompleted = true;

                if (Aim3.Settings.TTSSettings.IsOn && !string.IsNullOrWhiteSpace(myBuilder.ToString()))
                {
                    await EdgeTtsHelper.SpeakAsync(myBuilder.ToString());
                }
                Aim3.ResumeAction();
                if (!model.IsNoThinkAnimation)
                {
                    await Aim3.RandomDisplayerAsync();
                }

                Logger.Info("=== 用户回复处理完成 ===".Translate());

            }
            catch (Exception ex)
            {
                Logger.Error("[Responded] 发生致命错误".Translate(), ex);
                Application.Current.Dispatcher.Invoke(() =>
                    MessageBoxX.Show("发生错误啦：\n{0}".Translate(ex.Message)));
                _responseCompleted = true;
            }
        }

        private Dictionary<string, object> ParseCustomParams(Dictionary<string, string> rawParams)
        {
            var customparams = new Dictionary<string, object>();
            foreach (var (key, value) in rawParams)
            {
                object parsedValue = value;
                if (bool.TryParse(value, out var b)) parsedValue = b;
                else if (int.TryParse(value, out var i)) parsedValue = i;
                else if (double.TryParse(value, out var d)) parsedValue = d;
                customparams.Add(key, parsedValue);
            }
            return customparams;
        }

        private async Task PlayThinkAnimationAsync()
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                    DisplayThink();
            });
        }

        private async Task PlayAnimationStep(Model model)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                if (model.IsNoThinkAnimation)
                {
                    _ = Aim3.RandomDisplayerAsync(true);
                }
                else
                {
                    await PlayThinkAnimationAsync();
                }

            });
        }

        private async Task<(bool hasToolCalls, StringBuilder content, Dictionary<int, ToolCall> toolCalls)> ProcessStreamAsync(Stream stream, StringBuilder myBuilder)
        {

            var pendingToolCalls = new Dictionary<int, ToolCall>();
            var currentAssistantContent = new StringBuilder();
            bool hasToolCalls = false;

            using StreamReader reader = new StreamReader(stream);
            while (!reader.EndOfStream)
            {
                string line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                string thinkingLine = ChatService.ProcessThinkingContent(line);
                string regularLine = ChatService.ProcessRegularContent(line);

                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (istalking) return;
                    if (string.IsNullOrEmpty(thinkingLine) && ChatService.IsShowThinkContent())
                    {
                        TurnStyleToThinking();
                        MsgBar.TText.Text = thinkingLine;
                    }
                    else
                    {
                        MsgBar.TText.Text = string.Empty;
                        TurnStyleToNormal();
                    }
                });

                if (!string.IsNullOrEmpty(regularLine))
                {
                    currentAssistantContent.Append(regularLine);
                    ChatService.AppendToBuilder(myBuilder, regularLine);
                }

                if (line.StartsWith("data: ") && !line.Contains("[DONE]"))
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(line.Substring(6));
                        if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                        {
                            var delta = choices[0].GetProperty("delta");
                            if (delta.TryGetProperty("tool_calls", out var toolCallsElem))
                            {
                                hasToolCalls = true;
                                foreach (var tcElem in toolCallsElem.EnumerateArray())
                                {
                                    int index = tcElem.GetProperty("index").GetInt32();
                                    if (!pendingToolCalls.TryGetValue(index, out var toolCall))
                                    {
                                        toolCall = new ToolCall { Function = new FunctionCall() };
                                        pendingToolCalls[index] = toolCall;
                                    }
                                    if (tcElem.TryGetProperty("id", out var idElem)) toolCall.Id = idElem.GetString();
                                    if (tcElem.TryGetProperty("function", out var funcElem))
                                    {
                                        if (funcElem.TryGetProperty("name", out var nameElem)) toolCall.Function.Name = nameElem.GetString();
                                        if (funcElem.TryGetProperty("arguments", out var argsElem)) toolCall.Function.Arguments += argsElem.GetString();
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("[ProcessStream] 流解析失败，跳过该行: {0}".Translate(ex.Message));
                    }
                }

            }
            streaming = true;
            return (hasToolCalls, currentAssistantContent, pendingToolCalls);
        }

        private async Task ExecuteAndAppendToolCallsAsync(Dictionary<int, ToolCall> pendingToolCalls, StringBuilder currentAssistantContent)
        {
            Logger.Info("AI 决定调用 {0} 个工具。".Translate(pendingToolCalls.Count));

            var assistantMsg = new Message
            {
                Role = "assistant",
                Content = currentAssistantContent.Length > 0 ? currentAssistantContent.ToString() : null,
                ToolCalls = pendingToolCalls.Values.ToList()
            };
            Aim3.Invoker.AddAssistantMessage(assistantMsg);

            foreach (var tc in pendingToolCalls.Values)
            {
                string toolResult;
                try
                {
                    toolResult = await ToolRouter.ExecuteToolAsync(tc.Function.Name, tc.Function.Arguments, Aim3);
                }
                catch (Exception ex)
                {
                    Logger.Error("[Tool Execution] 工具 {0} 执行崩溃".Translate(tc.Function.Name), ex);
                    toolResult = "工具执行崩溃：{0}".Translate(ex.Message);
                }

                if (tc.Function.Name == "capture_screen" && toolResult.StartsWith("data:image"))
                {
                    Aim3.Invoker.AddToolMessage(tc.Id, "截图成功。请根据你看到的画面回答主人的问题。".Translate());

                    if (Aim3.Settings.AISettings.CurrentModel.IsVision)
                    {
                        var imageMsg = new Message
                        {
                            Role = "user",
                            Content = new List<Message.ContentItem>
                            {
                                new Message.ContentItem { Type = "text", Text = "（刚刚截取的屏幕画面如下）".Translate() },
                                new Message.ContentItem { Type = "image_url", ImageUrl = new Message.ImageUrl { Url = toolResult } }
                            }
                        };
                        Aim3.Invoker.AddUserMessage(imageMsg);
                    }
                }
                else
                {
                    Aim3.Invoker.AddToolMessage(tc.Id, toolResult);
                }
            }
        }

        private void TurnStyleToThinking()
        {
            MsgBar.TText.Opacity = 1.0;
            MsgBar.TText.FontStyle = FontStyles.Italic;
            MsgBar.TText.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
        }

        private void TurnStyleToNormal()
        {
            MsgBar.TText.Opacity = 1.0;
            MsgBar.TText.FontStyle = FontStyles.Normal;
            MsgBar.TText.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x00, 0x00));
        }

        bool istalking;
        public async Task TalkToMsg()
        {

            if (istalking) return;
            istalking = true;

            try
            {

                bool isSayLoop = Aim3.SkipTalkAnimation;
                await Dispatcher.InvokeAsync(() =>
                {
                    if (!Aim3.SkipTalkAnimation)
                        isSayLoop = (Aim3.MW.Main.DisplayType.Animat == AnimatType.B_Loop && Aim3.MW.Main.DisplayType.Type == GraphType.Say);
                });

                while (!isSayLoop)
                {
                    if (Aim3.SkipTalkAnimation)
                    {
                        isSayLoop = true;
                        break;
                    }
                    await Task.Delay(25);
                    await Dispatcher.InvokeAsync(() =>
                    {
                        isSayLoop = (Aim3.MW.Main.DisplayType.Animat == AnimatType.B_Loop
                                     && Aim3.MW.Main.DisplayType.Type == GraphType.Say);
                    });
                }

                Dispatcher.Invoke(() =>
                {
                    LNameAIU.Content = string.IsNullOrEmpty(Aim3.Settings.PetInfo.Name) ? Aim3.MW.Core.Save.Name : Aim3.Settings.PetInfo.Name;
                    MsgBar.Visibility = Visibility.Visible;
                    MsgBar.Opacity = 0.8;
                });

                while (true)
                {
                    StringBuilder currentBuilder = Aim3.Invoker.cacheLine.PeekFirst();

                    if (currentBuilder == null)
                    {
                        await Task.Delay(20);
                        if (Aim3.Invoker.cacheLine.PeekFirst() == null && _responseCompleted)
                        {
                            break;
                        }
                        continue;
                    }

                    await DisplaySingleTextAsync(currentBuilder);
                    Aim3.Invoker.cacheLine.Remove(currentBuilder);
                    await Task.Delay(1000);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[TalkToMsg] 播放异常: {0}".Translate(ex.Message), ex);
            }
            finally
            {
                await FadeOutMsgBar(MsgBar);
                Dispatcher.Invoke(() =>
                {
                    MsgBar.TText.Text = string.Empty;
                });
                istalking = false;
            }
        }

        private async Task FadeOutMsgBar(MessageBar magbar)
        {

            var tcs = new TaskCompletionSource<bool>();

            Application.Current.Dispatcher.Invoke(() =>
            {

                var fadeOut = new DoubleAnimation
                {
                    From = magbar.Opacity,
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(magbar.Opacity * 1000),
                    FillBehavior = FillBehavior.Stop
                };

                fadeOut.Completed += (s, e) =>
                {
                    magbar.Visibility = Visibility.Collapsed;
                    magbar.Opacity = 1.0;
                    tcs.SetResult(true);
                };

                magbar.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            });

            await tcs.Task;
        }
        private async Task DisplaySingleTextAsync(StringBuilder builder)
        {
            if (builder == null) return;

            string text = string.Empty;
            int cursor = 0;
            int noNewCharCount = 0;

            while (true)
            {
                int currentLen = ChatService.GetMessageLength(builder);

                if (cursor >= currentLen)
                {
                    await Task.Delay(20);
                    noNewCharCount++;

                    if (noNewCharCount >= 2
                        && cursor >= ChatService.GetMessageLength(builder)
                        && _responseCompleted)
                    {
                        break;
                    }
                    continue;
                }

                noNewCharCount = 0;

                string snapshot = ChatService.GetMessageTextSnapshot(builder);

                if (snapshot == null || cursor >= snapshot.Length) break;

                text += snapshot[cursor];

                Application.Current.Dispatcher.Invoke(() =>
                {
                    MsgBar.TText.Text = text;
                });
                if (char.IsPunctuation(snapshot[cursor]))
                {
                    await Task.Delay(50);
                }

                cursor++;
                await Task.Delay(75);
            }

            if (!string.IsNullOrEmpty(text))
            {
                ChatService.AddAssistantMessage(text);

            }
        }

        public override void Setting() => Aim3.Setting();

        private void Inject(TalkBox talkBox)
        {
            var mainGrid = talkBox.MainGrid;
            var tbTalk = talkBox.tbTalk;
            var btnSend = talkBox.btnSend;
            var publicGrid = talkBox.PublicGrid;

            if (mainGrid == null || tbTalk == null || btnSend == null) return;

            mainGrid.ColumnDefinitions.Clear();
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid.SetColumn(tbTalk, 4);
            Grid.SetColumn(btnSend, 6);
            if (publicGrid != null) Grid.SetColumnSpan(publicGrid, 7);

            var cbModel = new ComboBox
            {
                Name = "cbModel",
                FontSize = 14,
                MinWidth = 100,
                MaxWidth = 180,
                Height = 32,
                MaxDropDownHeight = 500,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0)
            };
            cbModel.SetResourceReference(FrameworkElement.StyleProperty, "StandardComboBoxStyle");
            ComboBoxHelper.SetWatermark(cbModel, "选择模型".Translate());

            cbModel.ItemTemplate = CreateModelItemTemplate();

            CbModel = cbModel;
            LoadModelComboBox();

            cbModel.SelectionChanged += CbModel_SelectionChanged;
            Grid.SetColumn(cbModel, 0);
            mainGrid.Children.Add(cbModel);

            this.btnMic = new Button
            {
                Name = "btnMic",
                Content = "🎤",
                FontSize = 16,
                Width = 32,
                Height = 32,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = "语音输入 (STT)\n按住全局快捷键 Ctrl + Shift + V 可开启/退出『连续交流』".Translate(),
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = System.Windows.Media.Brushes.Gray
            };

            var btnTemplate = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            var contentPresenterFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentPresenterFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentPresenterFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentPresenterFactory);
            btnTemplate.VisualTree = borderFactory;

            var trigger = new Trigger { Property = IsMouseOverProperty, Value = true };
            trigger.Setters.Add(new Setter(BackgroundProperty, new SolidColorBrush(Color.FromRgb(240, 240, 240))));
            btnTemplate.Triggers.Add(trigger);
            this.btnMic.Template = btnTemplate;

            this.btnMic.Click += BtnMic_Click;
            Grid.SetColumn(this.btnMic, 2);
            mainGrid.Children.Add(this.btnMic);
        }

        private DataTemplate CreateModelItemTemplate()
        {
            var template = new DataTemplate();

            var stackPanelFactory = new FrameworkElementFactory(typeof(StackPanel));
            stackPanelFactory.SetValue(StackPanel.OrientationProperty, Orientation.Vertical);

            var textBlockFactory1 = new FrameworkElementFactory(typeof(TextBlock));
            textBlockFactory1.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            textBlockFactory1.SetValue(TextBlock.FontSizeProperty, 13.0);

            textBlockFactory1.SetBinding(TextBlock.TextProperty, new Binding("Remark"));

            var textBlockFactory2 = new FrameworkElementFactory(typeof(TextBlock));
            textBlockFactory2.SetValue(TextBlock.FontSizeProperty, 11.0);
            textBlockFactory2.SetValue(TextBlock.ForegroundProperty, System.Windows.Media.Brushes.Gray);
            textBlockFactory2.SetBinding(TextBlock.TextProperty, new Binding("ModelName"));

            stackPanelFactory.AppendChild(textBlockFactory1);
            stackPanelFactory.AppendChild(textBlockFactory2);

            template.VisualTree = stackPanelFactory;
            return template;
        }

        private void BtnMic_Click(object sender, RoutedEventArgs e)
        {

            if (IsContinuousMode)
            {
                ToggleContinuousMode();
                return;
            }

            var provider = GetCurrentProvider();
            if (provider == null)
            {
                MessageBoxX.Show("请先在设置界面的 STT 页配置并选择一个服务商！".Translate(), "提示".Translate());
                return;
            }

            STTHelper.Instance.ToggleRecording(provider);

            UpdateMicUI(STTHelper.Instance.IsRecording);
        }

        private void LoadModelComboBox()
        {
            if (CbModel == null || Aim3?.Settings?.AISettings == null)
            {
                return;
            }

            var aiSettings = Aim3.Settings.AISettings;
            var models = aiSettings.ModelsAdded;
            if (models == null)
            {
                models = new ObservableCollection<Model>();
                aiSettings.ModelsAdded = models;
            }

            Model current = aiSettings.CurrentModel;

            if (current != null)
            {

                Model matched = models.FirstOrDefault(m => ReferenceEquals(m, current) || IsSameModel(m, current));
                if (matched != null)
                {
                    aiSettings.CurrentModel = matched;
                    current = matched;
                }
                else
                {

                    models.Add(current);
                }
            }

            if (current == null && models.Count > 0)
            {
                current = models[0];
                aiSettings.CurrentModel = current;
            }

            CbModel.ItemsSource = models;
            CbModel.SelectedItem = current;
        }

        private static bool IsSameModel(Model left, Model right)
        {
            if (left == null || right == null)
            {
                return false;
            }

            return string.Equals(left.Name, right.Name, StringComparison.Ordinal)
                && string.Equals(left.ModelName, right.ModelName, StringComparison.Ordinal)
                && string.Equals(left.EndPoint, right.EndPoint, StringComparison.Ordinal)
                && string.Equals(left.ApiKey, right.ApiKey, StringComparison.Ordinal);
        }

        private void CbModel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is Model selectedModel)
            {

                if (Aim3.Settings.AISettings.CurrentModel == selectedModel)
                    return;

                Aim3.Settings.AISettings.CurrentModel = selectedModel;

                Logger.Info("[TalkAPI] 用户手动切换了聊天模型: {0}".Translate(selectedModel.Name));

            }
        }

        private List<string> SplitIntoShortSentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new List<string>();

            var sentences = System.Text.RegularExpressions.Regex.Split(text, @"(?<=[。！？!?\n])")
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();

            var finalSentences = new List<string>();
            foreach (var s in sentences)
            {

                if (s.Length > 50)
                {
                    for (int i = 0; i < s.Length; i += 50)
                    {
                        finalSentences.Add(s.Substring(i, Math.Min(50, s.Length - i)));
                    }
                }
                else
                {
                    finalSentences.Add(s);
                }
            }
            return finalSentences;
        }
    }

    public class ChatService
    {
        private UserSettings Settings { get; }
        private Invoker Invoker { get; }

        public ChatService(UserSettings settings, Invoker invoker)
        {
            Settings = settings;
            Invoker = invoker;
        }

        public StringBuilder CreateBuilder()
        {
            return Invoker.cacheLine.Create();
        }

        public void UpdateSystemPrompt(string systemPrompt)
        {
            Invoker.UpdateSystemMessage(systemPrompt);
        }

        public void AppendToBuilder(StringBuilder target, string line)
        {
            Invoker.cacheLine.AppendAt(target, line);
        }

        public string GetMessageTextSnapshot(StringBuilder target)
        {
            return Invoker.cacheLine.GetSnapshot(target);
        }

        public int GetMessageLength(StringBuilder target)
        {
            return Invoker.cacheLine.GetLength(target);
        }

        public bool IsShowThinkContent() => Settings.AISettings.IsShowThinkContent;
        public Model ChooseModel() => Settings.AISettings.IsRndModel ? Invoker.GetRndModel() : Invoker.CurrentModel;
        public void ApplyModelInfo(Model model) => Invoker.ApplyModelInfo(model);
        public async Task<Stream> Invoke(string message, string imagepath, Dictionary<string, object> customparams, List<OpenAITool> tools = null)
        {
            return await Invoker.Invoke(message, imagepath, customparams, tools);
        }
        public void AddUserMessage(string message) => Invoker.AddUserMessage(message);
        public void AddAssistantMessage(string message) => Invoker.AddAssistantMessage(message);
        public string ProcessThinkingContent(string line) => IClient.ProcessThinkingContent(line);
        public string ProcessRegularContent(string line) => IClient.ProcessRegularContent(line);
    }

}

