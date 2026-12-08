

using GLAIStudio.AINetSupportCSS;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Microsoft.VisualBasic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using VPet_Simulator.Core;
using VPet_Simulator.Windows;
using VPet_Simulator.Windows.Interface;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;
using VPetSimulator.Plugin.AIUltimate.Views.ChildPages;
using VPetSimulator.Plugin.AIUltimate.Voice;
using static VPet_Simulator.Core.GraphInfo;
using static VPet_Simulator.Core.Main;
using static VPetSimulator.Plugin.AIUltimate.Voice.EdgeTtsHelper;
using OpenAITool = GLAIStudio.AINetSupportCSS.OpenAITool;

namespace VPetSimulator.Plugin.AIUltimate
{
    public class AIUltimate : MainPlugin
    {

        public AIUltimate(IMainWindow mainwin) : base(mainwin)
        {
            fileControler = new FileControler();
            Instance = this;

        }

        public HotkeyManager HotkeyManager { get; private set; }

        private FileControler fileControler { get; set; }
        public UserSettings Settings { get; set; }

        public static AIUltimate Instance { get; private set; }
        public bool SkipTalkAnimation { get; set; } = false;
        public Invoker Invoker { get; set; }
        public WorldModel WorldModel { set; get; }
        public TalkAPI Talkapi { get; set; }

        public EventTrigger EventTrigger { set; get; }

        public SleepState SleepState { set; get; }

        public void ApplyTTSSettings()
        {
            EdgeTtsHelper.Pitch = (int)Settings.TTSSettings.Pitch;
            EdgeTtsHelper.DefaultVoiceName = Settings.TTSSettings.VoiceName;
            EdgeTtsHelper.Rate = Settings.TTSSettings.Rate;
        }
        public override string PluginName => "AIUltimate";

        private const string SettingsFileName = "AIUltimateSettings.json";
        public static GameSave GameSave
        {
            get
            {

                if (Instance?.MW?.Core?.Save is GameSave save)
                {
                    return save;
                }
                return null;
            }
        }
        public override void LoadPlugin()
        {
            try
            {

               Logger.Info("---------------------------------Start Loading AIUltimate Plugin---------------------------------");
                string settingsPath = Path.Combine(Environment.CurrentDirectory, SettingsFileName);

                Logger.Info($"Settings path: {settingsPath}");

                if (File.Exists(settingsPath))
                {
                    Settings = FileControler.ReadJsonFromFile<UserSettings>(settingsPath) ?? new UserSettings();
                    Logger.Info($"Settings loaded: {(Settings != null)}");
                }
                else
                {
                    Settings = new UserSettings();
                    Logger.Info("Settings file not found. Created new default settings.");
                }
                Invoker = new Invoker(Settings);
                Dispatcher.CurrentDispatcher.Invoke(() =>
                {
                    Talkapi = new TalkAPI(this, Invoker);
                    MW.TalkAPI.Add(Talkapi);
                });

                WorldModel = Settings.WorldModel;
                if (WorldModel == null)
                {
                    WorldModel = new WorldModel(Settings.AISettings.memories);
                }
                else
                {
                    WorldModel.MemoryList = Settings.AISettings.memories;
                }
                Logger.Info("[WorldModel]Readed Saved WorldModel");

                    EventTrigger = new EventTrigger(Invoker, this);

                if (Settings.PluginAttributeSettings.IsOn)
                { WorldModel.StartTimer(); Logger.Info("WorldModel DecisionTimer started."); }

                if (Settings.CallPetSetting.IsCallPet)
                {
                    var requestwords = SplitByNewLine(Settings.CallPetSetting.RequestContent);
                    var requestnames = ParseCallPetNames(Settings.CallPetSetting.RequestContent);
                    try
                    {
                        WakeWordDetector wakeWordDetector = new WakeWordDetector(requestnames);
                        wakeWordDetector.OnWakeWordDetected += (wakeWord) =>
                        {
                            Logger.Info($"Wake word detected: {wakeWord}");
                            switch (Settings.CallPetSetting.RequestModeIndex)
                            {
                                case 0:
                                    MW.Main.Say(requestwords[Random.Shared.Next(0, requestwords.Count)]);
                                    break;
                                case 1:
                                    Talkapi.ChatService.AddUserMessage(requestnames[Random.Shared.Next(0, requestnames.Count)] + "?");
                                    string text = requestwords[Random.Shared.Next(0, requestwords.Count)];
                                    MW.Main.Say(text);
                                    Talkapi.ChatService.AddAssistantMessage(text);

                                    break;
                                case 2:

                                    Talkapi.Responded(requestnames[Random.Shared.Next(0, requestnames.Count)] + "?");
                                    break;
                                default:
                                    break;
                            }
                        };
                        wakeWordDetector.Start();
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("[WakeWord] 唤醒词功能初始化失败，可能是系统缺少语音组件。已自动跳过。错误信息: {0}".Translate(ex.Message));
                    }
                }
                Dispatcher.CurrentDispatcher.Invoke(() =>
                {

                    MW.TalkAPI.Add(Talkapi);

                    var hostWindow = System.Windows.Application.Current.MainWindow;
                    if (hostWindow != null)
                    {
                        HotkeyManager = new HotkeyManager(hostWindow, () => Talkapi.ToggleContinuousMode());
                        HotkeyManager.Register(Settings.sTTSetting.HotkeyModifiers, Settings.sTTSetting.HotkeyKey);
                    }
                    else
                    {
                        Logger.Error("[Hotkey] 致命错误：无法获取 MainWindow，快捷键未注册！".Translate());
                    }
                });

                Logger.Info("AllBasic initialized.");
                MW.Event_TakeItem += MW_Event_TakeItem;
                SleepState = new SleepState();
                var sleepMenuItem = FindSleepMenuItem();
                sleepMenuItem.Click += OnCustomSleepClick;

            }
            catch (Exception ex)
            {

                Logger.Info("Catch Error When loading plugin! " + ex.Message);
            }

        }

        private async void OnCustomSleepClick(object sender, RoutedEventArgs e)
        {
            if ((int)base.MW.Main.State == 2)
            {
                SleepState.GoForward();
                await Task.Delay(2000);
                Talkapi.Responded("[SYSTEM:{0}上床了]".Translate(Settings.PetInfo.Name));

            }
            else
            {
                SleepState.GoBack();
                await Task.Delay(2000);
                Talkapi.Responded("[SYSTEM:{0}起床了]".Translate(Settings.PetInfo.Name));
            }
        }

        public void GoBed()
        {
            SkipTalkAnimation = true;
            if (MW.Main.State == Main.WorkingState.Nomal)
            { MW.Main.DisplaySleep(true); SleepState.GoForward(); }

            else
            {
                MW.Main.WorkTimer?.Stop(() => MW.Main.DisplaySleep(true), WorkTimer.FinishWorkInfo.StopReason.MenualStop);
                SleepState.GoForward();
            }
        }

        public void GetUp()
        {
            SkipTalkAnimation = true;
            if (MW.Main.State == Main.WorkingState.Sleep)
            {
                if (MW.Main.Core.Save!.Mode == IGameSave.ModeType.Ill)
                    return;
                MW.Main.State = WorkingState.Nomal;
                MW.Main.Display(GraphType.Sleep, AnimatType.C_End, MW.Main.DisplayNomal);
                SleepState.GoBack();
            }
        }

        private MenuItem FindSleepMenuItem()
        {
            return base.MW.Main.ToolBar.MenuInteract.Items
                .OfType<MenuItem>()
                .FirstOrDefault(item =>
                {
                    var header = item.Header?.ToString().ToLower();
                    return header?.Contains("睡觉".Translate()) == true || HasSleepClickHandler(item);
                });
        }
        private bool HasSleepClickHandler(MenuItem item)
        {
            try
            {
                var clickField = typeof(MenuItem).GetField("Click", BindingFlags.Instance | BindingFlags.NonPublic);
                var handler = clickField?.GetValue(item) as RoutedEventHandler;
                return handler?.GetInvocationList().Any(d => d.Method.Name == "Sleep_Click") ?? false;
            }
            catch
            {
                return false;
            }
        }
        private async void MW_Event_TakeItem(Food food)
        {

            await Task.Delay(2500);
            Talkapi.Responded("[桌宠吃下了{0}] ".Translate(food.Name));
        }

        public static List<string> SplitByNewLine(string input, bool removeEmptyLines = true)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new List<string>();

            var options = removeEmptyLines
                ? StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                : StringSplitOptions.None;

            return input
                .Split(new[] { "\r\n", "\r", "\n" }, options)
                .ToList();
        }
        public static List<string> ParseCallPetNames(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new List<string>();

            return input
                .Split('/')
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        public override void GameLoaded()
        {
            Logger.Info("Game Loaded. Starting TalkAPI with TimerPrompt.");

        }
        public override void Setting()
        {
            Logger.Info("Opening Settings Dialog.");
            new Views.Setter(this.Settings,hotkeyManager:this.HotkeyManager).ShowDialog();
        }

        public override void Save()
        {
            Logger.Info("Saving settings to file.");
            string filePath = FileControler.SaveJsonToFile(FileControler.ConversionFilesToJson(Settings), Path.Combine(Environment.CurrentDirectory, SettingsFileName));
            Logger.Info($"Settings saved to: {filePath}");
        }

        private readonly SemaphoreSlim _signalSemaphore = new(0, 1);

        public event Func<Task> OnExternalActionRequired = () => Task.CompletedTask;

        public void ResumeAction()
        {
            try
            {

                if (_signalSemaphore.CurrentCount == 0)
                {
                    _signalSemaphore.Release();
                }
            }
            catch (SemaphoreFullException)
            {

            }
        }

        public async Task RandomDisplayerAsync(bool isWait = false, Action action = null)
        {

            var state = MW.Main.State;
            if ((int)state == 2 || (int)state == 1 || MW.Main.Core.Save.Health == 0.0)
            {
                if (isWait)
                {
                    await _signalSemaphore.WaitAsync();
                    await OnExternalActionRequired.Invoke();
                    return;
                }
            }

            string[] animations = { "self", "serious", "shy", "shining" };
            string selectedAnim = animations[new Random().Next(animations.Length)];

            var list = MW.Core.Graph.FindGraphs(selectedAnim, AnimatType.A_Start, MW.Core.Save.Mode);
            var listLoop = MW.Core.Graph.FindGraphs(selectedAnim, AnimatType.B_Loop, MW.Core.Save.Mode);

            string _graphName = MW.Main.DisplayType.Name;

            MW.Main.Display(list[Function.Rnd.Next(list.Count)], async () =>
            {
                _graphName = MW.Main.DisplayType.Name;
                var displayType = MW.Main.DisplayType;

                if ((displayType.Name == _graphName || (int)displayType.Type == 9) && (int)displayType.Animat != 2)
                {

                    if (isWait)
                    {
                        await _signalSemaphore.WaitAsync();
                    }
                    await OnExternalActionRequired.Invoke();
                    IGraph graph = listLoop[Function.Rnd.Next(listLoop.Count)];
                    graph.IsLoop = true;
                    MW.Main.Display(graph, action);
                }
            });
        }

        public async Task DisplayEndSayAsync()
        {
            try
            {
                var displayType = MW.Main.DisplayType;
                if ((int)displayType.Type == 9)
                {
                    MW.Main.DisplayCEndtoNomal(displayType.Name);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[SafeDisplayEndSayAsync] DisplayEndSay执行失败: {0}".Translate(ex.Message));
            }

        }

        public List<OpenAITool> GetAvailableTools()
        {
            Logger.Info("Retrieving available tools for AI.触发工具调用！".Translate());
            var tools = new List<OpenAITool>();

            var currentModel = Settings.AISettings.CurrentModel;
            var watchModel = Settings.WatchFuncSetting.Watcher;

            bool hasVisionCapability = (currentModel != null && currentModel.IsVision) ||
                                       (watchModel != null && watchModel.IsVision) ||
                                       Settings.AISettings.ModelsAdded.Any(m => m.IsVision);

            if (Settings.WatchFuncSetting.IsOn && hasVisionCapability)
            {
                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "capture_screen",
                        Description = "获取当前主人电脑屏幕的截图。当你好奇主人在看什么，或者主人让你看屏幕时使用。".Translate(),
                        Parameters = new { type = "object", properties = new { } }
                    }
                });
            }

            if (Settings.PluginAttributeSettings.IsOn || Settings.PersonalitySettings.IsAdvancedStateEnabled)
            {
                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "modify_emotion",
                        Description = "修改你当前的内心情感状态。通过调用此工具改变你作为桌宠的心理状态。不需要参考时间 只需关注瞬时情感变化 结合你的当前基本状态和当前的聊天内容 常用函数 几乎每一次对话都需要调用 允许delta为0".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                attribute_name = new
                                {
                                    type = "string",
                                    @enum = new[] { "Valence", "Sentimentality", "Security", "Energy", "Anger", "Fear", "Shyness", "Attachment", "Interest", "Expressiveness","Overload" },
                                    description = "要修改的属性名。Valence(效价/开心)[-100,100], Sentimentality(感性 在和主人交流后应当得到缓解)[-100,100], Security(安全感)[0,100](重点修改 该属性不会自增或自减), Energy(活力)[-100,100], Anger(愤怒), Fear(恐惧), Shyness(害羞), Attachment(欲求),Expressiveness(表达欲/倾诉欲  在和主人交流后应当得到缓解)[-100,100],Overload(超载)[0,100]".Translate()
                                },
                                delta = new
                                {
                                    type = "number",
                                    description = "变化量。正数表示增加，负数表示减少。建议范围 [-80,-10] [10，80]之间。".Translate()
                                }
                            },
                            required = new[] { "attribute_name", "delta" }
                        }
                    }
                });
            }

            if (Settings.PersonalitySettings.IsMemorySummarizeEnabled || Settings.PersonalitySettings.IsInsideJokeEnabled)
            {
                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "recall_memory",
                        Description = "当你回想起一段过去的记忆，或者主人提到了你们以前经历过的事情时，调用此工具。这能加深这段记忆，让它在你脑海中更加清晰。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                memory_content = new
                                {
                                    type = "string",
                                    description = "你要回忆的记忆内容（请从你的记忆库中提取，或填入高度相似的内容）。".Translate()
                                }
                            },
                            required = new[] { "memory_content" }
                        }
                    }
                });

                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "add_memory",
                        Description = "当你觉得当前的对话或发生的事情很重要，会对你产生一定的印象 值得被记住时（比如主人给你买了礼物，或者你们立下了约定），或者是一个状态化的事情（比如主人说他生病了 说他要工作2小时等等） 调用此工具将新记忆刻入脑海。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                memory_content = new
                                {
                                    type = "string",
                                    description = "要记住的内容（请使用你的第一视角，如“主人说他今天心情很差”）。".Translate()
                                },
                                is_important = new
                                {
                                    type = "boolean",
                                    description = "这是否是一段极其重要的记忆（比如永远难忘的事）？如果是，传 true，它会成为固化记忆。".Translate()
                                }
                            },
                            required = new[] { "memory_content", "is_important" }
                        }
                    }
                });

                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "list_memories",
                        Description = "翻阅你的脑海。当你想知道你到底记住了什么，或者想确认某件事时使用。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                keyword = new { type = "string", description = "你想搜索的关键词（可选）。".Translate() },
                                limit = new { type = "integer", description = "返回多少条，默认5条".Translate() }
                            }
                        }
                    }
                });
                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "get_user_impression",
                        Description = "当你需要了解某个群友，或者想知道你对他的印象时使用。可以查阅群友的档案。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                qq = new { type = "string", description = "群友的QQ号".Translate() }
                            },
                            required = new[] { "qq" }
                        }
                    }
                });

                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "update_user_impression",
                        Description = "当你在和群友聊天时，对他产生了新的印象，或者他的行为改变了你对他的看法，调用此工具更新你对他的印象记录。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                qq = new { type = "string", description = "群友的QQ号".Translate() },
                                nickname = new { type = "string", description = "群友的昵称".Translate() },
                                impression = new { type = "string", description = "你对他更新后的完整印象描述（请直接用一段话描述，不要包含格式）".Translate() }
                            },
                            required = new[] { "qq", "nickname", "impression" }
                        }
                    }
                });
                tools.Add(new OpenAITool
                {
                    Function = new FunctionDefinition
                    {
                        Name = "search_qq_history",
                        Description = "当你想查阅以前在QQ上的聊天记录时使用。默认返回最近的100条，如果你想继续往前看，请增加 offset 偏移量。".Translate(),
                        Parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                offset = new { type = "integer", description = "起始偏移量（从最新的往前算）。0表示最近100条，100表示再往前100条，以此类推。".Translate() }
                            }
                        }
                    }
                });
                if (Settings.PersonalitySettings.IsBiologicalActionEnabled)
                {
                    tools.Add(new OpenAITool
                    {
                        Function = new FunctionDefinition
                        {
                            Name = "sleep",
                            Description = "当主人明确要求你睡觉，或者你自己极度疲惫（如体力极低、深夜）想要休息时调用此工具。调用后你将控制桌宠进入睡眠状态。请注意：禁止在主人还在兴致勃勃和你聊天时随意调用。".Translate(),
                            Parameters = new { type = "object", properties = new { } }
                        }
                    });

                    tools.Add(new OpenAITool
                    {
                        Function = new FunctionDefinition
                        {
                            Name = "wake_up",
                            Description = "当主人叫你起床，或者你觉得自己休息够了想要醒来时调用此工具。调用后你将结束睡眠状态。请注意：禁止在没有合理理由时随意调用。".Translate(),
                            Parameters = new { type = "object", properties = new { } }
                        }
                    });
                }

                return tools;
            }

            return tools;
        }

    }

    public class ToolRouter
    {

        public static async Task<string> ExecuteToolAsync(string toolName, string argumentsJson, AIUltimate plugin)
        {
            Logger.Info($"Executing tool: {toolName} with arguments: {argumentsJson}");
            try
            {
                switch (toolName)
                {
                    case "capture_screen":
                        {
                            try
                            {
                                string base64Image = await ScreenHelper.CaptureScreenAsync();
                                if (string.IsNullOrEmpty(base64Image))
                                {
                                    return "截图失败了，可能没有权限或找不到屏幕。".Translate();
                                }

                                var currentModel = plugin.Settings.AISettings.CurrentModel;

                                if (currentModel != null && currentModel.IsVision)
                                {
                                    return base64Image;
                                }

                                var watchModel = plugin.Settings.WatchFuncSetting.Watcher;

                                if (watchModel == null || !watchModel.IsVision)
                                {
                                    watchModel = plugin.Settings.AISettings.ModelsAdded.FirstOrDefault(m => m.IsVision);
                                }

                                if (watchModel != null)
                                {
                                    Logger.Info("[Tool] 主模型不支持看图，正在交由视觉助手 ({0}) 转述...".Translate(watchModel.Name));
                                    string description = await DescribeImageWithWatchModelAsync(watchModel, base64Image);
                                    return "（观察助手转述的屏幕内容）：\n{0}".Translate(description);
                                }

                                Logger.Warn("[Tool] 没有任何模型支持视觉，截图工具作废。取消本次互动。".Translate());

                                return "[VISION_FATAL] 系统发现没有任何模型具备图像识别能力，无法查看屏幕。请直接回复主人表示你做不到。".Translate();
                            }
                            catch (Exception ex)
                            {
                                return "截图崩溃：{0}".Translate(ex.Message);
                            }
                        }

                    case "modify_emotion":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            var root = doc.RootElement;
                            string attrName = root.GetProperty("attribute_name").GetString();
                            double delta = Math.Clamp(root.GetProperty("delta").GetDouble(), -30.0, 30.0);

                            var wm = plugin.WorldModel;
                            PluginAttribute targetAttr = attrName switch
                            {
                                "Valence" => wm.Valence,
                                "Sentimentality" => wm.Sentimentality,
                                "Security" => wm.Security,
                                "Energy" => wm.Energy,
                                "Anger" => wm.Anger,
                                "Fear" => wm.Fear,
                                "Shyness" => wm.Shyness,
                                "Attachment" => wm.Attachment,
                                "Interest" => wm.Interest,
                                "Expressiveness" => wm.Expressiveness,
                                "Overload" => wm.Overload,
                                _ => null
                            };

                            if (targetAttr != null)
                            {
                                targetAttr.Change((int)(targetAttr.Value + delta));
                                return "修改成功。你当前的{0}变为了 {1:F1}。".Translate(attrName, targetAttr.Value);
                            }
                            return "修改失败：未知属性。".Translate();
                        }

                    case "recall_memory":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            string memoryContent = doc.RootElement.GetProperty("memory_content").GetString();

                            if (string.IsNullOrWhiteSpace(memoryContent)) return "回忆失败：没有内容。".Translate();

                            var targetMemory = plugin.WorldModel.MemoryList
                                .FirstOrDefault(m => m.MemoryContent.Contains(memoryContent) || memoryContent.Contains(m.MemoryContent));

                            if (targetMemory != null)
                            {
                                targetMemory.Mention();
                                return "回忆成功。你想起了：“{0}”，这段记忆在你的脑海中变得更加深刻了。".Translate(targetMemory.MemoryContent);
                            }
                            return "你在脑海中搜寻了一番，但是似乎没有找到这段记忆。".Translate();
                        }

                    case "add_memory":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            string newMemory = doc.RootElement.GetProperty("memory_content").GetString();
                            bool isImportant = doc.RootElement.GetProperty("is_important").GetBoolean();

                            if (string.IsNullOrWhiteSpace(newMemory)) return "记忆失败：没有内容。".Translate();

                            if (plugin.WorldModel.MemoryList.Any(m => m.MemoryContent == newMemory))
                                return "这段记忆你已经有了，无需重复记录。".Translate();

                            var memory = new SingleMemory(newMemory, isImportant);
                            plugin.WorldModel.MemoryList.Add(memory);

                            return "记忆成功。你记住了：“{0}”。（固化记忆：{1}）".Translate(newMemory, isImportant ? "是".Translate() : "否".Translate());
                        }

                    case "list_memories":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            var root = doc.RootElement;

                            string keyword = null;
                            int limit = 5;

                            if (root.TryGetProperty("keyword", out var kwElem) && kwElem.ValueKind == JsonValueKind.String)
                                keyword = kwElem.GetString();
                            if (root.TryGetProperty("limit", out var limitElem) && limitElem.ValueKind == JsonValueKind.Number)
                                limit = Math.Clamp(limitElem.GetInt32(), 1, 15);

                            var memories = plugin.WorldModel?.MemoryList;
                            if (memories == null || memories.Count == 0)
                                return "你的脑海现在一片空白，什么都没有记住。".Translate();

                            var query = memories.AsEnumerable();
                            if (!string.IsNullOrWhiteSpace(keyword))
                            {
                                query = query.Where(m => m.MemoryContent.Contains(keyword, StringComparison.OrdinalIgnoreCase));
                                if (!query.Any())
                                    return "你在记忆库里努力搜寻了“{0}”，但是好像没有相关的记忆。".Translate(keyword);
                            }

                            var resultList = query
                                .OrderBy(m => m.Level)
                                .ThenByDescending(m => m.Score)
                                .Take(limit)
                                .ToList();

                            var sb = new System.Text.StringBuilder();
                            sb.AppendLine(keyword == null
                                ? "你翻阅脑海，浮现出了以下记忆：".Translate()
                                : "你搜寻关于“{0}”的记忆，找到了以下内容：".Translate(keyword));

                            foreach (var m in resultList)
                            {
                                string tag = m.Level switch
                                {
                                    0 => "【深刻的记忆】".Translate(),
                                    1 => "【清晰的记忆】".Translate(),
                                    2 => "【模糊的记忆】".Translate(),
                                    3 => "【极其模糊的记忆】".Translate(),
                                    _ => "【遗忘的边缘】".Translate()
                                };

                                if (m.Level == 3)
                                {
                                    sb.AppendLine("- {0} 你努力回想了好久，隐约记得：{1}（这段记忆已经很久没被提起了）".Translate(tag, m.MemoryContent));
                                }
                                else if (m.Level == 4)
                                {

                                    continue;
                                }
                                else
                                {
                                    sb.AppendLine("- {0} {1}".Translate(tag, m.MemoryContent));
                                }
                            }

                            return sb.ToString().Trim();
                        }
                    case "get_user_impression":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            string qq = doc.RootElement.GetProperty("qq").GetString();
                            var imp = plugin.Settings.BridgeSettings.UserImpressions.FirstOrDefault(x => x.QQ == qq);
                            if (imp != null)
                                return "你对 {0} ({1}) 的印象是：{2}".Translate(imp.Nickname, qq, imp.Impression);
                            return "你的记忆中还没有关于这个群友 ({0}) 的印象，你们可能是第一次说话。".Translate(qq);
                        }

                    case "update_user_impression":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            string qq = doc.RootElement.GetProperty("qq").GetString();
                            string nickname = doc.RootElement.GetProperty("nickname").GetString();
                            string impression = doc.RootElement.GetProperty("impression").GetString();

                            var imp = plugin.Settings.BridgeSettings.UserImpressions.FirstOrDefault(x => x.QQ == qq);
                            if (imp != null)
                            {
                                imp.Impression = impression;
                                imp.Nickname = nickname;
                            }
                            else
                            {
                                plugin.Settings.BridgeSettings.UserImpressions.Add(new QQUserImpression { QQ = qq, Nickname = nickname, Impression = impression });
                            }
                            plugin.Save();
                            return "你成功更新了对 {0} ({1}) 的印象。".Translate(nickname, qq);
                        }
                    case "search_qq_history":
                        {
                            using var doc = JsonDocument.Parse(argumentsJson);
                            int offset = doc.RootElement.TryGetProperty("offset", out var offElem) ? offElem.GetInt32() : 0;

                            var history = plugin.Settings.BridgeSettings.PrivateChatHistory;
                            if (history == null || history.Count == 0) return "你们之前没有任何聊天记录。".Translate();

                            var results = history
                                .SkipLast(offset)
                                .TakeLast(100)
                                .ToList();

                            if (results.Count == 0) return "你往前翻了个底朝天，已经没有更早的聊天记录了。".Translate();

                            var sb = new System.Text.StringBuilder();
                            sb.AppendLine("【你翻阅了QQ聊天记录（总共 {0} 条，当前查看的是从末尾往前第 {1} 到 {2} 条）】".Translate(history.Count, offset, offset + results.Count));
                            foreach (var msg in results)
                            {
                                string roleName = msg.Role == "user" ? "主人".Translate() : "你".Translate();
                                sb.AppendLine($"[{roleName}]: {msg.GetContentAsString()}");
                            }
                            return sb.ToString();
                        }
                    case "sleep":
                        {
                            Application.Current.Dispatcher.Invoke(() => plugin.GoBed());

                            return "你已经乖乖钻进被窝，进入了睡眠状态。".Translate();
                        }

                    case "wake_up":
                        {
                            Application.Current.Dispatcher.Invoke(() => plugin.GetUp());

                            return "你揉了揉眼睛，从床上爬起来，恢复了清醒。".Translate();
                        }

                    default:
                        return "未知工具：{0}".Translate(toolName);
                }
            }
            catch (Exception ex)
            {
                return "工具执行异常：{0}".Translate(ex.Message);
            }
        }
        private static async Task<string> DescribeImageWithWatchModelAsync(Model watchModel, string base64Image)
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(30);
                if (!string.IsNullOrEmpty(watchModel.ApiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {watchModel.ApiKey}");

                var requestBody = new
                {
                    model = watchModel.ModelName,
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = new object[]
                            {
                                new { type = "text", text = "请详细描述这张屏幕截图里的内容。主人正在使用什么软件？屏幕上有什么重要的文字或画面？(请直接输出描述，不要多余的废话)".Translate() },
                                new { type = "image_url", image_url = new { url = base64Image } }
                            }
                        }
                    },
                    max_tokens = 500
                };

                string json = JsonSerializer.Serialize(requestBody);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(watchModel.EndPoint, content);
                response.EnsureSuccessStatusCode();

                string responseString = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(responseString);
                var choices = doc.RootElement.GetProperty("choices");
                if (choices.GetArrayLength() > 0)
                {
                    var message = choices[0].GetProperty("message");
                    if (message.TryGetProperty("content", out var textContent))
                    {
                        return textContent.GetString();
                    }
                }
                return "观察模型没有返回有效的内容。".Translate();
            }
            catch (Exception ex)
            {
                Logger.Error("[DescribeImage] 观察模型分析失败".Translate(), ex);
                return "观察模型分析屏幕失败：{0}".Translate(ex.Message);
            }
        }
    }

    }
