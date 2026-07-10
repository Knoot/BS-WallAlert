using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WallAlert.Services
{
    internal static class WallAnalyzer
    {
        public const float CrouchWallCoverageToleranceBeats = 0.12f;

        public static bool IsCrouchWall(ObstacleData obstacle)
        {
            return obstacle != null
                && obstacle.lineLayer != NoteLineLayer.Base
                && obstacle.width > 0
                && obstacle.height > 0;
        }

        public static WallAnalysis AnalyzeCrouchWalls(string beatmapJson, float beatsPerMinute)
        {
            if (string.IsNullOrWhiteSpace(beatmapJson))
            {
                return WallAnalysis.Empty;
            }

            var root = JObject.Parse(beatmapJson);
            var beatmapFormatVersion = ReadBeatmapFormatVersion(root);
            var parts = ReadCrouchWallParts(root);
            if (parts.Count == 0)
            {
                return new WallAnalysis(beatmapFormatVersion, Enumerable.Empty<string>());
            }

            var wideWallBeats = new List<float>();
            var compositeParts = new List<CrouchWallPart>();
            foreach (var part in parts)
            {
                if (IsWideCrouchWall(part))
                {
                    wideWallBeats.Add(part.StartBeat);
                }
                else
                {
                    compositeParts.Add(part);
                }
            }

            var crouchWallBeats = FindWideWallGroups(wideWallBeats)
                .Concat(FindCrouchWallGroups(compositeParts))
                .OrderBy(beat => beat);

            return new WallAnalysis(beatmapFormatVersion, crouchWallBeats.Select(beat => FormatBeatTime(beat, beatsPerMinute)));
        }

        private static List<CrouchWallPart> ReadCrouchWallParts(JObject root)
        {
            var obstacles = root["_obstacles"] ?? root["obstacles"];
            if (obstacles == null)
            {
                return new List<CrouchWallPart>();
            }

            var parts = new List<CrouchWallPart>();
            var obstacleData = root["obstaclesData"] as JArray;
            foreach (var obstacle in obstacles)
            {
                if (obstacleData != null)
                {
                    var index = obstacle["i"]?.Value<int?>() ?? -1;
                    if (index < 0 || index >= obstacleData.Count)
                    {
                        continue;
                    }

                    var data = obstacleData[index];
                    if (IsV3OrV4CrouchWall(data))
                    {
                        parts.Add(ReadV4CrouchWallPart(obstacle, data));
                    }
                }
                else if (IsCrouchWall(obstacle))
                {
                    parts.Add(ReadCrouchWallPart(obstacle));
                }
            }

            return parts;
        }

        private static string ReadBeatmapFormatVersion(JObject root)
        {
            var version = root["_version"]?.Value<string>() ?? root["version"]?.Value<string>();
            if (string.IsNullOrWhiteSpace(version))
            {
                return "-";
            }

            var major = version.Trim().Split('.')[0];
            return int.TryParse(major, out _) ? $"v{major}" : version;
        }

        private static bool IsCrouchWall(JToken obstacle)
        {
            if (obstacle["_type"] != null)
            {
                return IsV2CrouchWall(obstacle);
            }

            return IsV3OrV4CrouchWall(obstacle);
        }

        private static bool IsV2CrouchWall(JToken obstacle)
        {
            const int topObstacleType = 1;
            var type = obstacle["_type"]?.Value<int?>() ?? 0;
            var width = obstacle["_width"]?.Value<int?>() ?? 1;

            return type == topObstacleType && width > 0;
        }

        private static bool IsV3OrV4CrouchWall(JToken obstacle)
        {
            var layer = obstacle["y"]?.Value<int?>() ?? 0;
            var width = obstacle["w"]?.Value<int?>() ?? 1;
            var height = obstacle["h"]?.Value<int?>() ?? 0;
            if (width <= 0)
            {
                width = 1;
            }

            if (height <= 0)
            {
                height = layer == 1 ? 3 : 5;
            }

            return layer > 0 && width > 0 && height > 0;
        }

        private static CrouchWallPart ReadCrouchWallPart(JToken obstacle)
        {
            var beat = ReadFloat(obstacle, "_time", "b");
            var duration = ReadFloat(obstacle, "_duration", "d");
            var lineIndex = obstacle["_lineIndex"]?.Value<int?>() ?? obstacle["x"]?.Value<int?>() ?? 0;
            var width = obstacle["_width"]?.Value<int?>() ?? obstacle["w"]?.Value<int?>() ?? 1;
            var layer = obstacle["_type"] != null
                ? 1
                : obstacle["y"]?.Value<int?>() ?? 0;
            return new CrouchWallPart(beat, beat + Math.Max(0f, duration), lineIndex, width, layer);
        }

        private static CrouchWallPart ReadV4CrouchWallPart(JToken obstacle, JToken data)
        {
            var beat = ReadFloat(obstacle, "_time", "b");
            var duration = data["d"]?.Value<float?>() ?? 0f;
            var lineIndex = data["x"]?.Value<int?>() ?? 0;
            var width = data["w"]?.Value<int?>() ?? 1;
            var layer = data["y"]?.Value<int?>() ?? 0;
            return new CrouchWallPart(beat, beat + Math.Max(0f, duration), lineIndex, width, layer);
        }

        private static float ReadFloat(JToken token, string v2Name, string v3Name)
        {
            return token[v2Name]?.Value<float?>() ?? token[v3Name]?.Value<float?>() ?? 0f;
        }

        private static IEnumerable<float> FindCrouchWallGroups(IEnumerable<CrouchWallPart> parts)
        {
            var laneEnds = new float[4];
            var inCrouchCoverage = false;
            var groupStartBeat = 0f;

            foreach (var part in parts.OrderBy(s => s.StartBeat))
            {
                if (!inCrouchCoverage && !HasAnyLaneCoverage(laneEnds, part.StartBeat))
                {
                    groupStartBeat = part.StartBeat;
                }

                ApplyLaneCoverage(laneEnds, part);
                var hasFullCoverage = HasFullLaneCoverage(laneEnds, part.StartBeat);

                if (hasFullCoverage && !inCrouchCoverage)
                {
                    yield return groupStartBeat;
                }

                inCrouchCoverage = hasFullCoverage;
            }
        }

        private static IEnumerable<float> FindWideWallGroups(IEnumerable<float> startBeats)
        {
            var previousBeat = float.MinValue;

            foreach (var startBeat in startBeats.OrderBy(beat => beat))
            {
                if (startBeat > previousBeat + CrouchWallCoverageToleranceBeats)
                {
                    yield return startBeat;
                }

                previousBeat = startBeat;
            }
        }

        public static bool ApplyLaneCoverage(float[] laneEnds, ObstacleData obstacle)
        {
            if (!IsCrouchWall(obstacle))
            {
                return false;
            }

            ApplyLaneCoverage(laneEnds, new CrouchWallPart(
                obstacle.beat,
                Math.Max(obstacle.endBeat, obstacle.beat + obstacle.duration),
                obstacle.lineIndex,
                obstacle.width,
                1));

            return HasFullLaneCoverage(laneEnds, obstacle.beat);
        }

        public static bool IsWideCrouchWall(ObstacleData obstacle)
        {
            return IsCrouchWall(obstacle) && obstacle.width >= 3;
        }

        private static void ApplyLaneCoverage(float[] laneEnds, CrouchWallPart part)
        {
            var startLane = Math.Max(0, part.LineIndex);
            var endLane = Math.Min(4, part.LineIndex + Math.Max(1, part.Width));
            var endBeat = part.EndBeat + CrouchWallCoverageToleranceBeats;

            for (var lane = startLane; lane < endLane; lane++)
            {
                laneEnds[lane] = Math.Max(laneEnds[lane], endBeat);
            }
        }

        private static bool HasFullLaneCoverage(float[] laneEnds, float beat)
        {
            return laneEnds.All(endBeat => endBeat >= beat);
        }

        private static bool HasAnyLaneCoverage(float[] laneEnds, float beat)
        {
            return laneEnds.Any(endBeat => endBeat >= beat);
        }

        private static bool IsWideCrouchWall(CrouchWallPart part)
        {
            return part.Layer > 0 && part.Width >= 3;
        }

        private static string FormatBeatTime(float beat, float beatsPerMinute)
        {
            if (beatsPerMinute <= 0f)
            {
                beatsPerMinute = 120f;
            }

            var time = TimeSpan.FromSeconds(Math.Max(0f, beat) * 60f / beatsPerMinute);
            return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }
    }

    internal struct CrouchWallPart
    {
        public CrouchWallPart(float startBeat, float endBeat, int lineIndex, int width, int layer)
        {
            StartBeat = startBeat;
            EndBeat = Math.Max(startBeat, endBeat);
            LineIndex = lineIndex;
            Width = width;
            Layer = layer;
        }

        public float StartBeat { get; }

        public float EndBeat { get; }

        public int LineIndex { get; }

        public int Width { get; }

        public int Layer { get; }
    }

    internal sealed class WallAnalysis
    {
        public static readonly WallAnalysis Empty = new WallAnalysis("-", Enumerable.Empty<string>());

        public WallAnalysis(string beatmapFormatVersion, IEnumerable<string> timecodes)
        {
            BeatmapFormatVersion = beatmapFormatVersion;
            Timecodes = timecodes.ToArray();
        }

        public string BeatmapFormatVersion { get; }

        public string[] Timecodes { get; }

        public int SquatCount => Timecodes.Length;
    }
}
