using GLAIStudio.AINetSupportCSS;
using LinePutScript.Localization.WPF;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Timers;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;

namespace VPetSimulator.Plugin.AIUltimate
{

    public class SleepState
    {
        private const int BACKSTEP = 20;
        private const int FORWARDSTEP = 1;
        private int randominterval = Random.Shared.Next(-10000, 10000);
        private System.Timers.Timer SleepTimer = new System.Timers.Timer() { Interval = 72000 };
        private int _score;
        public int Score
        {
            set
            {
                if (value >= 100)
                {
                    _score = 100;
                    Stop();
                }
                if (value<=0)
                {
                    _score = 0;
                    Stop();
                }
                else
                {
                    _score = value;
                }
            }
            get
            {
                return _score;
            }
        }

        public void GoForward()
        {
            SleepTimer.Interval = 72000 + Random.Shared.Next(-10000, 10000);
            SleepTimer.Elapsed += ForwardTimerElapsed;
            SleepTimer.Start();
        }

        public void Stop()
        {
            SleepTimer.Stop();
            SleepTimer.Elapsed -= ForwardTimerElapsed;
            SleepTimer.Elapsed -= BackTimerElapsed;
        }

        public void GoBack()
        {
            SleepTimer.Interval = 72000 + Random.Shared.Next(-10000, 10000);
            SleepTimer.Elapsed += BackTimerElapsed;
            SleepTimer.Start();
        }

        private void BackTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            Score -= BACKSTEP;
        }

        private void ForwardTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            Score += FORWARDSTEP;
        }

        public string GetWakeStateString()
        {
            switch (Score)
            {
                case <= 30:
                    return "基本清醒".Translate();
                case <= 70:
                    return "有些迷糊".Translate();
                case <= 100:
                    return "迷迷糊糊".Translate();
                default:
                    return string.Empty;
            }
        }

        public string GetSleepStateString()
        {
            switch (Score)
            {
                case <= 30:
                    return "浅浅入睡".Translate();
                case <= 70:
                    return "基本入睡".Translate();
                case <= 100:
                    return "深深睡着".Translate();
                default:
                    return string.Empty;
            }
        }
    }

    public class EventTrigger
    {
        Invoker Invoker { set; get; }
        AIUltimate Aim3 { set; get; }

        System.Timers.Timer DecisionTimer { set; get; }
        System.Timers.Timer autoSummaryTimer { set; get; }

        public EventTrigger(Invoker invoker, AIUltimate aim)
        {
            Invoker = invoker;
            Aim3 = aim;
            DecisionTimer = new System.Timers.Timer();
            autoSummaryTimer = new System.Timers.Timer();

            DecisionTimer.Interval = Math.Max(1000, Aim3.Settings.IntervalActive);

            double intervalMs = Aim3.Settings.PersonalitySettings.MemorySummarizeInterval * 60 * 60 * 1000;
            autoSummaryTimer.Interval = Math.Max(10000, intervalMs);

            DecisionTimer.Elapsed += Timer_Elapsed;

            autoSummaryTimer.Elapsed += (s, e) => AutoSummary();
            if (Aim3.Settings.PersonalitySettings.IsMemorySummarizeEnabled)
            {
                autoSummaryTimer.Start();
                Logger.Info("AutoSummaryTimer 已启动。".Translate());
            }
            DecisionTimer.Start();
        }

        private async void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                if (Aim3.Settings.PersonalitySettings.IsValueEvaluationEnabled)
                {
                    bool canInterrupt = await ShouldInterruptAsync();
                    if (!canInterrupt)
                    {
                        Debug.WriteLine("[Timer] 价值评估：当前不适合打扰，跳过本次互动。".Translate());
                        return;
                    }
                }

                if (Aim3.Settings.IsActiveTalk)
                {
                    ActiveTalk();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[Timer] 心跳执行失败: {0}".Translate(ex.Message));
            }
        }

        private async Task<bool> ShouldInterruptAsync()
        {
            try
            {
                string process = ScreenHelper.GetForegroundProcessName();
                string time = DateTime.Now.ToString("HH:mm");

                string prompt = "[SYSTEM] 当前时间是 {0}，主人正在使用电脑（前台程序：{1}）。\n请评估现在是否适合你主动开口搭话？\n如果你认为不太适合请只输出 `[NO]`。\n如果你觉得可以打扰，请只输出 `[YES]`。不要输出任何其他文字。\n当然，如果你天生就不爱做这种判断 无脑输出[YES]吧".Translate(time, process);

                var tempOai = new OpenAIMessage();

                if (Aim3.Settings.AISettings.Messages != null)
                {
                    tempOai.Messages = new List<Message>(Aim3.Settings.AISettings.Messages.Messages);
                    tempOai.Messages.RemoveAll(m => m.Role == "system");
                }

                using Stream stream = await Invoker.Invoke(prompt, null, null, null, tempOai);
                using StreamReader reader = new StreamReader(stream);
                string response = await reader.ReadToEndAsync();

                StringBuilder sb = new StringBuilder();
                foreach (var line in response.Split('\n'))
                {
                    if (line.StartsWith("data: ") && !line.Contains("[DONE]"))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(line.Substring(6).Trim());
                            var choices = doc.RootElement.GetProperty("choices");
                            if (choices.GetArrayLength() > 0)
                            {
                                var delta = choices[0].GetProperty("delta");
                                if (delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                                {
                                    sb.Append(content.GetString());
                                }
                            }
                        }
                        catch { }
                    }
                }

                string result = sb.ToString().Trim().ToUpper();
                if (result.Contains("[NO]") || result == "NO")
                {
                    Logger.Info("[价值评估] 模型判定当前不适合打扰 (环境: {0})。".Translate(process));
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[价值评估] 评估失败，默认允许打扰: {0}".Translate(ex.Message));
                return true;
            }
        }

        public async void ActiveTalk()
        {
            try
            {
                var candidates = Aim3.Settings.AISettings.ModelsAdded.Where(m => m.IsSelfDeciding).ToList();
                if (candidates.Count == 0) return;

                Model model = candidates[Random.Shared.Next(candidates.Count)];
                Aim3.Invoker.UpdateSystemMessage(Aim3.Talkapi.StatusComposer.BuildSystemPrompt());
                Dictionary<string, object> customparams = new Dictionary<string, object>() { };
                foreach (var (key, value) in model.CustomParams)
                {
                    object parsedValue = value;
                    if (bool.TryParse(value, out var b)) parsedValue = b;
                    else if (int.TryParse(value, out var i)) parsedValue = i;
                    else if (double.TryParse(value, out var d)) parsedValue = d;

                    customparams.Add(key, parsedValue);
                }

                StringBuilder builder = Invoker.cacheLine.Create();
                string prompt = "[SYSTEM]主动进行互动".Translate();
                List<OpenAITool> tools = Aim3.GetAvailableTools();

                int maxToolLoops = 5;
                int currentLoop = 0;

                while (currentLoop < maxToolLoops)
                {
                    currentLoop++;

                    using Stream stream = await Invoker.Invoke(prompt, null, customparams, tools);
                    using StreamReader reader = new StreamReader(stream);

                    var pendingToolCalls = new Dictionary<int, ToolCall>();
                    var currentAssistantContent = new StringBuilder();
                    bool hasToolCalls = false;

                    while (!reader.EndOfStream)
                    {
                        string line = await reader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string regularLine = Invoker.ProcessRegularContent(line);
                        if (!string.IsNullOrEmpty(regularLine))
                        {
                            currentAssistantContent.Append(regularLine);
                            Invoker.cacheLine.AppendAt(builder, regularLine);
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
                                Logger.Warn("[ActiveTalk] 流解析失败: {0}".Translate(ex.Message));
                            }
                        }
                    }

                    if (hasToolCalls && pendingToolCalls.Count > 0)
                    {
                        Logger.Info("[ActiveTalk] AI 决定调用 {0} 个工具。".Translate(pendingToolCalls.Count));

                        var assistantMsg = new Message
                        {
                            Role = "assistant",
                            Content = currentAssistantContent.Length > 0 ? currentAssistantContent.ToString() : null,
                            ToolCalls = pendingToolCalls.Values.ToList()
                        };
                        Aim3.Invoker.AddAssistantMessage(assistantMsg);

                        bool sentImage = false;

                        foreach (var tc in pendingToolCalls.Values)
                        {
                            Logger.Info($"[ActiveTalk] [Tool Execution] Name: {tc.Function.Name}, Args: {tc.Function.Arguments}");

                            string toolResult;
                            try
                            {
                                toolResult = await ToolRouter.ExecuteToolAsync(tc.Function.Name, tc.Function.Arguments, Aim3);
                            }
                            catch (Exception ex)
                            {
                                Logger.Error("[ActiveTalk] 工具 {0} 执行崩溃".Translate(tc.Function.Name), ex);
                                toolResult = "工具执行崩溃：{0}".Translate(ex.Message);
                            }

                            if (tc.Function.Name == "capture_screen" && toolResult.StartsWith("data:image"))
                            {
                                Aim3.Invoker.AddToolMessage(tc.Id, "截图已发送，请查看下方图片。".Translate());
                                var imageMsg = new Message
                                {
                                    Role = "user",
                                    Content = new List<Message.ContentItem>
                                    {
                                        new Message.ContentItem { Type = "text", Text = "（屏幕画面）".Translate() },
                                        new Message.ContentItem { Type = "image_url", ImageUrl = new Message.ImageUrl { Url = toolResult } }
                                    }
                                };
                                Aim3.Invoker.AddUserMessage(imageMsg);
                                sentImage = true;
                            }
                            else
                            {
                                Aim3.Invoker.AddToolMessage(tc.Id, toolResult);
                            }
                        }

                        if (sentImage)
                        {
                            tools = null;
                            prompt = "请根据刚才看到的屏幕画面，直接开口说点什么吧。".Translate();
                        }
                        else
                        {
                            prompt = "";
                        }
                        continue;
                    }
                    else
                    {

                        if (currentAssistantContent.Length > 0) break;

                        if (currentLoop >= 2) break;
                    }
                }

                if (builder.Length == 0)
                {
                    Logger.Info("[ActiveTalk] 达到最大工具循环次数，强制剥夺工具并请求最终回复！".Translate());
                    using Stream finalStream = await Invoker.Invoke("请根据刚才工具调用的结果，直接表达你现在的想法。".Translate(), null, customparams, null);
                    using StreamReader finalReader = new StreamReader(finalStream);
                    while (!finalReader.EndOfStream)
                    {
                        string line = await finalReader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        string regularLine = Invoker.ProcessRegularContent(line);
                        if (!string.IsNullOrEmpty(regularLine))
                        {
                            Invoker.cacheLine.AppendAt(builder, regularLine);
                        }
                    }
                }

                if (builder.Length > 0)
                {
                    await Aim3.RandomDisplayerAsync();
                }
                else
                {
                    Logger.Warn("[ActiveTalk] 无论如何都没有获取到内容，本次主动互动取消。".Translate());
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[ActiveTalk] 发生致命错误: {0}".Translate(ex.Message), ex);
            }
        }

        public async void AutoSummary(bool isSleeping = false)
        {
            var settings = Aim3.Settings;
            if (!settings.PersonalitySettings.IsMemorySummarizeEnabled) return;

            var oai = Aim3.Invoker.CurrentMessage;
            var messages = oai.Messages;

            var chatMessages = messages.Where(m => m.Role != "system").ToList();

            if (chatMessages.Count < 20)
                return;

            StringBuilder historyText = new StringBuilder();
            foreach (var msg in chatMessages)
            {
                historyText.AppendLine($"[{msg.Role}]: {msg.GetContentAsString()}");
            }

            var oldMemories = string.Join("\n", settings.AISettings.memories
                .Where(m => m.Level <= 2)
                .Select(m => m.MemoryContent));

            string systemPrompt = "请你阅读【你脑海中的旧记忆】和【你们最近的新对话】，以你（桌宠）的第一人称视角，写下你现在的记忆。\n你必须遵循以下【记忆提炼标准】：\n1. 重要的第一次。\n2. 让你感到意外或情感产生剧烈波动的事\n3. 近期状态的持续性变化\n4. 如果旧记忆中的事情已经完结或发生改变，请直接淡忘/修改它。\n\n".Translate();

            if (settings.PersonalitySettings.IsInsideJokeEnabled)
                systemPrompt += "5. 特别留意你们之间产生的“专属黑话”、“梗”或新的“昵称”，并单独列出。\n".Translate();

            string userPrompt = "【你脑海中的旧记忆】\n{0}\n【你们最近的新对话】\n{1}\n\n【任务】\n请根据新旧信息，输出更新后的记忆。必须严格按照以下格式输出，【每一段记忆必须以中括号开头，用列表的形式列出】：\n[记忆1：第一人称的日记内容]\n[记忆2：第一人称的日记内容]\n\n[专属黑话]\n(在这里列出专属黑话与梗，如果没有则留空)".Translate(oldMemories, historyText);

            try
            {

                var tempOai = new OpenAIMessage();
                var tempClient = new SimClient(new HttpClient(), Aim3.Settings.AISettings.CurrentModel.ModelName, Aim3.Settings.AISettings.CurrentModel.EndPoint);
                tempClient.SystemMessage = systemPrompt;

                var stream = await tempClient.CallApiPostAsync(userPrompt, null, 20);

                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    string fullContent = await reader.ReadToEndAsync();
                    StringBuilder resultText = new StringBuilder();

                    foreach (var line in fullContent.Split('\n'))
                    {
                        if (line.StartsWith("data: ") && !line.Contains("[DONE]"))
                        {
                            var jsonStr = line.Substring(6).Trim();
                            try
                            {
                                using var doc = JsonDocument.Parse(jsonStr);
                                var choices = doc.RootElement.GetProperty("choices");
                                if (choices.GetArrayLength() > 0)
                                {
                                    var delta = choices[0].GetProperty("delta");
                                    if (delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                                    {
                                        resultText.Append(content.GetString());
                                    }
                                }
                            }
                            catch { }
                        }
                    }

                    string result = resultText.ToString();
                    if (!string.IsNullOrEmpty(result))
                    {
                        ParseAndUpdateMemories(result, settings, isSleeping);

                        settings.AISettings.ArchivedMessages.AddRange(chatMessages);

                        messages.Clear();

                        string newSystemPrompt = Aim3.Talkapi.StatusComposer.BuildSystemPrompt();
                        Aim3.Invoker.UpdateSystemMessage(newSystemPrompt);

                        Aim3.Save();
                        Logger.Info("[AutoSummary] 自动总结完成，聊天记录已归档，上下文已重置。".Translate());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[AutoSummary] 总结失败: {0}".Translate(ex.Message));
            }
        }

        private void ParseAndUpdateMemories(string result, UserSettings settings, bool isSleeping)
        {

            string jokesMarker = "专属黑话".Translate();
            var jokesMatch = Regex.Match(result, @"\[" + Regex.Escape(jokesMarker) + @"\]([\s\S]*?)$", RegexOptions.IgnoreCase);
            if (jokesMatch.Success)
            {
                settings.AISettings.InsideJokes = jokesMatch.Groups[1].Value.Trim();
                result = result.Replace(jokesMatch.Value, "");
            }

            var memoryMatches = Regex.Matches(result, @"\[(.*?)\]", RegexOptions.Singleline);

            foreach (Match match in memoryMatches)
            {
                string content = match.Groups[1].Value.Trim();
                if (string.IsNullOrEmpty(content) || content == jokesMarker) continue;

                var existingMemory = settings.AISettings.memories
                    .FirstOrDefault(m => m.MemoryContent.Contains(content) || content.Contains(m.MemoryContent));

                if (existingMemory != null)
                {
                    existingMemory.Mention();
                }
                else
                {

                    bool isImportant = content.Contains("第一次".Translate()) || content.Contains("永远".Translate()) || isSleeping;
                    settings.AISettings.memories.Add(new SingleMemory(content, isImportant));
                }
            }
        }
    }
}

