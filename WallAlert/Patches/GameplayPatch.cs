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
        private static bool _inCrouchCoverage;
        private static float _lastFullLaneWallBeat;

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

            if (WallAnalyzer.IsWideCrouchWall(obstacleData))
            {
                if (obstacleData.beat <= _lastFullLaneWallBeat + WallAnalyzer.CrouchWallCoverageToleranceBeats)
                {
                    return;
                }

                _lastFullLaneWallBeat = obstacleData.beat;
                _inCrouchCoverage = false;
                ShowAlert();
                return;
            }

            var hasFullCoverage = WallAnalyzer.ApplyLaneCoverage(CrouchWallLaneEnds, obstacleData);
            if (!hasFullCoverage)
            {
                _inCrouchCoverage = false;
                return;
            }

            if (_inCrouchCoverage)
            {
                return;
            }

            _inCrouchCoverage = true;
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

            _inCrouchCoverage = false;
            _lastFullLaneWallBeat = float.MinValue;
        }
    }
}
