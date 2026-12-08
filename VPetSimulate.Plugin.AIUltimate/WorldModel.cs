using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using VPetSimulator.Plugin.AIUltimate.Tools;
using Timer = System.Timers.Timer;

namespace VPetSimulator.Plugin.AIUltimate
{
    public class WorldModel
    {
        public void ApplyNewRef(WorldModel wm)
        {
            for (int i = 0; i < Count; i++)
            {
                _list[i] = wm[i];
            }
        }

        public List<PluginAttribute> Attributes { get; set; } = new();

        public List<SingleMemory> MemoryList { get; set; } = new();

        [JsonIgnore]
        Timer Timer { get; set; } = new Timer() { Interval = 3000 };

        [JsonIgnore]
        Timer TimerMemoies { get; set; } = new Timer() { Interval = 1800000 };

        [JsonIgnore]
        private List<PluginAttribute> _list;

        [JsonIgnore] public PluginAttribute Valence = new PluginAttribute("Valence", isbipolar: true);

        [JsonIgnore] public PluginAttribute Sentimentality = new PluginAttribute("Sentimentality", step: 0.05, isbipolar: false,isincrement:true);

        [JsonIgnore] public PluginAttribute Security = new PluginAttribute("Security", step:0 ,isbipolar: true);

        [JsonIgnore] public PluginAttribute Energy = new PluginAttribute("Energy", isbipolar: true);

        [JsonIgnore] public PluginAttribute Anger = new PluginAttribute("Anger",isbipolar: false);

        [JsonIgnore] public PluginAttribute Fear = new PluginAttribute("Fear", isbipolar: false);

        [JsonIgnore] public PluginAttribute Shyness = new PluginAttribute("Shyness", isbipolar: false);

        [JsonIgnore] public PluginAttribute Attachment = new PluginAttribute("Attachment",isbipolar: false);

        [JsonIgnore] public PluginAttribute Interest = new PluginAttribute("Interest", isbipolar: false);

        [JsonIgnore] public PluginAttribute Expressiveness = new PluginAttribute("Expressiveness", step: 0.1, isbipolar: true, isincrement: true);

        [JsonIgnore] public PluginAttribute Overload = new PluginAttribute("Overload", isbipolar: false);
        public bool IsChaos { get; set; } = false;

        public WorldModel()
        {
            InitAttributeList();
        }

        public WorldModel(List<SingleMemory> memorylist)
        {
            MemoryList = memorylist ?? new List<SingleMemory>();
            InitAttributeList();
        }

        private void InitAttributeList()
        {
            _list = new List<PluginAttribute>()
            {
                Valence, Sentimentality, Security, Energy,
                Anger, Fear, Shyness, Attachment, Interest, Expressiveness,
                 Overload
            };
        }

        public void SyncFromAttributes()
        {
            foreach (var attr in Attributes)
            {
                var target = _list.FirstOrDefault(a => a.Name == attr.Name);
                if (target != null)
                {
                    target.Value = attr.Value;
                }
            }

            Attributes.Clear();
        }

        public void SyncToAttributes()
        {
            Attributes.Clear();
            Attributes.AddRange(_list);
        }

        public IReadOnlyCollection<PluginAttribute> AllAttributes
        {
            get
            {
                if (_list == null || _list.Count == 0 || _list[0] != Valence)
                {
                    InitAttributeList();
                }
                return _list.AsReadOnly();
            }
        }

        public int Count => _list.Count;
        public PluginAttribute this[int index] => _list[index];
        public IEnumerator<PluginAttribute> GetEnumerator() => _list.GetEnumerator();

        public void StartTimer()
        {
            Timer.Elapsed += Timer_Elapsed;
            Timer.Start();

            TimerMemoies.Elapsed += TimerMemoies_Elapsed;
            TimerMemoies.Start();
        }

        private void TimerMemoies_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            lock (MemoryList)
            {
                foreach (var item in MemoryList)
                {
                    item.Decay();
                }

                int removedCount = MemoryList.RemoveAll(m => m.Level >= 4);

            }
        }

        private void Timer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            foreach (var item in _list)
            {
                item.AutoUpdate();
            }

            CheckChaosState();

            Logger.Info($"[Logger] StateUpdate elapsed! WorldModel now: {string.Join(", ", _list.Select(a => $"{a.Name}:{a.Value}"))}");
        }

        private void CheckChaosState()
        {
            if (Security.Value < -60 && Sentimentality.Value > 80 && Overload.Value > 70)
                IsChaos = true;
            else if (Overload.Value > 95)
                IsChaos = true;
            else if (Overload.Value < 20)
                IsChaos = false;
        }
    }

    public class PluginAttribute
    {
        private readonly object _lock = new object();
        private double _value;
        public string Name { set; get; }
        public double Value
        {
            get { lock (_lock) return _value; }
            set { lock (_lock) { _value = Math.Clamp(value, MinValue, MaxValue); } }
        }
        public int MaxValue { set; get; }
        public int MinValue { set; get; }
        public double Step { set; get; }
        public bool IsBipolar { set; get; }

        public bool IsIncrement { set; get; }

        public PluginAttribute(string name, int value = 0, double step = 1, bool isbipolar = true, bool isincrement = false)
        {
            Name = name; Step = step; Value = value; IsBipolar = isbipolar;IsIncrement = isincrement;

            if (IsBipolar)
            {
                MinValue = -100;
                MaxValue = 100;
            }
            else
            {
                MinValue = 0;
                MaxValue = 100;
            }
        }

        public void AutoUpdate()
        {
            double randomFactor = 1.0 + (Random.Shared.NextDouble() * 0.3);
            double actualStep = Step * randomFactor;
            if (IsIncrement)
            {
                Value += Step;
            }
            else
            {
                if (MinValue == 0)
                {
                    if (Value > 0) Value -= actualStep;
                    if (Value < 0) Value = MinValue;
                }
                else
                {
                    if (Value > 0) Value -= actualStep;
                    if (Value < 0) Value += actualStep;
                }
            }

        }
        public void Change(double newvalue) => Value = newvalue;
    }

    public class SingleMemory
    {
        public string MemoryContent { get; set; } = string.Empty;
        public double Score { get; set; } = 100;
        public int MentionCount { get; set; } = 0;
        public bool IsImp { get; set; } = false;

        public string EmotionTag { get; set; } = "Neutral";
        public bool IsFlashbulb { get; set; } = false;
        public bool IsTraumatic { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [JsonIgnore]
        public int Level
        {
            get
            {
                if (IsImp) return 0;
                if (Score > 70) return 1;
                if (Score > 30) return 2;
                if (Score > 0) return 3;
                return 4;
            }
        }

        public SingleMemory(string content, bool isImp = false)
        {
            MemoryContent = content;
            IsImp = isImp;
        }
        public SingleMemory() { }
        public void Mention()
        {
            MentionCount++;
            Score = Math.Min(100, Score + 10);

            if (MentionCount >= 50 && Score >= 70 && !IsImp)
            {
                IsImp = true;
            }
        }

        public void Decay()
        {
            if (IsImp) return;

            if (IsFlashbulb)
            {
                Score = Math.Max(0, Score - 1);
            }
            else
            {
                Score = Math.Max(0, Score - 5);
            }
        }
    }

}
