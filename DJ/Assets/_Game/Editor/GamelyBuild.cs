using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DeckRogue.EditorTools
{
    public static class GamelyBuild
    {
        [MenuItem("DECK ROGUE/Build/PlayGamely Web")]
        public static void Build()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
            string output = Path.Combine(root, "Build", "DECK-ROGUE-PlayGamely");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.WebGL,
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                extraScriptingDefines = new[] { "PLAYGAMELY" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("PlayGamely WebGL build failed.");

            string index = Path.Combine(output, "index.html");
            string html = File.ReadAllText(index);
            if (!html.Contains("<head>")) throw new BuildFailedException("Missing WebGL template head.");
            File.WriteAllText(index, html.Replace("<head>", "<head>\n    <script src=\"/sdk/v1.js\"></script>"));
            foreach (string asset in new[] { "cover", "icon" })
                File.Copy(Path.Combine(root, "Itch", "catalog-" + asset + ".png"), Path.Combine(output, asset + ".png"), true);
        }
    }
}
