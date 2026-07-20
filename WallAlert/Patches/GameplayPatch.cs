using HarmonyLib;
using WallAlert.Configuration;
using WallAlert.Runtime;
using WallAlert.Services;

namespace WallAlert.Patches
{
    [HarmonyPatch(typeof(BeatmapCallbacksController), MethodType.Constructor, typeof(BeatmapCallbacksController.InitData))]
    internal static class GameplayPatch
    {
        private static readonly float[] CrouchWallLaneEnds = new float[4];
        private static float _lastCrouchBeat;

        private static void Postfix(BeatmapCallbacksController __instance)
        {
            if (Plugin.Config == null || !Plugin.Config.Enabled)
            {
                return;
            }

            ResetCrouchWallCoverage();
            __instance.AddBeatmapCallback<ObstacleData>(Plugin.Config.WarningLeadTime, OnObstacle);
        }

        private static void OnObstacle(ObstacleData obstacleData)
        {
            if (!Plugin.Config.Enabled || !WallAnalyzer.IsCrouchWall(obstacleData))
            {
                return;
            }

            if (!WallAnalyzer.ApplyLaneCoverage(CrouchWallLaneEnds, obstacleData))
            {
                return;
            }

            if (!WallAnalyzer.IsUpperCrouchWallPart(obstacleData))
            {
                return;
            }

            if (obstacleData.beat <= _lastCrouchBeat + WallAnalyzer.CrouchWallSequenceToleranceBeats)
            {
                _lastCrouchBeat = obstacleData.beat;
                return;
            }

            _lastCrouchBeat = obstacleData.beat;
            ShowAlert();
        }

        private static void ShowAlert()
        {
            if (Plugin.Config.IndicatorStyle == IndicatorStyle.Circle)
            {
                WallAlertCirclePresenter.Show();
                return;
            }

            WallAlertPresenter.Show();
        }

        private static void ResetCrouchWallCoverage()
        {
            for (var i = 0; i < CrouchWallLaneEnds.Length; i++)
            {
                CrouchWallLaneEnds[i] = 0f;
            }
            _lastCrouchBeat = float.MinValue;
        }
    }
}
