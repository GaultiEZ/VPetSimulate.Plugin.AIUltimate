using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using LinePutScript.Localization.WPF;
using NAudio.Wave;
using VPetSimulator.Plugin.AIUltimate.Tools;

namespace VPetSimulator.Plugin.AIUltimate.Voice
{

    public class Voice
    {
        public string ShortName { get; set; }
        public string DisplayName { get; set; }
        public string Locale { get; set; }
        public string Gender { get; set; }
    }

    public static class TtsEnvironment
    {
        public static bool IsInitialized { get; private set; } = false;
        public static bool IsChecking { get; private set; } = false;

        private static readonly object _checkLock = new object();

        public static async Task EnsureReadyAsync()
        {
            if (IsInitialized || IsChecking) return;

            lock (_checkLock)
            {
                if (IsInitialized || IsChecking) return;
                IsChecking = true;
            }

            await Task.Run(() =>
            {
                try
                {
                    Logger.Info("[TTS] 开始检测 Python 及 edge-tts 环境...".Translate());
                    if (!CheckPython())
                    {
                        ShowMsg("未能检测到 Python 环境！\n\n因为微软升级了接口，我们需要借助 Python 进行语音合成。\n\n请前往 python.org 下载并安装，安装时务必勾选 'Add Python to PATH'。\n\n本次语音播放将被跳过。".Translate(), "TTS 环境缺失".Translate(), MessageBoxImage.Error);
                        return;
                    }

                    if (!CheckEdgeTts())
                    {
                        Logger.Info("[TTS] 未检测到 edge-tts 库，正在尝试通过清华源自动安装...".Translate());
                        ShowMsg("检测到缺少语音合成组件，正在后台自动下载安装，请稍候...\n(这可能需要 1-2 分钟)".Translate(), "TTS 初始化".Translate(), MessageBoxImage.Information);
                        if (!InstallEdgeTts())
                        {
                            ShowMsg("edge-tts 库自动安装失败。\n\n请手动打开 cmd，运行：pip install edge-tts".Translate(), "TTS 安装失败".Translate(), MessageBoxImage.Error);
                            return;
                        }
                    }

                    IsInitialized = true;
                    Logger.Info("[TTS] Python 运行环境与 edge-tts 库检查通过！".Translate());
                }
                catch (Exception ex)
                {
                    Logger.Error("[TTS] 环境检测发生异常: {0}".Translate(ex.Message));
                }
                finally
                {
                    lock (_checkLock) { IsChecking = false; }
                }
            });
        }

        private static bool CheckPython()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "python", Arguments = "--version", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi);
                p.WaitForExit(3000);
                return p.ExitCode == 0;
            }
            catch { return false; }
        }

        private static bool CheckEdgeTts()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "python", Arguments = "-c \"import edge_tts\"", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi);
                p.WaitForExit(3000);
                return p.ExitCode == 0;
            }
            catch { return false; }
        }

        private static bool InstallEdgeTts()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "python", Arguments = "-m pip install edge-tts -i https://pypi.tuna.tsinghua.edu.cn/simple", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi);
                p.WaitForExit(180000);
                return p.ExitCode == 0;
            }
            catch { return false; }
        }

        private static void ShowMsg(string message, string title, MessageBoxImage icon)
        {
            Application.Current?.Dispatcher.Invoke(() => MessageBox.Show(message, title, MessageBoxButton.OK, icon));
        }
    }

    public static class EdgeTtsHelper
    {
        private static readonly Channel<string> _speechQueue = Channel.CreateUnbounded<string>();
        private static bool _isProcessing = false;
        private static readonly object _lockObj = new object();

        public static string DefaultVoiceName { get; set; } = "zh-CN-XiaoxiaoNeural";
        public static int Rate { get; set; } = 0;
        public static int Volume { get; set; } = 0;
        public static int Pitch { get; set; } = 0;
        public static bool IsPlayStart { get; private set; } = false;
        public static event Action OnPlayStarted;
        public static event Action OnPlayStopped;

        public static async Task SpeakAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            await TtsEnvironment.EnsureReadyAsync();
            if (!TtsEnvironment.IsInitialized) return;

            await _speechQueue.Writer.WriteAsync(text);
            lock (_lockObj)
            {
                if (!_isProcessing)
                {
                    _isProcessing = true;

                    _ = Task.Run(ProcessQueueAsync);
                }
            }
        }

        private static async Task ProcessQueueAsync()
        {
            try
            {
                await foreach (var text in _speechQueue.Reader.ReadAllAsync())
                {
                    string tempFile = Path.Combine(Path.GetTempPath(), $"tts_{Guid.NewGuid():N}.mp3");
                    try
                    {
                        string rateStr = Rate >= 0 ? $"+{Rate}%" : $"{Rate}%";
                        string volumeStr = Volume >= 0 ? $"+{Volume}%" : $"{Volume}%";
                        string pitchStr = Pitch >= 0 ? $"+{Pitch}Hz" : $"{Pitch}Hz";
                        string safeText = text.Replace("\"", "\\\"");

                        string arguments = $"-m edge_tts --text \"{safeText}\" --write-media \"{tempFile}\" --voice \"{DefaultVoiceName}\" --rate=\"{rateStr}\" --volume=\"{volumeStr}\" --pitch=\"{pitchStr}\"";

                        var psi = new ProcessStartInfo
                        {
                            FileName = "python",
                            Arguments = arguments,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };

                        Logger.Info("[TTS] 正在生成音频...".Translate());
                        using var p = Process.Start(psi);

                        using var cts = new CancellationTokenSource(20000);
                        try
                        {
                            await p.WaitForExitAsync(cts.Token);
                        }
                        catch (OperationCanceledException)
                        {
                            Logger.Warn("[TTS] 生成超时，正在强制结束 Python 进程。".Translate());
                            try { p.Kill(); } catch { }
                            continue;
                        }

                        if (!File.Exists(tempFile) || new FileInfo(tempFile).Length == 0)
                        {

                            string error = await p.StandardError.ReadToEndAsync();
                            Logger.Error("[TTS] 生成失败。Python: {0}".Translate(error));
                            continue;
                        }

                        Logger.Info("[TTS] 音频生成成功，开始播放。".Translate());

                        IsPlayStart = true;
                        OnPlayStarted?.Invoke();

                        using var reader = new Mp3FileReader(tempFile);
                        using var waveOut = new WaveOutEvent();
                        var tcs = new TaskCompletionSource<bool>();
                        waveOut.PlaybackStopped += (s, e) => tcs.TrySetResult(true);

                        waveOut.Init(reader);
                        waveOut.Play();
                        await tcs.Task;
                        IsPlayStart = false;
                        OnPlayStopped?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Logger.Error("[TTS] 播放异常: {0}".Translate(ex.Message));
                    }
                    finally
                    {
                        if (File.Exists(tempFile))
                        {
                            try { File.Delete(tempFile); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("[TTS] 队列异常: {0}".Translate(ex.Message));
            }
            finally
            {
                lock (_lockObj) { _isProcessing = false; }
            }
        }

        public static Task<List<Voice>> GetAvailableVoicesAsync()
        {
            return Task.FromResult(new List<Voice>
            {
                new Voice { ShortName = "zh-CN-XiaoxiaoNeural", DisplayName = "晓晓 (女)".Translate(), Locale = "zh-CN", Gender = "Female" },
                new Voice { ShortName = "zh-CN-YunxiNeural", DisplayName = "云希 (男)".Translate(), Locale = "zh-CN", Gender = "Male" },
                new Voice { ShortName = "zh-CN-YunyangNeural", DisplayName = "云扬 (男)".Translate(), Locale = "zh-CN", Gender = "Male" },
                new Voice { ShortName = "zh-CN-XiaoyiNeural", DisplayName = "晓伊 (女)".Translate(), Locale = "zh-CN", Gender = "Female" },
                new Voice { ShortName = "en-US-AriaNeural", DisplayName = "Aria (女)".Translate(), Locale = "en-US", Gender = "Female" },
                new Voice { ShortName = "en-US-GuyNeural", DisplayName = "Guy (男)".Translate(), Locale = "en-US", Gender = "Male" }
            });
        }

        public class WakeWordDetector : IDisposable
        {
            private System.Speech.Recognition.SpeechRecognitionEngine _recognizer;
            private readonly string[] _wakeWords;

            public event Action<string> OnWakeWordDetected;

            public WakeWordDetector(IEnumerable<string> wakeWords)
            {
                _wakeWords = new List<string>(wakeWords).ToArray();
            }

            public void Start()
            {
                var installedRecognizers = System.Speech.Recognition.SpeechRecognitionEngine.InstalledRecognizers();
                if (installedRecognizers == null || installedRecognizers.Count == 0)
                {
                    Logger.Error("[WakeWord] 未检测到系统语音识别引擎。".Translate());
                    return;
                }

                var currentCulture = System.Globalization.CultureInfo.CurrentUICulture;
                var recognizerInfo = installedRecognizers.FirstOrDefault(r => r.Culture.Equals(currentCulture))
                                  ?? installedRecognizers.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == currentCulture.TwoLetterISOLanguageName)
                                  ?? installedRecognizers[0];

                _recognizer = new System.Speech.Recognition.SpeechRecognitionEngine(recognizerInfo);
                var choices = new System.Speech.Recognition.Choices(_wakeWords);
                var builder = new System.Speech.Recognition.GrammarBuilder(choices);
                var grammar = new System.Speech.Recognition.Grammar(builder);

                _recognizer.LoadGrammar(grammar);
                _recognizer.SetInputToDefaultAudioDevice();

                _recognizer.SpeechRecognized += (s, e) =>
                {
                    if (e.Result.Confidence >= 0.7) OnWakeWordDetected?.Invoke(e.Result.Text);
                };
                _recognizer.RecognizeAsync(System.Speech.Recognition.RecognizeMode.Multiple);
            }

            public void Stop()
            {
                _recognizer?.RecognizeAsyncCancel();
                _recognizer?.Dispose();
                _recognizer = null;
            }

            public void Dispose() => Stop();
        }
    }
}