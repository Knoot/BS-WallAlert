using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Util;
using BeatSaberMarkupLanguage.ViewControllers;
using System;
using System.Collections.Generic;
using WallAlert.Configuration;

namespace WallAlert.UI
{
    internal class WallAlertTabController : NotifiableSingleton<WallAlertTabController>
    {
        private string _beatmapVersionText = "-";
        private string _squatsText = "-";

        [UIValue("config")]
        public object Config => Plugin.Config;

        [UIValue("indicator-style-options")]
        public List<object> IndicatorStyleOptions { get; } = new List<object>
        {
            IndicatorStyle.Text,
            IndicatorStyle.Circle
        };

        [UIValue("beatmap-version-text")]
        public string BeatmapVersionText
        {
            get => _beatmapVersionText;
            private set
            {
                _beatmapVersionText = value;
                NotifyPropertyChanged(nameof(BeatmapVersionText));
            }
        }

        [UIValue("enabled")]
        public bool Enabled
        {
            get => Plugin.Config.Enabled;
            set
            {
                Plugin.Config.Enabled = value;
                Plugin.Config.Changed();
                NotifyPropertyChanged(nameof(Enabled));
            }
        }

        [UIValue("warning-lead-time")]
        public float WarningLeadTime
        {
            get => Plugin.Config.WarningLeadTime;
            set
            {
                Plugin.Config.WarningLeadTime = value;
                Plugin.Config.Changed();
                NotifyPropertyChanged(nameof(WarningLeadTime));
            }
        }

        [UIValue("indicator-style")]
        public IndicatorStyle IndicatorStyle
        {
            get => Plugin.Config.IndicatorStyle;
            set
            {
                Plugin.Config.IndicatorStyle = value;
                Plugin.Config.Changed();
                NotifyPropertyChanged(nameof(IndicatorStyle));
            }
        }

        [UIValue("squats-text")]
        public string SquatsText
        {
            get => _squatsText;
            private set
            {
                _squatsText = value;
                NotifyPropertyChanged(nameof(SquatsText));
            }
        }

        public void SetSquatsLoading()
        {
            BeatmapVersionText = "...";
            SquatsText = "...";
        }

        public void SetSquats(string beatmapVersion, int squats, string[] timecodes)
        {
            BeatmapVersionText = beatmapVersion;
            SquatsText = squats.ToString();
        }

        public void SetSquatsUnavailable()
        {
            BeatmapVersionText = "-";
            SquatsText = "-";
        }

        [UIAction("seconds-formatter")]
        public string SecondsFormatter(float value)
        {
            return $"{Math.Round(value, 1):0.0}s";
        }
    }
}
