using System;
using System.IO;
using System.Reflection;
using DeckRogue.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    /// <summary>
    /// Runs when D:/DJ_bro/_shots/capture.flag exists and the editor recompiles.
    /// The open editor is already on this project, so a second Unity instance cannot take the shots.
    /// </summary>
    [InitializeOnLoad]
    public static class ClubShotBatch
    {
        private const string FlagPath = "D:/DJ_bro/_shots/capture.flag";
        private const string DonePath = "D:/DJ_bro/_shots/live/DONE.txt";
        private const string ReturnPath = "D:/DJ_bro/_shots/return.path";
        private const string ShotScene = "Assets/_Game/Scenes/ClubShots.unity";

        private static bool _stopping;
        private static bool _started;

        static ClubShotBatch()
        {
            EditorApplication.update += WatchPlay;
            EditorApplication.delayCall += AfterLoad;
        }

        public static void Capture()
        {
            AfterLoad();
        }

        private static void WatchPlay()
        {
            if (_stopping || !EditorApplication.isPlaying)
                return;
            // DONE.txt stays after a capture. Exit only while return.path says this
            // play session is the shot batch, otherwise every Play press ends at once.
            if (!File.Exists(ReturnPath) || !File.Exists(DonePath))
                return;
            _stopping = true;
            EditorApplication.ExitPlaymode();
        }

        private static void AfterLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(ReturnPath) && File.Exists(DonePath))
            {
                string back = File.ReadAllText(ReturnPath).Trim();
                File.Delete(ReturnPath);
                if (File.Exists(Path.GetFullPath(ShotScene)))
                    AssetDatabase.DeleteAsset(ShotScene);
                if (back.StartsWith("Assets/", StringComparison.Ordinal))
                    EditorSceneManager.OpenScene(back);
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
                return;
            }

            if (_started || !File.Exists(FlagPath))
                return;

            _started = true;
            File.Delete(FlagPath);
            var open = EditorSceneManager.GetActiveScene();
            if (open.isDirty)
            {
                Directory.CreateDirectory("D:/DJ_bro/_shots");
                File.WriteAllText("D:/DJ_bro/_shots/ABORT.txt", "Open scene has unsaved edits: " + open.path);
                Debug.LogError("CLUB_SHOTS_ABORT unsaved scene");
                return;
            }

            string returnTo = string.IsNullOrEmpty(open.path)
                ? "Assets/_Game/Scenes/Boot.unity"
                : open.path;
            Directory.CreateDirectory("D:/DJ_bro/_shots");
            if (File.Exists(DonePath))
                File.Delete(DonePath);
            File.WriteAllText(ReturnPath, returnTo);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TrySetGameView(1920, 1080);
            PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Club shots");

            var camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            Camera cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.102f, 0.094f, 0.188f, 1f);

            var driver = new GameObject("ClubShotDriver");
            driver.AddComponent<ClubShotDriver>();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ShotScene);
            EditorApplication.EnterPlaymode();
        }

        private static void TrySetGameView(int width, int height)
        {
            try
            {
                Type gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
                Type sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
                Type sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
                Type sizeEnum = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
                EditorWindow window = EditorWindow.GetWindow(gameViewType, false, null, false);
                Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object sizes = singleton.GetProperty("instance").GetValue(null);
                object groupType = sizesType
                    .GetProperty("currentGroupType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .GetValue(sizes);
                object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
                object fixedRes = Enum.Parse(sizeEnum, "FixedResolution");
                object size = sizeType
                    .GetConstructor(new[] { sizeEnum, typeof(int), typeof(int), typeof(string) })
                    .Invoke(new object[] { fixedRes, width, height, width + "x" + height });
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                int total = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
                PropertyInfo selected = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (selected != null)
                    selected.SetValue(window, total - 1);
                MethodInfo callback = gameViewType.GetMethod(
                    "SizeSelectionCallback",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (callback != null)
                    callback.Invoke(window, new object[] { total - 1, null });
            }
            catch (Exception error)
            {
                Debug.LogWarning("Club shot game view size was left as-is. " + error.Message);
            }
        }
    }
}
