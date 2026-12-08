using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LinePutScript.Localization.WPF;
using VPetSimulator.Plugin.AIUltimate.Files;
using VPetSimulator.Plugin.AIUltimate.Tools;

namespace VPetSimulate.Plugin.AIUltimate.Voice
{
    public class STTHelper
    {
        public static STTHelper Instance { get; } = new STTHelper();
        private readonly Dictionary<string, ISTTProvider> _providers = new()
        {
            { "OpenAI Whisper", new OpenAIProvider() },
            { "本地 Whisper 兼容接口", new OpenAIProvider() },
            { "百度短语音", new BaiduProvider() },
            { "腾讯云语音识别", new TencentProvider() },
            { "讯飞语音听写", new XunfeiProvider() }
        };

        private WaveInEvent _waveIn;
        private MemoryStream _audioStream;
        private WaveFileWriter _waveWriter;
        private byte[] _recordedAudioBytes;

        private System.Timers.Timer _maxRecordTimer;
        private DateTime _lastVoiceTime;

        public bool IsRecording { get; private set; } = false;
        public event Action<string> OnTranscriptionReceived;
        public event Action<string> OnError;

        private ProviderSettings _currentSettings;

        private STTHelper() { }

        public void ToggleRecording(ProviderSettings settings)
        {
            if (IsRecording) StopRecordingAndRecognize();
            else if (settings != null && !string.IsNullOrWhiteSpace(settings.ProviderType))
            {
                _currentSettings = settings;
                StartRecording();
            }
            else
            {
                OnError?.Invoke("未配置 STT 服务商".Translate());
            }
        }

        private volatile bool _isStopping = false;
        private TaskCompletionSource<bool> _stopTcs;

        private void StartRecording()
        {
            try
            {
                IsRecording = true;
                _isStopping = false;
                _audioStream = new MemoryStream();
                _waveIn = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1) };
                _waveWriter = new WaveFileWriter(_audioStream, _waveIn.WaveFormat);

                _lastVoiceTime = DateTime.Now;
                _stopTcs = new TaskCompletionSource<bool>();

                int logCounter = 0;
                _waveIn.DataAvailable += (s, e) =>
                {
                    _waveWriter?.Write(e.Buffer, 0, e.BytesRecorded);

                    short[] audioSamples = new short[e.BytesRecorded / 2];
                    Buffer.BlockCopy(e.Buffer, 0, audioSamples, 0, e.BytesRecorded);
                    short maxVolume = 0;
                    for (int i = 0; i < audioSamples.Length; i++)
                    {
                        short abs = Math.Abs(audioSamples[i]);
                        if (abs > maxVolume) maxVolume = abs;
                    }

                    int threshold = _currentSettings?.SilenceThreshold ?? 300;
                    double timeout = _currentSettings?.SilenceTimeoutSec ?? 1.5;

                    if (++logCounter >= 10)
                    {
                        Logger.Info("[STT VAD] 当前音量: {0}, 阈值: {1}".Translate(maxVolume, threshold));
                        logCounter = 0;
                    }

                    if (maxVolume > threshold)
                    {
                        _lastVoiceTime = DateTime.Now;
                    }
                    else
                    {
                        if (!_isStopping && (DateTime.Now - _lastVoiceTime).TotalSeconds > timeout)
                        {
                            _isStopping = true;
                            Logger.Info("[STT] 检测到静音 {0} 秒，自动停止录音 (当前音量: {1}, 阈值: {2})".Translate(timeout, maxVolume, threshold));
                            _ = Task.Run(() => StopRecordingAndRecognize());
                        }
                    }
                };

                _waveIn.RecordingStopped += (s, e) =>
                {
                    if (_audioStream != null) _recordedAudioBytes = _audioStream.ToArray();
                    _waveWriter?.Dispose(); _waveWriter = null;
                    _waveIn?.Dispose(); _waveIn = null;
                    _stopTcs?.TrySetResult(true);
                };

                _waveIn.StartRecording();

                _maxRecordTimer = new System.Timers.Timer(15000);
                _maxRecordTimer.Elapsed += (s, e) =>
                {
                    _maxRecordTimer.Stop();
                    if (!_isStopping)
                    {
                        _isStopping = true;
                        Logger.Info("[STT] 达到最大录音时长 15 秒，强制停止".Translate());
                        _ = Task.Run(() => StopRecordingAndRecognize());
                    }
                };
                _maxRecordTimer.Start();
            }
            catch (Exception ex)
            {
                IsRecording = false;
                OnError?.Invoke("录音启动失败：{0}".Translate(ex.Message));
            }
        }

        private async void StopRecordingAndRecognize()
        {
            if (!IsRecording && !_isStopping) return;

            IsRecording = false;
            _maxRecordTimer?.Stop();

            try
            {
                _waveIn?.StopRecording();
                if (_stopTcs != null) await _stopTcs.Task;

                if (_recordedAudioBytes == null || _recordedAudioBytes.Length == 0)
                {
                    Logger.Warn("[STT] 录音数据为空".Translate());
                    OnTranscriptionReceived?.Invoke("");
                    return;
                }

                if (_recordedAudioBytes.Length > 5 * 1024 * 1024)
                {
                    Logger.Warn("[STT] 音频数据过大 ({0} 字节)，已截断至最后 5MB".Translate(_recordedAudioBytes.Length));
                    int startOffset = _recordedAudioBytes.Length - 5 * 1024 * 1024;
                    byte[] truncated = new byte[5 * 1024 * 1024];
                    Array.Copy(_recordedAudioBytes, startOffset, truncated, 0, truncated.Length);
                    _recordedAudioBytes = truncated;
                }

                Logger.Info("[STT] 录音结束，数据大小: {0} 字节，准备发送识别...".Translate(_recordedAudioBytes.Length));
                using var sttStream = new MemoryStream(_recordedAudioBytes);
                if (_providers.TryGetValue(_currentSettings.ProviderType, out var provider))
                {
                    string result = await provider.RecognizeAsync(sttStream, _currentSettings);
                    OnTranscriptionReceived?.Invoke(result ?? "");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[STT] 识别异常: {0}".Translate(ex.Message), ex);
                OnError?.Invoke("识别失败：{0}".Translate(ex.Message));
            }
            finally
            {
                _recordedAudioBytes = null;
                _audioStream?.Dispose();
                _audioStream = null;
                _isStopping = false;
            }
        }
        public event Action<int> OnVolumeChanged;
        private WaveInEvent _previewWaveIn;

        public void StartVolumePreview()
        {
            if (_previewWaveIn != null || IsRecording) return;

            try
            {
                _previewWaveIn = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1) };
                _previewWaveIn.DataAvailable += (s, e) =>
                {
                    short[] audioSamples = new short[e.BytesRecorded / 2];
                    Buffer.BlockCopy(e.Buffer, 0, audioSamples, 0, e.BytesRecorded);
                    short maxVolume = 0;
                    for (int i = 0; i < audioSamples.Length; i++)
                    {
                        short abs = Math.Abs(audioSamples[i]);
                        if (abs > maxVolume) maxVolume = abs;
                    }

                    OnVolumeChanged?.Invoke(maxVolume);
                };
                _previewWaveIn.StartRecording();
            }
            catch (Exception ex)
            {
                Logger.Error("[STT] 开启音量预览失败: {0}".Translate(ex.Message));
            }
        }

        public void StopVolumePreview()
        {
            if (_previewWaveIn != null)
            {
                _previewWaveIn.StopRecording();
                _previewWaveIn.Dispose();
                _previewWaveIn = null;
            }
        }

    }
    public interface ISTTProvider
    {

        Task<string> RecognizeAsync(Stream audioStream, ProviderSettings settings);
    }
    public class OpenAIProvider : ISTTProvider
    {
        public async Task<string> RecognizeAsync(Stream audioStream, ProviderSettings settings)
        {
            string endpoint = string.IsNullOrWhiteSpace(settings.Endpoint)
                ? "https://api.openai.com/v1/audio/transcriptions" : settings.Endpoint;

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            if (!string.IsNullOrEmpty(settings.ApiKey))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

            using var content = new MultipartFormDataContent();
            var audioContent = new StreamContent(audioStream);
            audioContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");

            content.Add(audioContent, "file", "audio.wav");
            content.Add(new StringContent("whisper-1"), "model");
            content.Add(new StringContent("zh"), "language");

            var response = await client.PostAsync(endpoint, content);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception("OpenAI识别失败 ({0}): {1}".Translate(response.StatusCode, json));

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("text", out var textElem))
                return textElem.GetString()?.Trim();

            return string.Empty;
        }
    }
    public class BaiduProvider : ISTTProvider
    {
        public async Task<string> RecognizeAsync(Stream audioStream, ProviderSettings settings)
        {
            if (string.IsNullOrEmpty(settings.ApiKey) || string.IsNullOrEmpty(settings.Secret))
                throw new Exception("百度语音识别缺少必要的 AK 或 SK，请在设置中填写完整。".Translate());

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

            string tokenUrl = $"https://aip.baidubce.com/oauth/2.0/token?grant_type=client_credentials&client_id={settings.ApiKey}&client_secret={settings.Secret}";
            var tokenRes = await client.PostAsync(tokenUrl, null);
            var tokenJson = await tokenRes.Content.ReadAsStringAsync();
            using var tokenDoc = JsonDocument.Parse(tokenJson);
            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var tokenElem))
                throw new Exception("百度 AccessToken 获取失败，请检查 AK/SK".Translate());

            string accessToken = tokenElem.GetString();

            using var ms = new MemoryStream();
            await audioStream.CopyToAsync(ms);
            var audioBytes = ms.ToArray();

            string sttUrl = string.IsNullOrWhiteSpace(settings.Endpoint)
            ? $"https://vop.baidu.com/server_api?dev_pid=1537&cuid=VPetUser&token={accessToken}"
            : $"{settings.Endpoint.TrimEnd('/')}?dev_pid=1537&cuid=VPetUser&token={accessToken}";
            var requestBody = new { format = "wav", rate = 16000, channel = 1, cuid = "VPet", speech = Convert.ToBase64String(audioBytes), len = audioBytes.Length };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            var response = await client.PostAsync(sttUrl, content);
            string json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("result", out var resultArray) && resultArray.GetArrayLength() > 0)
                return resultArray[0].GetString()?.Trim();

            throw new Exception("百度识别失败: {0}".Translate(json));
        }
    }

    public class TencentProvider : ISTTProvider
    {
        public async Task<string> RecognizeAsync(Stream audioStream, ProviderSettings settings)
        {
            if (string.IsNullOrEmpty(settings.AppId) || string.IsNullOrEmpty(settings.Secret))
                throw new Exception("腾讯云缺少 SecretId (填在AppId) 或 SecretKey (填在Secret)。".Translate());

            using var ms = new MemoryStream();
            await audioStream.CopyToAsync(ms);
            string base64Audio = Convert.ToBase64String(ms.ToArray());

            string host = string.IsNullOrWhiteSpace(settings.Endpoint)
            ? "asr.tencentcloudapi.com"
            : new Uri(settings.Endpoint).Host;

        using var client = new HttpClient();
        string postUrl = string.IsNullOrWhiteSpace(settings.Endpoint) ? $"https://{host}" : settings.Endpoint;
        var request = new HttpRequestMessage(HttpMethod.Post, postUrl);
            string service = "asr";
            string action = "SentenceRecognition";
            string version = "2019-06-14";
            string region = "ap-shanghai";
            string algorithm = "TC3-HMAC-SHA256";
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long date = timestamp / 86400 * 86400;

            var reqBody = new
            {
                EngSerViceType = "16k_zh",
                SourceType = 1,
                VoiceFormat = "wav",
                Data = base64Audio,
                DataLen = ms.Length
            };
            string payload = JsonSerializer.Serialize(reqBody);

            string hashedRequestPayload = HashSHA256(payload);
            string canonicalRequest = $"POST\n/\n\ncontent-type:application/json; charset=utf-8\nhost:{host}\n\ncontent-type;host\n{hashedRequestPayload}";
            string stringToSign = $"{algorithm}\n{timestamp}\n{date}/{service}/tc3_request\n{HashSHA256(canonicalRequest)}";

            byte[] secretDate = HMACSHA256(Encoding.UTF8.GetBytes($"TC3{settings.Secret}"), date.ToString());
            byte[] secretService = HMACSHA256(secretDate, service);
            byte[] secretSigning = HMACSHA256(secretService, "tc3_request");

            string signature = BitConverter.ToString(HMACSHA256(secretSigning, stringToSign)).Replace("-", "").ToLower();

            string authorization = $"{algorithm} Credential={settings.AppId}/{date}/{service}/tc3_request, SignedHeaders=content-type;host, Signature={signature}";

            request.Headers.Add("Authorization", authorization);
            request.Headers.Add("X-TC-Action", action);
            request.Headers.Add("X-TC-Version", version);
            request.Headers.Add("X-TC-Timestamp", timestamp.ToString());
            request.Headers.Add("X-TC-Region", region);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            var response = await client.SendAsync(request);
            string json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Response", out var res))
            {
                if (res.TryGetProperty("Result", out var resultElem))
                    return resultElem.GetString()?.Trim();

                if (res.TryGetProperty("Error", out var errorElem))
                    throw new Exception("腾讯云报错: {0}".Translate(errorElem.GetProperty("Message").GetString()));
            }
            return string.Empty;
        }

        private string HashSHA256(string message)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(message))).Replace("-", "").ToLower();
        }

        private byte[] HMACSHA256(byte[] key, string message)
        {
            using var hmac = new System.Security.Cryptography.HMACSHA256(key);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
        }
    }

    public class XunfeiProvider : ISTTProvider
    {
        public async Task<string> RecognizeAsync(Stream audioStream, ProviderSettings settings)
        {
            if (string.IsNullOrEmpty(settings.AppId) || string.IsNullOrEmpty(settings.ApiKey) || string.IsNullOrEmpty(settings.Secret))
                throw new Exception("讯飞语音缺少 APPID、APIKey 或 APISecret，请检查配置。".Translate());

            string host = "iat-api.xfyun.cn";
            string path = "/v2/iat";

            if (!string.IsNullOrWhiteSpace(settings.Endpoint))
            {
                string urlToParse = settings.Endpoint.Trim();

                if (!urlToParse.Contains("://"))
                {
                    urlToParse = "wss://" + urlToParse;
                }

                if (Uri.TryCreate(urlToParse, UriKind.Absolute, out var uri))
                {
                    host = uri.Host;
                    path = string.IsNullOrEmpty(uri.AbsolutePath) || uri.AbsolutePath == "/"
                        ? "/v2/iat"
                        : uri.AbsolutePath;
                }
            }

            string authUrl = GetAuthUrl(host, path, settings.ApiKey, settings.Secret);

            using var ws = new System.Net.WebSockets.ClientWebSocket();
            await ws.ConnectAsync(new Uri(authUrl), System.Threading.CancellationToken.None);

            byte[] audioBytes = new byte[audioStream.Length];
            await audioStream.ReadAsync(audioBytes, 0, audioBytes.Length);

            var startMsg = new
            {
                common = new { app_id = settings.AppId },
                business = new { language = "zh_cn", domain = "iat", accent = "mandarin", vad_eos = 5000 },
                data = new { status = 0, format = "audio/L16;rate=16000", encoding = "raw", audio = Convert.ToBase64String(audioBytes) }
            };
            await SendMessageAsync(ws, JsonSerializer.Serialize(startMsg));

            var endMsg = new { data = new { status = 2 } };
            await SendMessageAsync(ws, JsonSerializer.Serialize(endMsg));

            var resultSb = new StringBuilder();
            var buffer = new byte[1024 * 4];
            while (ws.State == System.Net.WebSockets.WebSocketState.Open)
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), System.Threading.CancellationToken.None);
                if (result.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) break;

                string json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("data", out var dataElem))
                {

                    if (dataElem.TryGetProperty("result", out var resElem) &&
                        resElem.TryGetProperty("ws", out var wsElem))
                    {
                        foreach (var w in wsElem.EnumerateArray())
                        {
                            if (w.TryGetProperty("cw", out var cwElem) && cwElem.GetArrayLength() > 0)
                            {
                                resultSb.Append(cwElem[0].GetProperty("w").GetString());
                            }
                        }
                    }

                    if (dataElem.TryGetProperty("status", out var statusElem) && statusElem.GetInt32() == 2)
                    {
                        break;
                    }
                }
            }

            return resultSb.ToString().Trim();
        }

        private string GetAuthUrl(string host, string path, string apiKey, string apiSecret)
        {

            string date = DateTime.UtcNow.ToString("r");

            string signatureOrigin = $"host: {host}\ndate: {date}\nGET {path} HTTP/1.1";

            using var hmac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(apiSecret));
            string signature = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(signatureOrigin)));

            string authorizationOrigin = $"api_key=\"{apiKey}\", algorithm=\"hmac-sha256\", headers=\"host date request-line\", signature=\"{signature}\"";
            string authorization = Convert.ToBase64String(Encoding.UTF8.GetBytes(authorizationOrigin));

            string encodedDate = Uri.EscapeDataString(date);

            return $"wss://{host}{path}?authorization={authorization}&date={encodedDate}&host={host}";
        }

        private async Task SendMessageAsync(System.Net.WebSockets.ClientWebSocket ws, string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            await ws.SendAsync(new ArraySegment<byte>(bytes), System.Net.WebSockets.WebSocketMessageType.Text, true, System.Threading.CancellationToken.None);
        }
    }
}