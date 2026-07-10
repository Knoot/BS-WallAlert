using BeatSaberMarkupLanguage.GameplaySetup;
using WallAlert.UI;

namespace WallAlert.Managers
{
    internal static class UIManager
    {
        private const string TabName = "Wall Alert";

        public static void Init()
        {
            GameplaySetup.Instance.AddTab(TabName, "WallAlert.UI.Views.WallAlertTab.bsml", WallAlertTabController.instance);
        }

        public static void Dispose()
        {
            GameplaySetup.Instance?.RemoveTab(TabName);
        }
    }
}
