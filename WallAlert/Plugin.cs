using HarmonyLib;
using IPA;
using IPA.Config;
using IPA.Config.Stores;
using BeatSaberMarkupLanguage.Util;
using System.Reflection;
using WallAlert.Configuration;
using WallAlert.Managers;
using IPALogger = IPA.Logging.Logger;

namespace WallAlert
{
    [Plugin(RuntimeOptions.DynamicInit)]
    public class Plugin
    {
        internal static IPALogger Log { get; private set; }
        internal static PluginConfig Config { get; private set; }

        private Harmony _harmony;

        [Init]
        public void Init(IPALogger logger, Config config)
        {
            Log = logger;
            Config = config.Generated<PluginConfig>();
            MainMenuAwaiter.MainMenuInitializing += MainMenuAwaiter_MainMenuInitializing;
        }

        private void MainMenuAwaiter_MainMenuInitializing()
        {
            UIManager.Init();
        }

        [OnStart]
        public void OnApplicationStart()
        {
            _harmony = new Harmony("arevu.beatsaber.wallalert");
            _harmony.PatchAll(Assembly.GetExecutingAssembly());
        }

        [OnExit]
        public void OnApplicationQuit()
        {
            MainMenuAwaiter.MainMenuInitializing -= MainMenuAwaiter_MainMenuInitializing;
            UIManager.Dispose();
            _harmony?.UnpatchSelf();
        }
    }
}
