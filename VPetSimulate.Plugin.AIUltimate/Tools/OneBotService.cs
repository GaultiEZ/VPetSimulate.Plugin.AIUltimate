using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{
    public class OneBotService
    {
        public static OneBotService Instance { get; } = new OneBotService();

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private BridgeSettings _settings;
        private bool _isConnecting;

        public event Action<string, string, string, bool, string> OnQQMessageReceived;

        private OneBotService() { }

        public async void Start(BridgeSettings settings)
        {
            if (_isConnecting) return;
            _settings = settings;
            _isConnecting = true;
            _cts = new CancellationTokenSource();

            try
            {
                Logger.Info("[OneBot] 正在连接 QQ NapCat...".Translate());
                _ws = new ClientWebSocket();

                if (!string.IsNullOrEmpty(_settings.AccessToken))
                {
                    _ws.Options.SetRequestHeader("Authorization", $"Bearer {_settings.AccessToken}");
                }

                await _ws.ConnectAsync(new Uri(_settings.WebSocketUrl), _cts.Token);
                Logger.Info("[OneBot] QQ 桥接连接成功！".Translate());

                _ = Task.Run(() => ReceiveLoopAsync(_cts.Token));
            }
            catch (Exception ex)
            {
                Logger.Error("[OneBot] QQ 桥接连接失败: {0}".Translate(ex.Message));
                _isConnecting = false;
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
            _ws?.Dispose();
            _ws = null;
            _isConnecting = false;
            Logger.Info("[OneBot] QQ 桥接已断开。".Translate());
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[1024 * 8];
            var sb = new StringBuilder();

            while (!token.IsCancellationRequested && _ws.State == WebSocketState.Open)
            {
                try
                {
                    var result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Close) break;

                    sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    if (!result.EndOfMessage) continue;

                    string json = sb.ToString();
                    sb.Clear();
                    Logger.Info($"[OneBot RAW] {json}");
                    ParseMessage(json);
                }
                catch (Exception ex)
                {
                    Logger.Error("[OneBot] 接收消息异常: {0}".Translate(ex.Message));
                    await Task.Delay(3000, token);
                    if (!token.IsCancellationRequested) Start(_settings);
                    break;
                }
            }
        }

        private void ParseMessage(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (!root.TryGetProperty("post_type", out var postType) || postType.GetString() != "message")
                    return;

                string messageType = root.GetProperty("message_type").GetString();
                long selfId = root.GetProperty("self_id").GetInt64();
                long userId = root.GetProperty("user_id").GetInt64();

                string nickname = "未知".Translate();
                if (root.TryGetProperty("sender", out var senderElem) && senderElem.TryGetProperty("nickname", out var nickElem))
                {
                    nickname = nickElem.GetString() ?? "未知".Translate();
                }

                if (selfId == userId)
                    return;

                bool isGroup = messageType == "group";

                if (!isGroup)
                {
                    if (!_settings.EnablePrivateChat) return;
                    if (!string.IsNullOrEmpty(_settings.MasterQQ) && userId.ToString() != _settings.MasterQQ) return;
                }
                else
                {
                    if (!_settings.EnableGroupChat) return;
                }

                string groupId = isGroup && root.TryGetProperty("group_id", out var gid) ? gid.GetInt64().ToString() : "";

                string text = "";
                if (root.TryGetProperty("message", out var messageElem))
                {
                    if (messageElem.ValueKind == JsonValueKind.String)
                    {
                        text = messageElem.GetString() ?? "";
                    }
                    else if (messageElem.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var msgPart in messageElem.EnumerateArray())
                        {
                            if (msgPart.TryGetProperty("type", out var typeElem) && typeElem.GetString() == "text")
                            {
                                if (msgPart.TryGetProperty("data", out var dataElem) && dataElem.TryGetProperty("text", out var tElem))
                                {
                                    text += tElem.GetString();
                                }
                            }
                        }
                    }
                }

                text = System.Text.RegularExpressions.Regex.Replace(text, @"\[CQ:.*?\]", "").Trim();

                if (!string.IsNullOrWhiteSpace(text))
                {
                    Logger.Info("[OneBot] 收到消息 ({0}/{1}): {2}".Translate(nickname, userId, text));
                    OnQQMessageReceived?.Invoke(text, userId.ToString(), nickname, isGroup, groupId);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[OneBot] 解析消息失败: {0}".Translate(ex.Message));
            }
        }

        public async Task SendMessageAsync(string text, string targetId, bool isGroup)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return;

            var payload = new
            {
                action = isGroup ? "send_group_msg" : "send_private_msg",
                @params = new
                {
                    group_id = isGroup ? targetId : null,
                    user_id = !isGroup ? targetId : null,
                    message = text
                }
            };

            string json = JsonSerializer.Serialize(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            try
            {
                await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                Logger.Info("[OneBot] 回复消息已发送至 QQ: {0}".Translate(text));
            }
            catch (Exception ex)
            {
                Logger.Error("[OneBot] 发送消息失败: {0}".Translate(ex.Message));
            }
        }
    }
}