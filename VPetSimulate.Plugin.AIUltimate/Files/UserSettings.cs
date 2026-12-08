using GLAIStudio.AINetSupportCSS;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Speech.Synthesis.TtsEngine;

namespace VPetSimulator.Plugin.AIUltimate.Files
{

    public class UserSettings
    {
        public UserSettings()
        {
            AISettings = new AISettings();

            TTSSettings = new TTSSettings();

            WatchFuncSetting = new WatchFuncSetting();
            CallPetSetting = new CallPetSetting();
            sTTSetting = new STTSetting();

            PersonalitySettings = new PersonalitySettings();
            BridgeSettings = new BridgeSettings();
            this.PluginAttributeSettings = new PluginAttributeSettings();
        }

        public UserSettings(InfoModel master, InfoModel pet) : this()
        {
            MasterInfo = master;
            PetInfo = pet;
        }

        public InfoModel MasterInfo { set; get; } = new InfoModel();
        public InfoModel PetInfo { set; get; } = new InfoModel();

        public WorldModel WorldModel { set; get; } = new WorldModel(new List<SingleMemory>());
        public bool IsEnableDIYSystemMessage { get; set; } = false;
        public string DIYSystemMessage { get; set; } = string.Empty;
        public bool EnableViolateContent { get; set; } = false;

        public AISettings AISettings { set; get; }
        public string UserImagePath { get; internal set; }
        public string AssistantImagePath { get; internal set; }

        public bool GiveStateToAI { get; set; } = true;
        public bool IsEmphasizeLimit { get; set; } = true;

        public bool IsActiveTalk { get; set; } = false;
        public int IntervalActive { get; set; } = 200000;

        public int CacheFileNum { set; get; } = 3;

        public STTSetting sTTSetting { set; get; }
        public CallPetSetting CallPetSetting { set; get; }

        public bool IsCheckModel { set; get; }
        public TTSSettings TTSSettings { set; get; }

        public WatchFuncSetting WatchFuncSetting { set; get; }

        public PluginAttributeSettings PluginAttributeSettings { set; get; }

        public PersonalitySettings PersonalitySettings { get; set; }
        public BridgeSettings BridgeSettings { get; set; }
        public bool IsRndActiveInterval { get; internal set; }
    }

    public class PersonalitySettings
    {
        public bool IsMemorySummarizeEnabled { get; set; } = false;
        public int MemorySummarizeInterval { get; set; } = 86400000;
        public bool IsInsideJokeEnabled { get; set; } = false;
        public bool IsValueEvaluationEnabled { get; set; } = false;
        public bool IsAdvancedStateEnabled { get; set; } = false;

        public bool IsBiologicalActionEnabled { get; set; } = false;
    }

    public class BridgeSettings
    {
        public bool IsQQBridgeEnabled { get; set; } = false;
        public string WebSocketUrl { get; set; } = "ws://127.0.0.1:3001";
        public string AccessToken { get; set; } = "";
        public string BotQQ { get; set; } = "";
        public string MasterQQ { get; set; } = "";
        public bool EnablePrivateChat { get; set; } = true;
        public bool EnableGroupChat { get; set; } = false;

        public List<QQUserImpression> UserImpressions { get; set; } = new();

        public List<Message> PrivateChatHistory { get; set; } = new();

        public Dictionary<string, List<Message>> GroupChatHistory { get; set; } = new();
    }

    public class QQUserImpression
    {
        public string QQ { get; set; }
        public string Nickname { get; set; }
        public string Impression { get; set; }
    }

    public class TTSSettings
    {
        public bool IsOn { set; get; }
        public double Speed { set; get; }
        public double Volume { get; set; }
        public double Pitch { get; set; }
        public int Rate { set; get; }
        public bool AutoPlay { set; get; }
        public bool EnableBreak { set; get; }
        public string VoiceName { get; set; }
        public bool IsWaitLoad { get; internal set; }
        public bool IsAutoSend { get; internal set; }
    }

    public class InfoModel
    {
        public string Name { set; get; } = string.Empty;
        public string ImportantDay { set; get; } = string.Empty;
        public string NickName { set; get; } = string.Empty;
        public string Looks { set; get; } = string.Empty;
        public string SpeakStyle { set; get; } = string.Empty;
        public string Hobby { set; get; } = string.Empty;
        public string Personality { set; get; } = string.Empty;
        public string Else { set; get; } = string.Empty;
    }

    public class AISettings
    {
        public bool IsShowThinkContent { get; set; } = false;
        public ObservableCollection<Model> ModelsAdded { get; set; } = new();

        public List<Message> ArchivedMessages { get; set; } = new();
        public Model CurrentModel { get; set; }
        public bool IsRndModel { get; set; } = false;
        public OpenAIMessage Messages { get; set; } = new OpenAIMessage();

        public string ImportantMemories { get; set; } = string.Empty;

        public string InsideJokes { get; set; } = string.Empty;

        public List<SingleMemory> memories { set; get; } = new List<SingleMemory>();

        public int LastSummarizedIndex { get; set; } = 0;
    }

    public class STTSetting
    {
        public int CurrentProviderIndex { set; get; } = 0;
        public Dictionary<int, ProviderSettings> ProvidersSettings { set; get; } = new Dictionary<int, ProviderSettings>()
        {
            {0, new ProviderSettings() { ProviderType = "OpenAI Whisper" } }
        };
        public bool IsAutoSend { get; set; } = false;
        public uint HotkeyModifiers { get; set; } = 0x0002 | 0x0004;
        public uint HotkeyKey { get; set; } = 0x56;

    }

    public class ProviderSettings
    {

        public string ProviderType { get; set; } = "OpenAI Whisper";

        public string ApiKey { get; set; } = "";
        public string Secret { get; set; } = "";
        public string AppId { get; set; } = "";

        public string Endpoint { get; set; } = "";

        public int SilenceThreshold { get; set; } = 300;
        public double SilenceTimeoutSec { get; set; } = 1.5;
    }

    public class CallPetSetting
    {
        public bool IsCallPet { set; get; } = false;
        public int RequestModeIndex { set; get; } = 1;
        public string CallPetNames { set; get; } = "";
        public string RequestContent { set; get; } = "";
    }

    public class WatchFuncSetting
    {
        public bool IsOn { set; get; } = false;
        public Model Watcher { set; get; }
        public Dictionary<string, string> ProcessMappings { get; set; } = new Dictionary<string, string>();
    }

    public class PluginAttributeSettings
    {
        public bool IsOn { set; get; } = false;
        public bool IsOnLibido { set; get; } = true;
        public int Enjoyment { set; get; } = 50;
        public int Libido { set; get; } = 0;
        public int Anger { set; get; } = 0;
        public int Sleepiness { set; get; } = 0;
        public int AutonomyBalanceState { set; get; } = 50;
    }
}