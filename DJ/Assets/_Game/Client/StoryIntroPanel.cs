using DeckRogue.Core;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using UnityEngine;

namespace DeckRogue.Client
{
    /// <summary>
    /// Launch intro: reads <see cref="CampaignStory.IntroPages"/> with typewriter before the menu unlocks.
    /// Shown on the first application launch. Later launches leave the menu alone.
    /// </summary>
    public static class StoryIntroPanel
    {
        private static bool _shownThisSession;

        /// <summary>
        /// Shows the campaign intro the first time the menu opens.
        /// Returns true if a panel was opened (caller should defer other overlays).
        /// </summary>
        public static bool TryShow(Transform menuRoot, System.Action onFinished)
        {
            if (menuRoot == null)
                return false;
            if (_shownThisSession)
                return false;
            if (menuRoot.Find("StoryBeatPanel") != null)
                return true;

            SaveGameDocument document = CurrentDocument();
            if (document != null && document.Settings != null && document.Settings.CampaignIntroSeen)
                return false;

            _shownThisSession = true;
            new StoryBeatPanel(
                menuRoot,
                CampaignStory.IntroPages,
                () => FinishIntro(onFinished),
                Locale.Pick("CAMPAIGN INTRO", "ЗАВЯЗКА"));
            return true;
        }

        /// <summary>Test / debug: allow intro again this session.</summary>
        public static void ResetSessionFlag()
        {
            _shownThisSession = false;
        }

        private static void FinishIntro(System.Action onFinished)
        {
            GameSaveService save = GameSaveService.Ensure();
            SaveGameDocument document = save != null ? save.Document : null;
            if (document != null && document.Settings != null)
            {
                document.Settings.CampaignIntroSeen = true;
                save.Flush(SaveFlushTrigger.SettingsChanged);
            }

            if (onFinished != null)
                onFinished();
        }

        /// <summary>Live save, or null when the service has no document yet.</summary>
        private static SaveGameDocument CurrentDocument()
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save == null)
                return null;
            return save.Document;
        }
    }
}
