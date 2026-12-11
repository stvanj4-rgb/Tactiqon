#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Tactiqon.Editor
{
    /// <summary>
    /// Applies project-level editor defaults so the developer does not need
    /// to change the Input Handling setting manually.
    /// </summary>
    [InitializeOnLoad]
    internal static class TactiqonEditorSetup
    {
        static TactiqonEditorSetup()
        {
            EditorApplication.delayCall += ConfigureInputBackend;
        }

        private static void ConfigureInputBackend()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            var requiredBackend = PlayerSettings.ActiveInputHandler.InputSystemPackage;
            if (PlayerSettings.activeInputHandler == requiredBackend)
                return;

            PlayerSettings.activeInputHandler = requiredBackend;
            Debug.Log("[Tactiqon] Input System enabled. Unity may need to restart the editor to apply the change.");
        }
    }
}
#endif
