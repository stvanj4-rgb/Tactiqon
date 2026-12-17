using System;
using System.Collections.Generic;
using UnityEngine;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Persistent presentation preferences for the mobile runtime UI.</summary>
    internal static class TactiqonUiPreferences
    {
        private const string AnimatedPitchKey = "tactiqon.ui.animated_match_pitch";
        private const string PitchCameraKey = "tactiqon.ui.match_pitch_camera";

        public static bool ShowAnimatedMatchPitch
        {
            get => PlayerPrefs.GetInt(AnimatedPitchKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(AnimatedPitchKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static MatchPitchCameraMode DefaultMatchPitchCameraMode
        {
            get
            {
                int saved = PlayerPrefs.GetInt(PitchCameraKey, (int)MatchPitchCameraMode.FullPitch);
                if (!Enum.IsDefined(typeof(MatchPitchCameraMode), saved))
                    return MatchPitchCameraMode.FullPitch;
                return (MatchPitchCameraMode)saved;
            }
            set
            {
                if (!Enum.IsDefined(typeof(MatchPitchCameraMode), value))
                    value = MatchPitchCameraMode.FullPitch;
                PlayerPrefs.SetInt(PitchCameraKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static int DefaultMatchPitchCameraIndex =>
            (int)DefaultMatchPitchCameraMode;

        public static IReadOnlyList<string> MatchPitchCameraLabels { get; } =
            new[] { "Celé hřiště", "Sledovat míč", "Taktický pohled" };
    }
}
