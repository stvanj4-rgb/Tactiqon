#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Tactiqon.Editor
{
    /// <summary>
    /// Editor helpers for checking the Tactiqon input setup.
    /// Input handling is intentionally not changed through PlayerSettings API:
    /// Unity 6.7 moved these settings into Build Profiles and the old API is
    /// not available in all supported editor configurations.
    /// </summary>
    internal static class TactiqonEditorSetup
    {
        [MenuItem("Tactiqon/Check Input System Setup")]
        private static void CheckInputSystemSetup()
        {
            var inputSystemType = System.Type.GetType(
                "UnityEngine.InputSystem.InputSystem, Unity.InputSystem");

            if (inputSystemType == null)
            {
                Debug.LogError(
                    "[Tactiqon] Input System package is not available. " +
                    "Check Packages/manifest.json and wait for Package Manager to finish resolving packages.");
                return;
            }

            Debug.Log(
                "[Tactiqon] Input System package is available. " +
                "If the project still uses the legacy backend, open Edit > Project Settings > Player > Other Settings > Configuration " +
                "and set Active Input Handling to Input System Package (New) or Both.");
        }
    }
}
#endif
