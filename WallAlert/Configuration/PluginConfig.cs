using BeatSaberMarkupLanguage.Attributes;
using IPA.Config.Stores;
using System.ComponentModel;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo(GeneratedStore.AssemblyVisibilityTarget)]

namespace WallAlert.Configuration
{
    internal class PluginConfig : INotifyPropertyChanged
    {
        private bool _enabled = true;
        private float _warningLeadTime = 2.0f;

        [UIValue("enabled")]
        public virtual bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Enabled)));
            }
        }

        [UIValue("warning-lead-time")]
        public virtual float WarningLeadTime
        {
            get => _warningLeadTime;
            set
            {
                _warningLeadTime = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WarningLeadTime)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public virtual void RaisePropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public virtual void OnReload()
        {
        }

        public virtual void Changed()
        {
        }

        public virtual void CopyFrom(PluginConfig other)
        {
            Enabled = other.Enabled;
            WarningLeadTime = other.WarningLeadTime;
        }
    }
}
