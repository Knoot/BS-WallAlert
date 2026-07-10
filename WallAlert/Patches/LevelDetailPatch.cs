using HarmonyLib;
using IPA.Utilities.Async;
using System;
using System.Threading;
using System.Threading.Tasks;
using WallAlert.Services;
using WallAlert.UI;

namespace WallAlert.Patches
{
    [HarmonyPatch(typeof(StandardLevelDetailViewController))]
    internal static class LevelDetailPatch
    {
        private static int _requestVersion;

        [HarmonyPostfix]
        [HarmonyPatch("DidActivate")]
        private static void DidActivatePostfix(StandardLevelDetailViewController __instance)
        {
            __instance.didChangeDifficultyBeatmapEvent -= HandleDidChangeDifficultyBeatmap;
            __instance.didChangeDifficultyBeatmapEvent += HandleDidChangeDifficultyBeatmap;
            UpdateSquats(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch("DidDeactivate")]
        private static void DidDeactivatePostfix(StandardLevelDetailViewController __instance)
        {
            __instance.didChangeDifficultyBeatmapEvent -= HandleDidChangeDifficultyBeatmap;
        }

        [HarmonyPostfix]
        [HarmonyPatch("SetData", typeof(BeatmapLevel), typeof(bool), typeof(string), typeof(BeatmapDifficultyMask), typeof(BeatmapCharacteristicSO[]))]
        private static void SetDataPostfix(StandardLevelDetailViewController __instance)
        {
            UpdateSquats(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch("SetData", typeof(BeatmapLevelPack), typeof(BeatmapLevel), typeof(bool), typeof(bool), typeof(string), typeof(BeatmapDifficultyMask), typeof(BeatmapCharacteristicSO[]))]
        private static void SetDataWithPackPostfix(StandardLevelDetailViewController __instance)
        {
            UpdateSquats(__instance);
        }

        private static void HandleDidChangeDifficultyBeatmap(StandardLevelDetailViewController controller)
        {
            UpdateSquats(controller);
        }

        private static async void UpdateSquats(StandardLevelDetailViewController controller)
        {
            var requestVersion = Interlocked.Increment(ref _requestVersion);
            WallAlertTabController.instance.SetSquatsLoading();

            try
            {
                var beatmapLevel = controller.beatmapLevel;
                var beatmapKey = controller.beatmapKey;

                if (beatmapLevel == null || !beatmapKey.IsValid())
                {
                    SetSquatsUnavailable();
                    return;
                }

                var loader = Traverse.Create(controller).Field("_beatmapLevelsModel").GetValue<BeatmapLevelsModel>();
                if (loader == null)
                {
                    SetSquatsUnavailable();
                    return;
                }

                var levelData = await LoadBeatmapLevelDataAsync(loader, beatmapLevel).ConfigureAwait(false);
                if (requestVersion != _requestVersion)
                {
                    return;
                }

                if (levelData == null || !levelData.ContainsBeatmapData(in beatmapKey))
                {
                    SetSquatsUnavailable();
                    return;
                }

                var beatmapJson = await levelData.GetBeatmapStringAsync(in beatmapKey).ConfigureAwait(false);
                var analysis = WallAnalyzer.AnalyzeCrouchWalls(beatmapJson, beatmapLevel.beatsPerMinute);
                _ = UnityMainThreadTaskScheduler.Factory.StartNew(() => WallAlertTabController.instance.SetSquats(analysis.BeatmapFormatVersion, analysis.SquatCount, analysis.Timecodes));
            }
            catch (Exception ex)
            {
                Plugin.Log?.Debug($"Failed to count crouch walls: {ex}");
                if (requestVersion == _requestVersion)
                {
                    SetSquatsUnavailable();
                }
            }
        }

        private static async Task<IBeatmapLevelData> LoadBeatmapLevelDataAsync(BeatmapLevelsModel model, BeatmapLevel beatmapLevel)
        {
            var result = await model.LoadBeatmapLevelDataAsync(beatmapLevel.levelID, BeatmapLevelDataVersion.Original, CancellationToken.None).ConfigureAwait(false);
            return result.isError ? null : result.beatmapLevelData;
        }

        private static void SetSquatsUnavailable()
        {
            _ = UnityMainThreadTaskScheduler.Factory.StartNew(() => WallAlertTabController.instance.SetSquatsUnavailable());
        }
    }
}
