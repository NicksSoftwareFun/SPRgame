using SPR.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SPR.EditorTools
{
    static class RangeDayMenu
    {
        [MenuItem("SPR/Add Range Day To Open Scene")]
        static void AddRangeDay()
        {
            if (Object.FindFirstObjectByType<RangeDayBootstrap>() != null)
            {
                EditorUtility.DisplayDialog("Range Day", "This scene already has a Range Day object. Press Play.", "OK");
                return;
            }
            var go = new GameObject("SPR Range Day");
            go.AddComponent<RangeDayBootstrap>();
            Undo.RegisterCreatedObjectUndo(go, "Add Range Day");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[SPR] Range Day added. Save the scene, then press Play. The range is built when play starts.");
        }
    }
}
