using DeckRogue.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    /// <summary>
    /// Next Play Mode replaces the editor playtest and opens the booth.
    /// The wipe runs inside Play Mode so a quit-save cannot put the old night back.
    /// The player-build save is a different document and is left alone.
    /// </summary>
    [InitializeOnLoad]
    public static class FreshPlayMenu
    {
        private const string BoothScene = "Assets/_Game/Scenes/AudioSpike.unity";
        private const string RestoreStartKey = "DeckRogue.RestorePlayModeStartScene";
        private const string PreviousStartKey = "DeckRogue.PrevPlayModeStartScene";
        private const string PendingFreshKey = "DeckRogue.PendingFreshPlay";

        static FreshPlayMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("DECK ROGUE/Play from scratch")]
        private static void PlayFromScratch()
        {
            bool ok = EditorUtility.DisplayDialog(
                "Play from scratch",
                "Стереть сохранение редактора и открыть первую ночь с уроком у пульта?\n\n"
                + "Старый профиль копируется в deck_rogue_save_v1.backup.json. "
                + "Сохранение собранной игры не трогаем.",
                "С нуля",
                "Отмена");
            if (!ok)
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorPrefs.SetBool(PendingFreshKey, true);
                EditorApplication.isPlaying = false;
                return;
            }

            BeginFreshPlay();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode
                && EditorPrefs.GetBool(PendingFreshKey, false))
            {
                EditorPrefs.SetBool(PendingFreshKey, false);
                EditorApplication.delayCall += BeginFreshPlay;
                return;
            }

            RestorePlayModeStartScene(state);
        }

        private static void BeginFreshPlay()
        {
            SceneAsset booth = AssetDatabase.LoadAssetAtPath<SceneAsset>(BoothScene);
            if (booth == null)
            {
                Debug.LogError("[DECK ROGUE] Could not open " + BoothScene);
                return;
            }

            LocalSaveStore.RequestEditorFreshPlay();
            RememberPlayModeStartScene();
            EditorSceneManager.playModeStartScene = booth;
            Debug.Log("[DECK ROGUE] Next play replaces the editor profile and opens the first night.");
            EditorApplication.isPlaying = true;
        }

        private static void RememberPlayModeStartScene()
        {
            SceneAsset previous = EditorSceneManager.playModeStartScene;
            string path = previous == null ? "" : AssetDatabase.GetAssetPath(previous);
            EditorPrefs.SetString(PreviousStartKey, path ?? "");
            EditorPrefs.SetBool(RestoreStartKey, true);
        }

        private static void RestorePlayModeStartScene(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode)
                return;
            if (!EditorPrefs.GetBool(RestoreStartKey, false))
                return;

            EditorPrefs.SetBool(RestoreStartKey, false);
            string path = EditorPrefs.GetString(PreviousStartKey, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }
    }
}
