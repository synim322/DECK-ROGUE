using System;
using System.IO;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using UnityEngine;

namespace DeckRogue.Client
{
    /// <summary>
    /// Unity IO adapter for <see cref="SaveGameDocument"/> (client half of DJ-116).
    ///
    /// Persist choice (Win + Web):
    /// Primary write is a JSON file under <see cref="Application.persistentDataPath"/>.
    /// The editor and tests use <see cref="SaveSchema.DocumentKey"/>. A player build uses
    /// <see cref="SaveSchema.PlayerDocumentKey"/>, so it does not load an editor playtest.
    /// If file IO throws (sandbox, disk full, first-run race), the same payload is stored
    /// as a PlayerPrefs string under that same key. Load tries the file first, then PlayerPrefs.
    /// Domain stays engine-free; this class owns all serialization.
    /// </summary>
    public static class LocalSaveStore
    {
        private static string FilePath =>
            Path.Combine(Application.persistentDataPath, StorageKey() + ".json");

        /// <summary>Editor keeps the playtest key. A player build uses its own document.</summary>
        private static string StorageKey()
        {
#if UNITY_EDITOR
            return SaveSchema.DocumentKey;
#else
            return SaveSchema.PlayerDocumentKey;
#endif
        }

#if UNITY_EDITOR
        private const string FreshFlagName = "deck_rogue_fresh_play.flag";

        private static string FreshFlagPath =>
            Path.Combine(Application.persistentDataPath, FreshFlagName);

        private static string BackupPath =>
            Path.Combine(Application.persistentDataPath, SaveSchema.DocumentKey + ".backup.json");

        /// <summary>
        /// Asks the next editor <see cref="Load"/> to replace the playtest with a new profile.
        /// The flag is consumed in Play Mode, after a quit-save of the night that was open.
        /// The player-build document is a different file and is left alone.
        /// </summary>
        public static void RequestEditorFreshPlay()
        {
            string dir = Application.persistentDataPath;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(FreshFlagPath, "1");
        }

        private static bool ConsumeFreshPlayRequest()
        {
            if (!File.Exists(FreshFlagPath))
                return false;

            try
            {
                File.Delete(FreshFlagPath);
            }
            catch (Exception)
            {
                return false;
            }

            return true;
        }

        private static void BackupEditorFile()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, SaveSchema.DocumentKey + ".json");
                if (!File.Exists(path))
                    return;
                File.Copy(path, BackupPath, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LocalSaveStore] Could not back up playtest: " + ex.Message);
            }
        }
#endif

        public static SaveGameDocument Load()
        {
#if UNITY_EDITOR
            if (ConsumeFreshPlayRequest())
            {
                BackupEditorFile();
                SaveGameDocument fresh = SaveGameDocument.CreateDefault();
                Save(fresh, SaveFlushTrigger.SettingsChanged);
                SaveProgressGate.ApplyBoot(fresh, false);
                return fresh;
            }
#endif
            string json = TryReadFile();
            if (string.IsNullOrEmpty(json))
                json = PlayerPrefs.GetString(StorageKey(), string.Empty);

            SaveGameDocument document;
            if (string.IsNullOrEmpty(json))
            {
                document = SaveGameDocument.Migrate(null);
            }
            else
            {
                try
                {
                    SaveGameDto dto = JsonUtility.FromJson<SaveGameDto>(json);
                    document = SaveGameDocument.Migrate(FromDto(dto));
                }
                catch (Exception)
                {
                    document = SaveGameDocument.Migrate(null);
                }
            }

            SaveProgressGate.ApplyBoot(document, !Application.isEditor);
            return document;
        }

        public static void Save(SaveGameDocument document, SaveFlushTrigger trigger)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            document.Settings?.Normalize();
            document.SchemaVersion = SaveSchema.CurrentVersion;
            string json = JsonUtility.ToJson(ToDto(document), false);
            bool wroteFile = TryWriteFile(json);
            PlayerPrefs.SetString(StorageKey(), json);
            PlayerPrefs.Save();
            if (!wroteFile)
                Debug.LogWarning(
                    "[LocalSaveStore] File write failed; persisted via PlayerPrefs ("
                    + trigger + ").");
        }

        private static string TryReadFile()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path))
                    return null;
                return File.ReadAllText(path);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool TryWriteFile(string json)
        {
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, json);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static SaveGameDto ToDto(SaveGameDocument doc)
        {
            SettingsData s = doc.Settings ?? SettingsData.CreateDefault();
            return new SaveGameDto
            {
                schemaVersion = doc.SchemaVersion,
                settings = new SettingsDto
                {
                    language = s.Language ?? SettingsData.DefaultLanguage,
                    musicVolume = s.MusicVolume,
                    sfxVolume = s.SfxVolume,
                    uiScale = s.UiScale,
                    reducedFlashing = s.ReducedFlashing,
                    tutorialCompleted = s.TutorialCompleted,
                    boothCoachCompleted = s.BoothCoachCompleted,
                    filterCoachCompleted = s.FilterCoachCompleted,
                    stemsCoachCompleted = s.StemsCoachCompleted,
                    loopCoachCompleted = s.LoopCoachCompleted,
                    cueCoachCompleted = s.CueCoachCompleted,
                    hardCutCoachCompleted = s.HardCutCoachCompleted,
                    hubCoachCompleted = s.HubCoachCompleted,
                    campaignIntroSeen = s.CampaignIntroSeen,
                    fullscreen = s.Fullscreen,
                    screenWidth = s.ScreenWidth,
                    screenHeight = s.ScreenHeight
                },
                unlockedTrackIds = ToArray(doc.UnlockedTrackIds),
                unlockedGearIds = ToArray(doc.UnlockedGearIds),
                unlockedClubIds = ToArray(doc.UnlockedClubIds),
                bestReputation = doc.BestReputation,
                metaCoins = doc.MetaCoins,
                ownedDeckIds = ToArray(doc.OwnedDeckIds),
                equippedDeckId = doc.EquippedDeckId ?? "",
                ownedItemIds = ToArray(doc.OwnedItemIds),
                hubDay = doc.HubDay,
                hubUnlocked = doc.HubUnlocked,
                walkUsedThisDay = doc.WalkUsedThisDay,
                walkLevel = doc.WalkLevel,
                settledRunId = doc.SettledRunId ?? "",
                claimedGigKeys = ToArray(doc.ClaimedGigKeys),
                playerSaved = doc.PlayerSaved,
                checkpoint = ToCheckpointDto(doc.Checkpoint)
            };
        }

        private static SaveGameDocument FromDto(SaveGameDto dto)
        {
            if (dto == null)
                return null;

            var doc = new SaveGameDocument
            {
                // On-disk version. Load migrates only after FromDto returns.
                SchemaVersion = dto.schemaVersion,
                BestReputation = dto.bestReputation,
                UnlockedTrackIds = new System.Collections.Generic.List<string>(),
                UnlockedGearIds = new System.Collections.Generic.List<string>(),
                UnlockedClubIds = new System.Collections.Generic.List<string>(),
                Checkpoint = FromCheckpointDto(dto.checkpoint),
                MetaCoins = dto.metaCoins < 0 ? 0 : dto.metaCoins,
                OwnedDeckIds = new System.Collections.Generic.List<string>(),
                EquippedDeckId = dto.equippedDeckId ?? "",
                OwnedItemIds = new System.Collections.Generic.List<string>(),
                HubDay = dto.hubDay < 0 ? 0 : dto.hubDay,
                // On-disk flag, before Migrate. A missing field stays false; Migrate
                // still opens the door when coins, a gig key, or HubDay > 0 are already there.
                // Decks stay on OwnedDeckIds — UnlockedGearIds is reserved and stays empty.
                HubUnlocked = dto.hubUnlocked,
                WalkUsedThisDay = dto.walkUsedThisDay,
                WalkLevel = dto.walkLevel <= 0 ? 1 : dto.walkLevel,
                SettledRunId = dto.settledRunId ?? "",
                ClaimedGigKeys = new System.Collections.Generic.List<string>(),
                PlayerSaved = dto.playerSaved
            };

            if (dto.settings != null)
            {
                doc.Settings = new SettingsData
                {
                    Language = dto.settings.language,
                    MusicVolume = dto.settings.musicVolume,
                    SfxVolume = dto.settings.sfxVolume,
                    UiScale = dto.settings.uiScale,
                    ReducedFlashing = dto.settings.reducedFlashing,
                    TutorialCompleted = dto.settings.tutorialCompleted,
                    BoothCoachCompleted = dto.settings.boothCoachCompleted,
                    FilterCoachCompleted = dto.settings.filterCoachCompleted,
                    StemsCoachCompleted = dto.settings.stemsCoachCompleted,
                    LoopCoachCompleted = dto.settings.loopCoachCompleted,
                    CueCoachCompleted = dto.settings.cueCoachCompleted,
                    HardCutCoachCompleted = dto.settings.hardCutCoachCompleted,
                    HubCoachCompleted = dto.settings.hubCoachCompleted,
                    CampaignIntroSeen = dto.settings.campaignIntroSeen,
                    Fullscreen = dto.settings.fullscreen,
                    ScreenWidth = dto.settings.screenWidth,
                    ScreenHeight = dto.settings.screenHeight
                };
            }

            CopyArray(dto.unlockedTrackIds, doc.UnlockedTrackIds);
            CopyArray(dto.unlockedGearIds, doc.UnlockedGearIds);
            CopyArray(dto.unlockedClubIds, doc.UnlockedClubIds);
            CopyArray(dto.ownedDeckIds, doc.OwnedDeckIds);
            CopyArray(dto.ownedItemIds, doc.OwnedItemIds);
            CopyArray(dto.claimedGigKeys, doc.ClaimedGigKeys);
            return doc;
        }

        private static CheckpointDto ToCheckpointDto(RunCheckpoint checkpoint)
        {
            if (checkpoint == null || !checkpoint.Active)
                return null;

            return new CheckpointDto
            {
                active = true,
                seed = checkpoint.Seed,
                clubIndex = checkpoint.ClubIndex,
                phase = (int)checkpoint.Phase,
                outcome = (int)checkpoint.Outcome,
                reasonId = checkpoint.ReasonId ?? "",
                elapsedSeconds = checkpoint.ElapsedSeconds,
                hype = checkpoint.Hype,
                combo = checkpoint.Combo,
                reputation = checkpoint.Reputation,
                crateTrackIds = ToArray(checkpoint.CrateTrackIds),
                offeredTrackIds = ToArray(checkpoint.OfferedTrackIds),
                chosenTrackId = checkpoint.ChosenTrackId ?? "",
                cleanCount = checkpoint.CleanCount,
                dialectCleans = checkpoint.DialectCleans,
                floorHistory = checkpoint.FloorHistory,
                floorCallState = checkpoint.FloorCallState,
                bassConflicts = checkpoint.BassConflicts,
                cleanPrepCount = checkpoint.CleanPrepCount,
                cueReadyHonorCount = checkpoint.CueReadyHonorCount,
                hadDrop = checkpoint.HadDrop,
                hadStale = checkpoint.HadStale,
                signalLockChecked = checkpoint.SignalLockChecked,
                signalLockOk = checkpoint.SignalLockOk,
                deckId = checkpoint.DeckId ?? ""
            };
        }

        private static RunCheckpoint FromCheckpointDto(CheckpointDto dto)
        {
            if (dto == null || !dto.active)
                return RunCheckpoint.CreateEmpty();

            var checkpoint = RunCheckpoint.CreateEmpty();
            checkpoint.Active = true;
            checkpoint.Seed = dto.seed;
            checkpoint.ClubIndex = dto.clubIndex;
            checkpoint.Phase = (RunPhase)dto.phase;
            checkpoint.Outcome = (SetOutcome)dto.outcome;
            checkpoint.ReasonId = dto.reasonId ?? "";
            checkpoint.ElapsedSeconds = dto.elapsedSeconds;
            checkpoint.Hype = dto.hype;
            checkpoint.Combo = dto.combo;
            checkpoint.Reputation = dto.reputation;
            checkpoint.ChosenTrackId = dto.chosenTrackId ?? "";
            checkpoint.CleanCount = dto.cleanCount;
            checkpoint.DialectCleans = dto.dialectCleans;
            checkpoint.FloorHistory = dto.floorHistory;
            checkpoint.FloorCallState = dto.floorCallState;
            checkpoint.BassConflicts = dto.bassConflicts;
            checkpoint.CleanPrepCount = dto.cleanPrepCount;
            checkpoint.CueReadyHonorCount = dto.cueReadyHonorCount;
            checkpoint.HadDrop = dto.hadDrop;
            checkpoint.HadStale = dto.hadStale;
            checkpoint.SignalLockChecked = dto.signalLockChecked;
            checkpoint.SignalLockOk = dto.signalLockOk;
            checkpoint.DeckId = dto.deckId ?? "";
            CopyArray(dto.crateTrackIds, checkpoint.CrateTrackIds);
            CopyArray(dto.offeredTrackIds, checkpoint.OfferedTrackIds);
            return checkpoint;
        }

        private static string[] ToArray(System.Collections.Generic.List<string> list)
        {
            if (list == null || list.Count == 0)
                return Array.Empty<string>();
            return list.ToArray();
        }

        private static void CopyArray(string[] source, System.Collections.Generic.List<string> target)
        {
            target.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Length; i++)
            {
                if (!string.IsNullOrEmpty(source[i]))
                    target.Add(source[i]);
            }
        }

        [Serializable]
        private sealed class SaveGameDto
        {
            public int schemaVersion;
            public SettingsDto settings;
            public string[] unlockedTrackIds;
            public string[] unlockedGearIds;
            public string[] unlockedClubIds;
            public int bestReputation;
            public int metaCoins;
            public string[] ownedDeckIds;
            public string equippedDeckId;
            public string[] ownedItemIds;
            public int hubDay;
            public bool hubUnlocked;
            public bool walkUsedThisDay;
            public int walkLevel;
            public string settledRunId;
            public string[] claimedGigKeys;
            public bool playerSaved;
            public CheckpointDto checkpoint;
        }

        [Serializable]
        private sealed class SettingsDto
        {
            public string language;
            public float musicVolume;
            public float sfxVolume;
            public float uiScale;
            public bool reducedFlashing;
            public bool tutorialCompleted;
            public bool boothCoachCompleted;
            public bool filterCoachCompleted;
            public bool stemsCoachCompleted;
            public bool loopCoachCompleted;
            public bool cueCoachCompleted;
            public bool hardCutCoachCompleted;
            public bool hubCoachCompleted;
            public bool campaignIntroSeen;
            public bool fullscreen;
            public int screenWidth;
            public int screenHeight;
        }

        [Serializable]
        private sealed class CheckpointDto
        {
            public bool active;
            public int seed;
            public int clubIndex;
            public int phase;
            public int outcome;
            public string reasonId;
            public double elapsedSeconds;
            public double hype;
            public int combo;
            public double reputation;
            public string[] crateTrackIds;
            public string[] offeredTrackIds;
            public string chosenTrackId;
            public int cleanCount;
            public int dialectCleans;
            public DeckRogue.Core.Scoring.FloorResponse.History floorHistory;
            public DeckRogue.Core.Run.FloorRequests.State floorCallState;
            public int bassConflicts;
            public int cleanPrepCount;
            public int cueReadyHonorCount;
            public bool hadDrop;
            public bool hadStale;
            public bool signalLockChecked;
            public bool signalLockOk;
            public string deckId;
        }
    }
}
