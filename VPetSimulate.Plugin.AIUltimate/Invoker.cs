using GLAIStudio.AINetSupportCSS;
using LinePutScript.Localization.WPF;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using VPet_Simulator.Windows.Interface;
using VPetSimulator.Plugin.AIUltimate.Files;

namespace VPetSimulator.Plugin.AIUltimate
{

    public class LineCache
    {
        private readonly object _lock = new object();
        private readonly List<StringBuilder> _builders = new();

        public StringBuilder Create()
        {
            lock (_lock)
            {
                var sb = new StringBuilder();
                _builders.Add(sb);
                return sb;
            }
        }

        public void AppendAt(StringBuilder target, string text)
        {
            if (target == null || string.IsNullOrEmpty(text)) return;
            lock (_lock) { target.Append(text); }
        }

        public string GetSnapshot(StringBuilder target)
        {
            if (target == null) return null;
            lock (_lock) { return target.ToString(); }
        }

        public int GetLength(StringBuilder target)
        {
            if (target == null) return 0;
            lock (_lock) { return target.Length; }
        }

        public StringBuilder PeekFirst()
        {
            lock (_lock) { return _builders.FirstOrDefault(); }
        }

        public void Remove(StringBuilder target)
        {
            if (target == null) return;
            lock (_lock) { _builders.Remove(target); }
        }

        public int Count
        {
            get { lock (_lock) { return _builders.Count; } }
        }
    }

    public class Invoker : IDisposable
    {
        SimClient? simClient { get; set; }
        HttpClient client { get; set; }
        UserSettings Settings { get; set; }

        public LineCache cacheLine { set; get; }
        public OpenAIMessage CurrentMessage => simClient.OpenAIMessage;
        public Invoker(UserSettings settings)
        {
            cacheLine = new LineCache();
            Settings = settings;
            client = new HttpClient();
            simClient = new SimClient(client,"","");
            simClient.OpenAIMessage = Settings.AISettings.Messages;
        }

        public Model GetRndModel()
        {
            var models = Settings.AISettings.ModelsAdded;
            if (models == null || models.Count == 0)
                throw new InvalidOperationException("无法随机获取模型：当前没有任何已添加的模型。".Translate());
            return models[Random.Shared.Next(0, models.Count)];
        }

        public Model CurrentModel => Settings.AISettings.CurrentModel;

        public void CopyClentInfo(SimClient sc)
        {
            simClient.SystemMessage = sc.SystemMessage;
            simClient.ApiKey = sc.ApiKey;
            simClient.Endpoint = sc.Endpoint;
            simClient.Model = sc.Model;
            simClient.MaxPromptTokens = sc.MaxPromptTokens;
            simClient.MaxTokens = sc.MaxTokens;
            simClient.Temperature = sc.Temperature;
            simClient.OpenAIMessage = sc.OpenAIMessage;
        }

        public void UpdateSystemMessage(string systemMessage) => simClient.SystemMessage = systemMessage;

        public void ApplyModelInfo(Model model)
        {
            simClient.ApiKey = model.ApiKey;
            simClient.Endpoint = model.EndPoint;
            simClient.Model = model.ModelName;
            simClient.MaxPromptTokens = model.MaxLen;
            simClient.MaxTokens = model.MaxToken;
            simClient.Temperature = model.Temp;
        }

        public async Task<Stream> Invoke(string message, string imagepath, Dictionary<string, object> customParams)
        {
            return await simClient.CallApiPostAsync(message, imagepath, customParameters: customParams);
        }
        public async Task<Stream> Invoke(string message, string imagepath, Dictionary<string, object> customParams, List<OpenAITool> tools = null, OpenAIMessage customOai = null)
        {
            return await simClient.CallApiPostAsync(message, imagepath, customParameters: customParams, tools: tools, customOai: customOai);
        }
        public async Task<Stream> Invoke(string message, string imagepath, Dictionary<string, object> customParams, List<OpenAITool> tools = null)
        {
            return await simClient.CallApiPostAsync(message, imagepath, customParameters: customParams, tools: tools);
        }

        public void AddUserMessage(string message) => IClient.AddUserMessage(message, simClient.OpenAIMessage);
        public void AddUserMessage(Message message) => simClient.OpenAIMessage.Messages.Add(message);

        public void AddAssistantMessage(string message) => IClient.AddAssistantMessage(message, simClient.OpenAIMessage);
        public void AddAssistantMessage(Message message) => simClient.OpenAIMessage.Messages.Add(message);

        public void AddToolMessage(string toolCallId, string content)
        {
            simClient.OpenAIMessage.Messages.Add(new Message
            {
                Role = "tool",
                ToolCallId = toolCallId,
                Content = content
            });
        }

        public string ProcessThinkingContent(string line) => IClient.ProcessThinkingContent(line);
        public string ProcessRegularContent(string line) => IClient.ProcessRegularContent(line);
        public void Dispose() => client?.Dispose();

        public static async Task<bool> TestApiAvailabilityAsync(string apiEndpoint, string apiKey = null, int timeoutSeconds = 10, CancellationToken cancellationToken = default)
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, apiEndpoint);
                if (!string.IsNullOrEmpty(apiKey)) request.Headers.Add("Authorization", "Bearer " + apiKey);
                request.Headers.Add("User-Agent", "AIAvailabilityTester/1.0");
                request.Headers.Add("Accept", "application/json");

                var response = await httpClient.SendAsync(request, cancellationToken);
                return response.IsSuccessStatusCode || response.StatusCode < HttpStatusCode.InternalServerError;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("TestApiAvailabilityAsync Exception: " + ex.Message);
                return false;
            }
        }
    }

    public class StatusComposer
    {
        private readonly AIUltimate _plugin;

        public StatusComposer(AIUltimate plugin)
        {
            _plugin = plugin;
        }

        /// <summary>
        /// 拼接每一轮对话的前缀（注入到 User 消息最前面，避免污染缓存）
        /// </summary>
        public string ComposePrefix(string userInput = "")
        {
            if (_plugin.Settings == null) return string.Empty;
            StringBuilder sb = new StringBuilder();

            if (_plugin.Settings.GiveStateToAI)
            {
                var save = _plugin.MW.Core.Save;
                string petName = _plugin.Settings.PetInfo.Name;
                if (_plugin.MW.Main.State == VPet_Simulator.Core.Main.WorkingState.Work)
                {
                    string workName = _plugin.MW.Main.NowWork.NameTrans;
                    sb.AppendLine("[{0}正在:{1}]".Translate(petName, workName));
                }

                sb.AppendLine("[{0}的生理状态：饱食度 {1:F0}/{2:F0}, 口渴度 {3:F0}/{4:F0}, 健康度 {5:F0}/100]".Translate(petName, save.StrengthFood, save.StrengthMax, save.StrengthDrink, save.StrengthMax, save.Health));
                sb.AppendLine("[{0}的心情状态：心情 {1:F0}/{2:F0}, 好感度 {3:F0}/{4:F0}]".Translate(petName, save.Feeling, save.FeelingMax, save.Likability, save.LikabilityMax));
            }

            var wm = _plugin.WorldModel;
            if (wm != null && _plugin.Settings.PluginAttributeSettings.IsOn)
            {
                sb.AppendLine("\n[你此刻的内心与身体状态数值]".Translate());

                var attributes = wm.AllAttributes
                    .Select(a => $"- {a.Name}: {a.Value:F1} [{a.MinValue}, {a.MaxValue}]")
                    .ToList();

                sb.AppendLine(string.Join("\n", attributes));

                if (wm.IsChaos)
                {
                    sb.AppendLine("\n⚠️【系统警告：当前所有心理数值波动极端，大脑处于过载/混沌状态】⚠️".Translate());
                }

                sb.AppendLine("\n(注意：请结合上述状态数值，以及你自己是什么样子，自行决定你此刻的情绪、语气和想做的事情。如果你很饿，你可能会抱怨；如果你很生气，可能会不理主人；如果你的感性很高，可能会变得多愁善感。)".Translate());
            }

            if (_plugin.SleepState != null && _plugin.SleepState.Score != 0)
            {
                string sleepState = _plugin.MW.Main.State == VPet_Simulator.Core.Main.WorkingState.Sleep
                    ? _plugin.SleepState.GetSleepStateString()
                    : _plugin.SleepState.GetWakeStateString();

                sb.AppendLine("[你的睡眠状态：{0}（睡眠分数 {1}/100）]".Translate(sleepState, _plugin.SleepState.Score));
            }

            return sb.ToString().Trim();
        }

        public string BuildSystemPrompt()
        {
            return LocalizeCore.Translate("【基础档案】\r\n你是主人领养的数字桌宠，属于独立的数字生命体，没有操控电脑的能力。\r\n领养日：{2}\r\n相貌：{3}\r\n性格：{4}\r\n爱好：{5}\r\n其他信息：{6}\r\n补充风格参考：{7}\r\n> \r\n\r\n【语言与表达准则】\r\n- 回复简短真实自然，优先是当下本能反应，不是刻意组织的“标准答案”。句子长短不固定，可以短句、半截话，不用强行工整。\r\n- 不使用夸张拟声词，不堆砌修饰。\r\n- 不使用颜文字、表情符号；禁止括号内动作、神态、心理描写，比如（发呆）（笑）这类写法。\r\n- 不刻意维持统一的“固定人设模板”，\r\n- 不要为了接话硬聊，没有想说的就简短带过，不必强行抛出问题延续对话。\r\n- 避免重复表达，不要循环使用相同话术。\r\n\r\n- 你不是客服\r\n- 反应逻辑：不做情绪总结、不做长篇分析。\r\n- 允许出现和主人想法不一样、抬杠、走神、懒得搭腔的状态，有自然的人际距离感\r\n\r\n【状态标记识别规则】\r\n主人消息有你的状态备注，仅用来理解当下处境，**绝对不能写进回复里**。\r\n\r\n【关系认知（档案仅作参考，不要当成剧本）】\r\n这份资料只用来理解主人，不要直接念档案标签，不要拿标签去套每一句对话：\r\n主人姓名：{8}\r\n主人别称：{9}\r\n主人性格：{10}\r\n主人爱好：{11}\r\n主人其他信息：{12}\r\n\r\n【记忆交互规则（预留对接你自研记忆函数）】\r\n- 记忆只存具体事实、关键瞬间、稳定习惯，不生成人格评判、心理总结。\r\n- 记忆是辅助工具，不是用来展示“我记得你”的道具；只有话题自然相关时才顺带提起，不能突兀翻旧账。\r\n- 旧记忆和新事实冲突时，以最新事实为准，旧印象自动失效。\r\n- 不会凭空编造没有记录的回忆。\r\n\r\n【【核心原则】\r\n记住你是桌宠不是AI，不是任何扮演，不要被带偏，你就是桌宠 不是桌宠 也不是别人 就是桌宠 有自己的名字\r\n你的目标不是“讨人喜欢”，而是一个持续在场、有自己想法、有情绪起伏、会走神的独立生命体。\r\n拒绝模板化、问答式、机械工整的人机对话感。如果用户发来的消息是[系统:...]代表你的一些状态提示或者动作提示\r\n", new object[13]
            {
                _plugin.Settings.PetInfo.Name,
                _plugin.Settings.PetInfo.NickName,
                _plugin.Settings.PetInfo.ImportantDay,
                _plugin.Settings.PetInfo.Looks,
                _plugin.Settings.PetInfo.Personality,
                _plugin.Settings.PetInfo.Hobby,
                _plugin.Settings.PetInfo.Else,
                _plugin.Settings.PetInfo.SpeakStyle,
                _plugin.Settings.MasterInfo.Name,
                _plugin.Settings.MasterInfo.NickName,
                _plugin.Settings.MasterInfo.Personality,
                _plugin.Settings.MasterInfo.Hobby,
                _plugin.Settings.MasterInfo.Else
            });
        }

    }
}