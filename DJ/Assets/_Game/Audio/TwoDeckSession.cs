using System.Collections.Generic;
using System.Globalization;
using DeckRogue.Client;
using DeckRogue.Core;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Music;
using DeckRogue.Core.Run;
using DeckRogue.Core.Save;
using DeckRogue.Core.Scoring;
using DeckRogue.Core.Time;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace DeckRogue.Audio
{
    /// <summary>
    /// Four-plus Act1 records, crossfader, Bass Kill, and the Act1 night loop.
    /// Play still starts on the next bar. Mixer moves are heard immediately.
    /// Begin, continue, reward, and reset go through Act1RunDirector.
    /// Hall lines use the same snapshot tick, and only while Performing.
    /// </summary>
    public sealed class TwoDeckSession : MonoBehaviour
    {
        private const string HostName = "AudioSpike";
        private static readonly StemId[] Stems = { StemId.Low, StemId.Perc, StemId.Music };
        private RunPhase _lastPhase = (RunPhase)(-1);

        private DspTimeProvider _time;
        private MusicClock _clock;
        private DeckScheduler _scheduler;
        private DeckMixer _mixer;
        private SetJudge _judge;
        private readonly CrowdLadder _crowd = new CrowdLadder();
        private Act1RunDirector _act1;
        private ClubRequestDirector _requests;
        private int _runSeed;
        private RunDeckLock _deckLock;
        private string _envelopeNote = "";
        private int _seedSalt;
        private DeckRack _rack;
        private TrackLibrary _library;
        private readonly HashSet<string> _playable = new HashSet<string>();
        private readonly List<TrackDefinition> _records = new List<TrackDefinition>();
        // One chip stays free for "More" once the night outgrows the strip.
        private static int RecordPageSize => RunCrate.Cap > 1 ? RunCrate.Cap - 1 : 1;
        private int _pageStart;
        private string _recordLabels;
        private IAudioAssetLocator _locator;
        private NativeUnityAudioBackend _backend;
        private BoothHud _hud;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly TrackDefinition[] _prepared = new TrackDefinition[2];
        private bool _cueBSubmitted;
        private readonly PhraseLoadQueue _phraseLoad = new PhraseLoadQueue();
        private string _barCueA;
        private string _barCueB;
        private int _barCueAfterA = int.MinValue;
        private int _barCueAfterB = int.MinValue;
        private bool _roomKnows;
        private readonly DeckPresence _presence = new DeckPresence();
        private DeckId _selected = DeckId.A;
        private DeckId _armed = DeckId.A;
        private bool _consoleChosen;
        private string _line = "";
        private bool _scoreLine;
        private int _hallCue;
        private int _feedbackSerial;
        private BoothReaction _reaction;
        private int _crowdImpulse;
        private int _impulseBeatsLeft;
        private int _impulsePrevBeat = -1;
        private bool _alignJudge;
        private long _commandId;
        private bool _ready;
        private bool _wrappedA, _wrappedB;
        private string _lastScoreKind = "";
        private string _lastCleanTransitionId = "";
        private bool _cleanPrepEligible;
        private bool _wasAudibleA;
        private bool _wasAudibleB;
        private bool _paused;
        private PauseMenuPanel _pauseMenu;
        private StoryBeatPanel _clubStory;
        private int _storyClubIndex = -1;
        private bool _betweenClub;
        private int _doorStoryRead = -1;
        private FirstNightCoach _coach;
        private BoothCoachOverlay _coachUi;
        private CoachLesson _coachLesson;
        private bool _coachGateChecked;
        private bool _coachCratePicked;
        private bool _coachFilterMoved;
        private bool _coachStemsMoved;
        private bool _coachLoopEngaged;
        private bool _coachCueArmed;
        private bool _coachHardCut;
        private bool _coachAck;
        private bool _starterPreloaded;
        private bool _starterCrateFocused;
        private bool _starterQuietLine;
        private bool _starterQuietArmed;
        private bool _coachSaidIn;
        private float _coachListenSeconds;
        private const float CoachListenSeconds = 2f;

        /// <summary>Two bars at 4/4 — hall keeps dancing after a scored action.</summary>
        private const int ImpulseHoldBeats = 8;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterShell()
        {
            GameplayShell.Mount = MountHost;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene()
        {
            MountHost();
        }

        /// <summary>Idempotent AudioSpike host spawn (ShellSceneRouter + first-scene belt).</summary>
        public static void MountHost()
        {
            // Prefer keeping the gameplay host scene named AudioSpike (HostName).
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != HostName && sceneName != ShellScenes.AudioSpike)
                return;
            if (GameObject.Find(HostName) != null)
                return;

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.082f, 0.086f, 0.157f, 1f);
            }

            var host = new GameObject(HostName);
            host.AddComponent<TwoDeckSession>();
        }

        private void Awake()
        {
            _time = new DspTimeProvider();
            _clock = new MusicClock(_time, TrackDefinition.MvpBpm, MusicClock.DefaultSchedulingLeadTime);
            _scheduler = new DeckScheduler(_clock);
            _mixer = new DeckMixer();
            _judge = new SetJudge(_clock);
            GameSaveService save = GameSaveService.Ensure();
            bool resume = save.ConsumePendingResume();
            RunCheckpoint checkpoint = resume && save.Document != null
                ? save.Document.Checkpoint
                : null;
            _runSeed = checkpoint != null && checkpoint.CanResume
                ? checkpoint.Seed
                : FreshSeed();
            _act1 = new Act1RunDirector(_runSeed);
            // Hydrate meta unlocks from SaveGame before the night starts (DJ-116 client half).
            if (save.Document != null)
            {
                _act1.HydrateFrom(save.Document);
                GameSettings.ApplyFrom(save.Document.Settings);
            }

            SaveGameDocument document = save.Document ?? SaveGameDocument.CreateDefault();
            bool restored = checkpoint != null && checkpoint.CanResume && _act1.TryRestore(checkpoint);
            _deckLock = RunDeckLock.ForVisit(document, restored ? checkpoint.DeckId : null);
            BindNightHands();

            if (restored)
            {
                _alignJudge = true;
                string place = checkpoint.PlaceLine();
                SetMessage(string.IsNullOrEmpty(place)
                    ? Locale.Pick("Loaded: ", "Загружено: ") + CampaignCatalog.DisplayName(_act1.CurrentClub.Id) + "."
                    : Locale.Pick("Loaded: ", "Загружено: ") + place + ".");
            }
            else if (resume)
                SetMessage(Locale.Pick("Save not found — starting a new run.", "Сохранение не найдено — новая ночь."));

            _requests = new ClubRequestDirector(_runSeed);
            _rack = new DeckRack();
            _library = BuildPlayableLibrary();
            _locator = new UnityResourceLocator();
            _backend = new NativeUnityAudioBackend();
            _hud = new BoothHud(
                transform,
                () => Engage(DeckId.A),
                () => StopDeck(DeckId.A),
                () => Engage(DeckId.B),
                () => StopDeck(DeckId.B),
                ApplyCrossfader,
                () => ToggleBass(DeckId.A),
                () => ToggleBass(DeckId.B),
                () => Cycle(DeckId.A),
                () => Cycle(DeckId.B),
                OnRunAction,
                OnPickReward,
                LoadCrateSlot,
                amount => SetFilter(DeckId.A, amount),
                amount => SetFilter(DeckId.B, amount),
                amount => SetPerc(DeckId.A, amount),
                amount => SetPerc(DeckId.B, amount),
                amount => SetMusic(DeckId.A, amount),
                amount => SetMusic(DeckId.B, amount),
                () => ToggleLoop(DeckId.A),
                () => ToggleLoop(DeckId.B),
                amount => SetLine(DeckId.A, amount),
                amount => SetLine(DeckId.B, amount));
            _hud.SetSecondaryRunAction(RestartRun);
            _hud.SetPauseAction(TogglePauseMenu);
            _hud.SetDeckFocus(() => FocusDeck(DeckId.A), () => FocusDeck(DeckId.B));
            _hud.SetCueAction(CueWaitingDeck);
            _hud.SetHardCutAction(CutCrossfader);
            _hud.SetConsoleSelectAction(SelectConsole);
            _hud.ApplyDeckKit(_deckLock.Kit);
            _hud.SetWornConsole(ConsoleTitle(WornDeckId()));
            _ready = LoadLibrary();
            ApplyCrossfader(0f);
            EnsureEventSystem();
            _lastPhase = _act1 != null ? _act1.Readout.Phase : (RunPhase)(-1);
            GamelyPlatform.Playing(_lastPhase == RunPhase.Performing);
            TryShowClubStory();
        }

        private void EnsureEventSystem()
        {
            EventSystem current = EventSystem.current;
            if (current == null)
            {
                var eventObject = new GameObject("EventSystem");
                eventObject.transform.SetParent(transform, false);
                current = eventObject.AddComponent<EventSystem>();
            }

            InputSystemUIInputModule module = current.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                StandaloneInputModule legacy = current.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                    Destroy(legacy);
                module = current.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            module.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        }

        private void Update()
        {
            if (_backend == null || GamelyPlatform.Blocked)
                return;

            RefreshLoopBoundaries();
            PushGains();
            _backend.Tick();
            ReleaseStoppedDeck(DeckId.A);
            ReleaseStoppedDeck(DeckId.B);
            ApplyPhraseLoads();
            ApplyBarCues();
            PollKeys();
            EnsureFirstNightCoach();
            TryPreloadStarter();
            ReadScore();
            TrackNightEconomy();
            if (_hud != null)
            {
                TickStarterQuietLine();
                BoothSnapshot shot = Capture();
                _hud.Refresh(shot);
                TickFirstNightCoach(shot);
                TickStarterQuietLine();
            }
        }

        private void EnsureFirstNightCoach()
        {
            if (_coachGateChecked || _hud == null || _paused || _betweenClub || DayHubOverlay.IsShowing)
                return;
            if (_act1 == null || (_act1.Readout.Phase != RunPhase.PreClub && _act1.Readout.Phase != RunPhase.Performing))
                return;

            _coachGateChecked = true;
            CoachLesson lesson;
            if (!ShouldRunFirstNightCoach(out lesson))
                return;

            _coachLesson = lesson;
            _coachFilterMoved = false;
            _coachStemsMoved = false;
            _coachLoopEngaged = false;
            _coachCueArmed = false;
            _coachHardCut = false;
            _coachAck = false;
            _coachListenSeconds = 0f;
            _coachSaidIn = false;
            _starterCrateFocused = false;
            _coach = new FirstNightCoach(lesson);
            _coachUi = new BoothCoachOverlay(
                _hud.OverlayRoot,
                () => _coachAck = true,
                null,
                false);
        }

        /// <summary>
        /// Starter only, once, after the door story is closed and the lesson is alive.
        /// Puts the first crate record on A, queues it, then opens the set. Retries until the crate and audio are ready.
        /// </summary>
        private void TryPreloadStarter()
        {
            if (_starterPreloaded || _coach == null || _coach.IsFinished)
                return;
            if (_coachLesson != CoachLesson.Starter)
                return;
            if (_clubStory != null && _clubStory.IsOpen)
                return;

            if (!_ready || _rack == null)
                return;

            if (_rack.Loaded(DeckId.A) == null)
            {
                if (_records.Count == 0)
                    return;
                if (!Place(DeckId.A, _records[0], false))
                    return;
            }

            if (!_scheduler.IsActive(DeckId.A))
            {
                if (!StartDeck(DeckId.A))
                    return;
                SetMessage("");
            }

            if (_act1 != null && _act1.Readout.Phase == RunPhase.PreClub)
            {
                _act1.BeginClub();
                _alignJudge = true;
            }

            _starterPreloaded = true;
        }

        private void TickFirstNightCoach(BoothSnapshot shot)
        {
            if (_coach == null || _coachUi == null)
                return;

            bool story = _clubStory != null && _clubStory.IsOpen;
            bool inBooth = _act1 != null
                && (_act1.Readout.Phase == RunPhase.PreClub || _act1.Readout.Phase == RunPhase.Performing);
            CoachCard card;
            bool hadCard = _coach.TryGetCard(out card);
            RectTransform anchor = null;
            bool visible = hadCard && TryCoachAnchor(card, out anchor);
            AccumulateListen(story, hadCard ? card.Spotlight : CoachSpotlight.None);

            var signals = new CoachSignals();
            signals.InBooth = inBooth;
            signals.PreClub = _act1 != null && _act1.Readout.Phase == RunPhase.PreClub;
            signals.Performing = _act1 != null && _act1.Readout.Phase == RunPhase.Performing;
            signals.StoryOpen = story;
            signals.Paused = _paused;
            signals.SpotlightVisible = visible;
            signals.CratePicked = _coachCratePicked;
            signals.DeckALive = shot.A.Playing || shot.A.Queued;
            signals.DeckBLive = shot.B.Playing || shot.B.Queued;
            signals.DeckBHeard = IsDeckBHeard();
            signals.Listened = _coachListenSeconds >= CoachListenSeconds;
            signals.Crossfader = _mixer != null ? (float)_mixer.Crossfader : 0f;
            signals.BassKilled = _mixer != null && (_mixer.IsBassKilled(DeckId.A) || _mixer.IsBassKilled(DeckId.B));
            signals.FilterMoved = _coachFilterMoved;
            signals.StemsMoved = _coachStemsMoved;
            signals.LoopEngaged = _coachLoopEngaged;
            signals.CueArmed = _coachCueArmed;
            signals.HardCut = _coachHardCut;
            signals.Acknowledged = _coachAck;
            _coachAck = false;

            CoachSpotlight before = hadCard ? card.Spotlight : CoachSpotlight.None;
            _coach.Observe(signals);
            NoteCrossfaderEntered(before);
            if (_coach.IsFinished)
            {
                CompleteFirstNightCoach(_coach.WasShown);
                return;
            }

            if (story || _paused || !_coach.TryGetCard(out card))
            {
                _coachUi.Hide();
                return;
            }

            if (!TryCoachAnchor(card, out anchor))
            {
                _coachUi.Hide();
                return;
            }

            MaybeFocusStarterCrate(card);
            _coachUi.Present(card, anchor);
            _coachUi.Tick(Time.unscaledDeltaTime);
        }

        private void AccumulateListen(bool story, CoachSpotlight spotlight)
        {
            if (story || _paused || spotlight != CoachSpotlight.DeckAStart)
            {
                _coachListenSeconds = 0f;
                return;
            }

            if (!IsDeckHeard(DeckId.A))
                return;

            float delta = Time.unscaledDeltaTime;
            if (delta < 0f || float.IsNaN(delta) || float.IsInfinity(delta))
                delta = 0f;
            if (delta > 0.25f)
                delta = 0.25f;
            _coachListenSeconds += delta;
        }

        private void NoteCrossfaderEntered(CoachSpotlight before)
        {
            if (_coachSaidIn || _coach == null || _coachLesson != CoachLesson.Starter)
                return;
            if (before != CoachSpotlight.Crossfader)
                return;

            CoachCard after;
            bool has = _coach.TryGetCard(out after);
            bool left = !has || after.Spotlight != CoachSpotlight.Crossfader;
            if (!left)
                return;

            bool bassOrDone = _coach.IsFinished || !has || after.Spotlight == CoachSpotlight.Bass;
            if (!bassOrDone)
                return;

            _coachSaidIn = true;
            SetMessage(Locale.Pick("In.", "Вошла."));
        }

        private bool TryCoachAnchor(CoachCard card, out RectTransform anchor)
        {
            if (card.Spotlight == CoachSpotlight.Bass && _coachLesson == CoachLesson.Starter)
                return _hud.TryGetLeavingBassAnchor(out anchor);
            return _hud.TryGetCoachAnchor(card.Spotlight, out anchor);
        }

        /// <summary>
        /// The starter lesson opens the clock itself, after A is queued.
        /// An early start-set press would begin a silent phrase.
        /// </summary>
        private bool StarterPreloadOwnsTheClock()
        {
            if (_starterPreloaded)
                return false;
            if (_coach != null)
                return _coachLesson == CoachLesson.Starter && !_coach.IsFinished;

            CoachLesson lesson;
            return ShouldRunFirstNightCoach(out lesson) && lesson == CoachLesson.Starter;
        }

        private void MaybeFocusStarterCrate(CoachCard card)
        {
            if (_starterCrateFocused || _coachLesson != CoachLesson.Starter)
                return;
            if (card.Spotlight != CoachSpotlight.Crate)
                return;

            _starterCrateFocused = true;
            _selected = DeckId.B;
        }

        private void TickStarterQuietLine()
        {
            if (_hud == null)
                return;

            if (_starterQuietLine && !StarterQuietContext())
            {
                _starterQuietLine = false;
                _starterQuietArmed = false;
            }

            if (_coach != null)
                _starterQuietArmed = false;
            else if (_starterQuietLine && _coachGateChecked)
                _starterQuietArmed = true;

            bool show = _starterQuietLine && _starterQuietArmed && _coach == null;
            _hud.SetQuietLine(show
                ? Locale.Pick(
                    "One low end. The second comes in on the bar.",
                    "Один низ. Вторая входит на такте.")
                : "");
        }

        private bool StarterQuietContext()
        {
            return _act1 != null
                && _act1.Readout.ClubIndex == 0
                && _act1.Readout.Phase == RunPhase.Performing;
        }

        private bool StarterCrateOnlyOnB()
        {
            if (_coach != null)
                return _coachLesson == CoachLesson.Starter && !_coach.IsFinished;

            CoachLesson lesson;
            return ShouldRunFirstNightCoach(out lesson) && lesson == CoachLesson.Starter;
        }

        private bool ShouldRunFirstNightCoach(out CoachLesson lesson)
        {
            lesson = CoachLesson.Starter;
            if (_act1 == null || _hud == null || _hud.OverlayRoot == null)
                return false;

            GameSaveService save = GameSaveService.Ensure();
            SettingsData settings = save.Document != null ? save.Document.Settings : null;
            bool starterPending = (settings == null || !settings.BoothCoachCompleted)
                && _act1.Readout.ClubIndex == 0
                && !_act1.Readout.IsBoss;
            DeckKit kit = _deckLock != null ? _deckLock.Kit : default(DeckKit);
            bool filterDone = settings != null && settings.FilterCoachCompleted;
            bool stemsDone = settings != null && settings.StemsCoachCompleted;
            bool loopDone = settings != null && settings.LoopCoachCompleted;
            bool cueDone = settings != null && settings.CueCoachCompleted;
            bool hardCutDone = settings != null && settings.HardCutCoachCompleted;
            return FirstNightCoach.TryNextLesson(
                kit,
                starterPending,
                filterDone,
                stemsDone,
                loopDone,
                cueDone,
                hardCutDone,
                out lesson);
        }

        private void CompleteFirstNightCoach(bool persist)
        {
            CoachLesson lesson = _coachLesson;
            if (_coachUi != null)
            {
                _coachUi.Dismiss();
                _coachUi = null;
            }

            _coach = null;
            if (!persist)
                return;

            if (lesson == CoachLesson.Starter)
                _starterQuietLine = true;

            GameSaveService save = GameSaveService.Ensure();
            if (lesson == CoachLesson.Filter)
                save.MarkFilterCoachCompleted();
            else if (lesson == CoachLesson.Stems)
                save.MarkStemsCoachCompleted();
            else if (lesson == CoachLesson.Loop)
                save.MarkLoopCoachCompleted();
            else if (lesson == CoachLesson.Cue)
                save.MarkCueCoachCompleted();
            else if (lesson == CoachLesson.HardCut)
                save.MarkHardCutCoachCompleted();
            else
                save.MarkTutorialCompletedOnFirstRun();

            _coachGateChecked = false;
        }

        private void OnDestroy()
        {
            GamelyPlatform.Playing(false);
            if (_coachUi != null)
            {
                _coachUi.Dismiss();
                _coachUi = null;
            }

            if (_backend != null)
                _backend.Dispose();
        }

        private static TrackLibrary BuildPlayableLibrary()
        {
            return TrackLibrary.CreateAct1Playable();
        }

        private bool LoadLibrary()
        {
            RefreshClubRecords();
            // Campaign night: crate is full, both platters stay empty. The player taps a disc.
            if (_act1 != null)
            {
                bool found = _playable.Count > 0;
                SetMessage(found
                    ? Locale.Pick(
                        "Platters are empty. Tap a disc to put a record on.",
                        "Тарелки пустые. Нажми диск, чтобы поставить пластинку.")
                    : Locale.Pick("No playable stems.", "Нет играющих полос."));
                return found;
            }

            TrackDefinition a = _records.Count > 0 ? _records[0] : null;
            TrackDefinition b = _records.Count > 1 ? _records[1] : a;
            bool loaded = a != null && Place(DeckId.A, a, false);
            loaded &= b != null && Place(DeckId.B, b, false);
            SetMessage(loaded
                ? Locale.Pick("Tap a disc for club records. START puts it on air.", "Нажми диск — пластинки клуба. СТАРТ выводит в эфир.")
                : Locale.Pick("No playable stems.", "Нет играющих полос."));
            return loaded;
        }

        private static string[] ClubRecords(string club)
        {
            switch (club)
            {
                case Act1ClubIds.NeonBasement:
                    return new[] { "track_carbon_copy", "track_cold_cathode", "track_night_tram" };
                case Act1ClubIds.WarehousePulse:
                    return new[] { "track_warehouse_line", "track_smoke_column", "track_return_duct", "track_freight_lift" };
                case Act1ClubIds.BassFactory:
                    return new[] { "track_press_line", "track_torque_drum", "track_ratchet_works" };
                case Act1ClubIds.TheSignal:
                    return new[] { "track_phase_fault", "track_signal_breach" };
                case CampaignClubIds.DreamLounge:
                    return new[] { "track_dusk_pad", "track_velvet_room" };
                case CampaignClubIds.RaveDistrict:
                    return new[] { "track_strobe_grid", "track_yellow_siren" };
                case CampaignClubIds.ChromePier:
                    return new[] { "track_pier_salt", "track_tide_click" };
                case CampaignClubIds.TheStaticThrone:
                    return new[] { "track_throne_hum", "track_crown_loop" };
                case CampaignClubIds.GlassCathedral:
                    return new[] { "track_prism_pane", "track_choir_dust" };
                case CampaignClubIds.NightExchange:
                    return new[] { "track_ledger_tick", "track_favor_bass" };
                case CampaignClubIds.RoofRelay:
                    return new[] { "track_sky_cable", "track_wind_hat" };
                case CampaignClubIds.FinalFestival:
                    return new[] { "track_festival_grid", "track_city_choir" };
                default:
                    return System.Array.Empty<string>();
            }
        }

        private void RefreshClubRecords()
        {
            var available = new HashSet<string>(_act1.Crate.ToArray());
            available.UnionWith(ClubRecords(_act1.CurrentClub.Id));
            if (_act1.Meta.Contains(TrackRewardRoll.BossCarrierId))
                available.Add(TrackRewardRoll.BossCarrierId);
            if (_act1.Meta.Contains(TrackAura.StaticCrownId))
                available.Add(TrackAura.StaticCrownId);
            if (_act1.Meta.Contains(TrackAura.FestivalAnthemId))
                available.Add(TrackAura.FestivalAnthemId);

            _playable.Clear();
            _clips.Clear();

            for (int i = 0; i < _library.Tracks.Count; i++)
            {
                TrackDefinition track = _library.Tracks[i];
                if (!available.Contains(track.Id))
                    continue;
                bool ok = true;
                var pending = new Dictionary<string, AudioClip>(Stems.Length);
                for (int stemIndex = 0; stemIndex < Stems.Length; stemIndex++)
                {
                    StemId stem = Stems[stemIndex];
                    string path = _locator.Locate(track, stem);
                    AudioClip clip;
                    if (_clips.TryGetValue(path, out clip))
                    {
                        pending[path] = clip;
                        continue;
                    }

                    clip = Resources.Load<AudioClip>(path);
                    if (clip == null)
                    {
                        ok = false;
                        break;
                    }

                    if (System.Math.Abs(clip.length - track.LengthSeconds) > TrackLibrary.LengthToleranceSeconds)
                    {
                        ok = false;
                        break;
                    }

                    pending[path] = clip;
                }

                if (!ok)
                    continue;

                foreach (KeyValuePair<string, AudioClip> pair in pending)
                {
                    if (!_clips.ContainsKey(pair.Key))
                        _clips.Add(pair.Key, pair.Value);
                }

                _playable.Add(track.Id);
            }
            _records.Clear();
            foreach (string id in ClubRecords(_act1.CurrentClub.Id))
                if (TryPlayable(id, out TrackDefinition local))
                    _records.Add(local);
            foreach (TrackDefinition record in _library.Tracks)
                if (_playable.Contains(record.Id) && !_records.Contains(record))
                    _records.Add(record);
            _pageStart = 0;
            _recordLabels = BuildCrateSlots();
            RefreshDeckSelection(DeckId.A, "track_neon_pulse");
            RefreshDeckSelection(DeckId.B, "track_afterhours");
        }

        private void RefreshDeckSelection(DeckId deck, string starter)
        {
            TrackDefinition current = _rack.Loaded(deck);
            if (current == null || _playable.Contains(current.Id))
                return;
            TrackDefinition next = FirstPlayableInCrate(starter);
            if (next == null)
                return;
            if (_scheduler.IsActive(deck))
            {
                _rack.Replace(deck, next);
                PlayNow(deck, next);
                _scheduler.NotePlayingFrom(deck, _time.Now);
            }
            else
                Place(deck, next, false);
        }

        private TrackDefinition FirstPlayableInCrate(string preferredId)
        {
            if (_act1 != null
                && !string.IsNullOrEmpty(preferredId)
                && _act1.Crate.Contains(preferredId)
                && TryPlayable(preferredId, out TrackDefinition preferred))
                return preferred;

            if (_act1 == null)
                return null;

            string[] ids = _act1.Crate.ToArray();
            for (int i = 0; i < ids.Length; i++)
            {
                TrackDefinition track;
                if (TryPlayable(ids[i], out track))
                    return track;
            }

            return null;
        }

        private bool TryPlayable(string id, out TrackDefinition track)
        {
            track = null;
            if (string.IsNullOrEmpty(id) || !_playable.Contains(id))
                return false;
            return _library.TryGet(id, out track);
        }

        private void Engage(DeckId deck)
        {
            NoteDeckTouched();
            _selected = deck;
            if (IsInTheMix(deck))
            {
                SetMessage(deck + Locale.Pick(" stays where the fader left it.", " остаётся, где фейдер её оставил."));
                return;
            }

            _armed = deck;
            if (_scheduler.IsActive(deck))
            {
                SetMessage(deck + Locale.Pick(" is coming in on the fader.", " входит по фейдеру."));
                return;
            }

            StartDeck(deck);
        }

        private bool IsInTheMix(DeckId deck)
        {
            if (!_scheduler.IsActive(deck) || !_scheduler.TryGetStart(deck, out double start))
                return false;
            return _time.Now >= start;
        }

        private void FocusDeck(DeckId deck)
        {
            _selected = deck;
            SetMessage(deck + Locale.Pick(
                " takes the next pick from the list.",
                " примет следующую пластинку из списка."));
        }

        private void Cycle(DeckId deck)
        {
            NoteDeckTouched();
            if (!_ready)
                return;

            _selected = deck;
            TrackDefinition next = NextCrateTrack(deck);
            bool starterCrate = StarterCrateOnlyOnB();
            if (next != null && !starterCrate)
                _coachCratePicked = true;
            if (next == null)
            {
                SetMessage(Locale.Pick("No playable records in the crate.", "В ящике нет играющих пластинок."));
                return;
            }

            if (_scheduler.IsActive(deck))
            {
                QueueBarCue(deck, next.Id);
                if (starterCrate && deck == DeckId.B)
                    _coachCratePicked = true;
                SetMessage(deck + ": " + next.DisplayName + Locale.Pick(" on the next bar. Fader stays.", " на следующем такте. Фейдер на месте."));
                return;
            }

            if (!Place(deck, next, false))
                return;

            if (starterCrate && deck == DeckId.B)
                _coachCratePicked = true;
            SetMessage(deck + ": " + next.DisplayName + Locale.Pick(" cued. It waits for the fader.", " на кью. Ждёт фейдер."));
        }

        private TrackDefinition NextCrateTrack(DeckId deck)
        {
            if (_act1 == null)
                return null;

            if (_records.Count == 0)
                return null;
            int index = _records.IndexOf(_rack.Loaded(deck));
            return _records[(index + 1) % _records.Count];
        }

        private void PlayNow(DeckId deck, TrackDefinition track)
        {
            _prepared[(int)deck] = null;
            _backend.PlayClipsNow(deck, Clip(track, StemId.Low), Clip(track, StemId.Perc), Clip(track, StemId.Music));
        }

        private AudioClip Clip(TrackDefinition track, StemId stem)
        {
            return _clips[_locator.Locate(track, stem)];
        }

        /// <summary>
        /// Alpha 1/2/3 and keypad 1/2/3 pick offer A/B/C. Ignored unless that card is on the reward screen.
        /// </summary>
        private void PollRewardKeys(Keyboard keyboard)
        {
            Act1Readout act1 = _act1.Readout;
            if (string.IsNullOrEmpty(act1.OfferedTrack0) || string.IsNullOrEmpty(act1.OfferedTrack1))
                return;

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                OnPickReward(act1.OfferedTrack0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                OnPickReward(act1.OfferedTrack1);
            else if (!string.IsNullOrEmpty(act1.OfferedTrack2)
                && (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame))
                OnPickReward(act1.OfferedTrack2);
        }

        private void LoadCrateSlot(int slot)
        {
            if (!_ready || _act1 == null || slot < 0)
                return;

            bool paged = _records.Count > RecordPageSize + 1;
            if (paged && slot == RecordPageSize)
            {
                _pageStart += RecordPageSize;
                if (_pageStart >= _records.Count)
                    _pageStart = 0;
                _recordLabels = BuildCrateSlots();
                return;
            }
            int index = _pageStart + slot;
            if (index >= _records.Count)
                return;
            TrackDefinition track = _records[index];
            bool starterCrate = StarterCrateOnlyOnB();
            if (!starterCrate)
                _coachCratePicked = true;

            bool performing = _act1.Readout.Phase == RunPhase.Performing;
            bool platterEmpty = _rack.Loaded(_selected) == null;
            if (performing && !platterEmpty)
            {
                _phraseLoad.QueueLoad(_selected, track.Id);
                if (starterCrate && _selected == DeckId.B)
                    _coachCratePicked = true;
                SetMessage(_selected + ": " + track.DisplayName + Locale.Pick(" at phrase boundary.", " на границе фразы."));
                return;
            }

            if (Place(_selected, track, true) && starterCrate && _selected == DeckId.B)
                _coachCratePicked = true;
        }

        private void ApplyPhraseLoads()
        {
            if (!_ready || _act1 == null || _act1.Readout.Phase != RunPhase.Performing)
                return;

            ApplyPhraseLoad(DeckId.A);
            ApplyPhraseLoad(DeckId.B);
        }

        private void QueueBarCue(DeckId deck, string trackId)
        {
            int bar = CurrentBar();
            if (deck == DeckId.A)
            {
                _barCueA = trackId;
                _barCueAfterA = bar;
            }
            else
            {
                _barCueB = trackId;
                _barCueAfterB = bar;
            }
        }

        private void ApplyBarCues()
        {
            if (!_ready || _clock == null)
                return;

            int bar = CurrentBar();
            ApplyBarCue(DeckId.A, bar);
            ApplyBarCue(DeckId.B, bar);
        }

        private void ApplyBarCue(DeckId deck, int bar)
        {
            string trackId = deck == DeckId.A ? _barCueA : _barCueB;
            int after = deck == DeckId.A ? _barCueAfterA : _barCueAfterB;
            if (string.IsNullOrEmpty(trackId) || bar <= after)
                return;

            if (deck == DeckId.A)
                _barCueA = null;
            else
                _barCueB = null;

            TrackDefinition track;
            if (!TryPlayable(trackId, out track))
                return;

            if (_scheduler.IsActive(deck))
            {
                _rack.Replace(deck, track);
                PlayNow(deck, track);
                _scheduler.NotePlayingFrom(deck, _time.Now);
                SetMessage(deck + ": " + track.DisplayName + ".");
                return;
            }

            Place(deck, track, false);
            SetMessage(deck + ": " + track.DisplayName + Locale.Pick(" cued.", " на кью."));
        }

        private int CurrentBar()
        {
            MusicPosition position = _clock.GetPosition();
            return position.Phrase * 8 + position.BarInPhrase;
        }

        private void ApplyPhraseLoad(DeckId deck)
        {
            string trackId;
            if (!_phraseLoad.TryApply(_clock, deck, out trackId))
                return;

            TrackDefinition track;
            if (!TryPlayable(trackId, out track))
                return;

            if (_scheduler.IsActive(deck))
            {
                _rack.Replace(deck, track);
                PlayNow(deck, track);
                _scheduler.NotePlayingFrom(deck, _time.Now);
            }
            else
            {
                Place(deck, track, true);
            }
        }

        private bool Place(DeckId deck, TrackDefinition track, bool announce)
        {
            string reason;
            if (!_rack.TryLoad(deck, track, _scheduler.IsActive(deck), out reason))
            {
                if (announce)
                    SetMessage(deck + Locale.Pick(" is still playing. Stop it first.", " ещё играет. Сначала стоп."));
                return false;
            }

            _prepared[(int)deck] = null;
            for (int stemIndex = 0; stemIndex < Stems.Length; stemIndex++)
            {
                StemId stem = Stems[stemIndex];
                string path = _locator.Locate(track, stem);
                _backend.AssignClip(deck, stem, _clips[path]);
            }

            if (announce)
                SetMessage(deck + ": " + track.DisplayName + ".");
            return true;
        }

        private void PollKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || _betweenClub || (_clubStory != null && _clubStory.IsOpen)
                || DayHubOverlay.IsShowing)
                return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                TogglePauseMenu();
                return;
            }

            if (_paused) return;

            RunPhase phase = _act1 != null ? _act1.Readout.Phase : RunPhase.Performing;
            if (phase == RunPhase.Reward)
            {
                PollRewardKeys(keyboard);
                return;
            }
            if (phase != RunPhase.PreClub && phase != RunPhase.Performing) return;

            if (keyboard.qKey.wasPressedThisFrame) StartDeck(DeckId.A);
            if (keyboard.pKey.wasPressedThisFrame) StartDeck(DeckId.B);
            if (keyboard.aKey.wasPressedThisFrame) ToggleBass(DeckId.A);
            if (keyboard.lKey.wasPressedThisFrame) ToggleBass(DeckId.B);
            if (keyboard.tabKey.wasPressedThisFrame) FocusDeck(_selected == DeckId.A ? DeckId.B : DeckId.A);

            if (keyboard.digit1Key.wasPressedThisFrame) LoadCrateSlot(0);
            if (keyboard.digit2Key.wasPressedThisFrame) LoadCrateSlot(1);
            if (keyboard.digit3Key.wasPressedThisFrame) LoadCrateSlot(2);
            if (keyboard.digit4Key.wasPressedThisFrame) LoadCrateSlot(3);
            if (keyboard.digit5Key.wasPressedThisFrame) LoadCrateSlot(4);
            if (keyboard.digit6Key.wasPressedThisFrame) LoadCrateSlot(5);
            if (keyboard.digit7Key.wasPressedThisFrame) LoadCrateSlot(6);
            if (keyboard.digit8Key.wasPressedThisFrame) LoadCrateSlot(7);

            bool precise = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float seconds = Mathf.Clamp(UnityEngine.Time.unscaledDeltaTime, 0f, 0.05f);
            float fader = seconds * (float)ConsoleVoice.KeyboardFaderRate(_mixer.Circuit, precise);
            float filter = seconds * (precise ? 0.26f : 0.78f);
            if (_hud != null)
            {
                int dx = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
                if (dx != 0) _hud.NudgeCrossfader(dx * fader);

                if (keyboard.fKey.isPressed || keyboard.leftBracketKey.isPressed) _hud.NudgeFilterA(-filter);
                if (keyboard.gKey.isPressed || keyboard.rightBracketKey.isPressed) _hud.NudgeFilterA(filter);
                if (keyboard.hKey.isPressed || keyboard.semicolonKey.isPressed) _hud.NudgeFilterB(-filter);
                if (keyboard.jKey.isPressed || keyboard.quoteKey.isPressed) _hud.NudgeFilterB(filter);
            }

            if (_deckLock == null) return;
            DeckKit kit = _deckLock.Kit;
            if (kit.Loop && keyboard.zKey.wasPressedThisFrame) ToggleLoop(DeckId.A);
            if (kit.Loop && keyboard.mKey.wasPressedThisFrame) ToggleLoop(DeckId.B);
            if (kit.Cue && keyboard.cKey.wasPressedThisFrame) CueWaitingDeck();
            if (kit.HardCut && keyboard.xKey.wasPressedThisFrame) CutCrossfader();
            if (kit.Stems)
            {
                if (keyboard.yKey.wasPressedThisFrame) SetPerc(_selected, _mixer.PercTrim(_selected) < 0.5d ? 1f : 0f);
                if (keyboard.uKey.wasPressedThisFrame) SetMusic(_selected, _mixer.MusicTrim(_selected) < 0.5d ? 1f : 0f);
                if (keyboard.iKey.wasPressedThisFrame) SetLine(_selected, _mixer.LineGain(_selected) < 0.5d ? 1f : 0f);
            }
        }

        private bool StartDeck(DeckId deck)
        {
            NoteDeckTouched();
            _selected = deck;
            if (!_ready)
                return false;
            if (_rack.Loaded(deck) == null)
            {
                SetMessage(deck + Locale.Pick(": load a record first.", ": сначала поставь пластинку."));
                return false;
            }

            if (_scheduler.IsActive(deck))
            {
                SetMessage(deck + Locale.Pick(" is already playing.", " уже играет."));
                return false;
            }

            for (int attempt = 0; attempt < 2; attempt++)
            {
                long commandId = ++_commandId;
                double now = _time.Now;
                ScheduleResult result = _scheduler.TryScheduleStart(deck, commandId, MusicalBoundary.Bar, now);
                if (!result.Accepted)
                {
                    SetMessage(deck + ": " + UiSpeech.Fault(result.Reason));
                    return false;
                }

                DeckStartStatus status = _backend.TryStartDeck(deck, result.StartAudioTime);
                if (status == DeckStartStatus.Started)
                {
                    SetMessage(deck + Locale.Pick(" starts on the next bar.", " стартует на следующем такте."));
                    return true;
                }

                _scheduler.MarkStopped(deck);
                if (status != DeckStartStatus.TimeInThePast)
                {
                    SetMessage(deck + ": " + UiSpeech.Fault(status.ToString()));
                    return false;
                }
            }

            SetMessage(deck + Locale.Pick(": could not schedule into the future.", ": не удалось поставить вперёд."));
            return false;
        }

        private void StopDeck(DeckId deck)
        {
            NoteDeckTouched();
            if (!_scheduler.IsActive(deck))
            {
                SetMessage(deck + Locale.Pick(" is silent.", " молчит."));
                return;
            }

            _backend.BeginStop(deck);
            SetMessage(deck + Locale.Pick(" fading out.", " затихает."));
        }

        private void ToggleBass(DeckId deck)
        {
            NoteDeckTouched();
            bool killed = !_mixer.IsBassKilled(deck);
            if (!_mixer.TryApply(MixerCommand.BassKill(++_commandId, deck, killed)))
                return;
            PushGains();
            SetMessage(deck + (killed
                ? Locale.Pick(": bass muted.", ": бас заглушен.")
                : Locale.Pick(": bass back in the mix.", ": бас снова в миксе.")));
        }

        private BoothSnapshot Capture()
        {
            MusicPosition position = _clock.GetPosition();
            var snapshot = new BoothSnapshot();
            snapshot.BeatInBar = position.BeatInBar;
            snapshot.BarInPhrase = position.BarInPhrase;
            snapshot.PhraseNumber = position.Phrase + 1;
            snapshot.Message = _line;
            snapshot.ElapsedSeconds = _clock.Elapsed;
            snapshot.A = Readout(DeckId.A);
            snapshot.B = Readout(DeckId.B);

            Act1Readout act1 = _act1 == null ? default(Act1Readout) : _act1.Readout;
            if (_act1 != null)
            {
                snapshot.Hype = (int)System.Math.Round(act1.Hype);
                snapshot.Combo = _act1.Combo;
                snapshot.Reputation = (int)System.Math.Round(_act1.Reputation);
                snapshot.CrowdBand = act1.Hype >= 70d ? 2 : (act1.Hype >= 40d ? 1 : 0);
            }
            else
            {
                snapshot.Hype = (int)System.Math.Round(_judge.Hype);
                snapshot.Combo = _judge.Combo;
                snapshot.Reputation = (int)System.Math.Round(_judge.Reputation);
                snapshot.CrowdBand = _judge.CrowdBand;
            }

            bool cueReady = IsCueReady(DeckId.B) || IsCueReady(DeckId.A);
            int crateCount = _act1 == null ? 0 : _act1.Crate.Count;
            if (_act1 != null)
            {
                RunChrome.ApplyAct1(ref snapshot, act1, cueReady, _lastScoreKind, crateCount);
                if (act1.ReasonId == Act1RunDirector.ReasonFloorCall)
                    snapshot.RunStatus += " · " + RunChrome.FloorCallLine(_act1.FloorCall);
                if (act1.IsBoss && act1.Phase == RunPhase.Performing)
                    snapshot.GoalLabel = RunChrome.LiveBoss(_act1);
                else if (_act1.FloorCall.Needed > 0 && (act1.Phase == RunPhase.PreClub || act1.Phase == RunPhase.Performing))
                {
                    snapshot.FloorCallActive = _act1.FloorCall.Active;
                    snapshot.GoalLabel = RunChrome.FloorCallLine(_act1.FloorCall);
                }
            }

            bool reward = act1.Phase == RunPhase.Reward && !_betweenClub;
            bool trackPicked = reward && !string.IsNullOrEmpty(act1.ChosenTrackId);
            if (reward && !trackPicked)
                snapshot.RunAction = "";
            else if (trackPicked)
                snapshot.RunAction = Locale.Pick("To the day", "В день");
            snapshot.ShowReward = reward && !trackPicked;
            snapshot.OfferA = act1.OfferedTrack0 ?? "";
            snapshot.OfferB = act1.OfferedTrack1 ?? "";
            snapshot.OfferC = act1.OfferedTrack2 ?? "";
            snapshot.OfferATitle = TrackTitle(snapshot.OfferA);
            snapshot.OfferBTitle = TrackTitle(snapshot.OfferB);
            snapshot.OfferCTitle = TrackTitle(snapshot.OfferC);

            snapshot.CrateLabel = Locale.Pick("RECORDS", "ПЛАСТИНКИ");
            snapshot.CrateLoadsB = _selected == DeckId.B;
            snapshot.CrateSlots = _recordLabels;
            snapshot.CueReadyA = IsCueReady(DeckId.A);
            snapshot.CueReadyB = IsCueReady(DeckId.B);
            snapshot.QueuedLoadLabel = PendingLoadLabel();
            snapshot.ClubRequestLabel = _requests != null && _requests.IsActive
                ? Locale.Pick("Prep B", "Готовь B")
                : "";

            snapshot.HeldUpgrade = "";
            snapshot.RiserLevel = 0;
            snapshot.SignFlash = false;
            int cheer = _act1 != null ? act1.CheerIntensity : _judge.CheerIntensity;
            if (_roomKnows && cheer < CrowdEnergy.MaxIntensity)
                cheer++;
            snapshot.CheerIntensity = cheer;
            AdvanceCrowdImpulse(position.Beat);
            snapshot.CrowdImpulse = _crowdImpulse;
            snapshot.Reaction = _impulseBeatsLeft > 0 ? _reaction : BoothReaction.None;
            snapshot.FeedbackSerial = _feedbackSerial;
            DeckMixer.ProgramMix program = ReadProgram();
            snapshot.HasProgramMix = true;
            snapshot.ProgramBass = (float)program.Bass;
            snapshot.ProgramPerc = (float)program.Perc;
            snapshot.ProgramMusic = (float)program.Music;
            snapshot.ProgramBalance = (float)program.Balance;
            snapshot.ProgramLevel = (float)program.Level;
            snapshot.Circuit = _mixer.Circuit;
            snapshot.CircuitAmount = (float)program.CircuitAmount;
            snapshot.WornConsole = ConsoleTitle(WornDeckId());
            snapshot.Crossfader = (float)_mixer.Crossfader;
            snapshot.MotionPhase = MotionPhaseOf(position);
            snapshot.FilterA = (float)_mixer.FilterAmount(DeckId.A);
            snapshot.FilterB = (float)_mixer.FilterAmount(DeckId.B);
            snapshot.PercA = (float)_mixer.PercTrim(DeckId.A);
            snapshot.PercB = (float)_mixer.PercTrim(DeckId.B);
            snapshot.MusicA = (float)_mixer.MusicTrim(DeckId.A);
            snapshot.MusicB = (float)_mixer.MusicTrim(DeckId.B);
            snapshot.LineA = (float)_mixer.LineGain(DeckId.A);
            snapshot.LineB = (float)_mixer.LineGain(DeckId.B);
            snapshot.LoopLengthBars = _scheduler.GetLoopLengthBars(DeckId.A);
            snapshot.LoopLengthBarsB = _scheduler.GetLoopLengthBars(DeckId.B);
            snapshot.Cue = _hallCue;
            snapshot.A.DimBassRim = false;
            snapshot.B.DimBassRim = false;
            snapshot.DominantTrackId = DominantAudibleTrackId(program);
            if (_act1 != null && act1.Phase == RunPhase.Performing)
            {
                int heads = _crowd.Heads;
                snapshot.CrowdHeads = heads < 1 ? 1 : heads;
            }

            snapshot.DominantBassHeard = DominantLowAudible(program);
            float fader = _mixer != null ? (float)_mixer.Crossfader : 0f;
            if (float.IsNaN(fader) || float.IsInfinity(fader))
                fader = 0f;
            if (fader < 0f)
                fader = 0f;
            if (fader > 1f)
                fader = 1f;
            snapshot.AisleOccupancy = fader >= 0.5f ? fader : 1f - fader;
            snapshot.BassClash = _mixer != null
                && IsAudible(DeckId.A)
                && IsAudible(DeckId.B)
                && program.A.AudibleLow > BassConflictDetector.Threshold
                && program.B.AudibleLow > BassConflictDetector.Threshold;
            if (_envelopeNote.Length > 0
                && (act1.Phase == RunPhase.Result || act1.Phase == RunPhase.FinalResult))
            {
                snapshot.ClockLabel = _envelopeNote;
                snapshot.RunStatus = string.IsNullOrEmpty(snapshot.RunStatus)
                    ? _envelopeNote
                    : _envelopeNote + "  " + snapshot.RunStatus;
            }

            return snapshot;
        }

        private float MotionPhaseOf(MusicPosition position)
        {
            double beats = _clock.Elapsed / _clock.BeatDuration;
            if (double.IsNaN(beats) || double.IsInfinity(beats))
                return position.BeatInBar;
            double phase = beats % 4d;
            if (phase < 0d)
                phase += 4d;
            return (float)phase;
        }

        private void AdvanceCrowdImpulse(int absoluteBeat)
        {
            if (_impulsePrevBeat >= 0 && absoluteBeat != _impulsePrevBeat && _impulseBeatsLeft > 0)
            {
                _impulseBeatsLeft--;
                if (_impulseBeatsLeft <= 0 && _hallCue != HallCue.Fault)
                    _crowdImpulse = 0;
            }

            _impulsePrevBeat = absoluteBeat;
        }

        private void ApplyCrowdImpulse(ScoreKind kind)
        {
            int impulse = ImpulseOf(kind);
            if (impulse < 0)
                return;

            _crowdImpulse = impulse;
            _impulseBeatsLeft = ImpulseHoldBeats;
        }

        /// <summary>
        /// ScoreKind → hall motion 0..3. −1 = leave impulse unchanged.
        /// Prefers Core <see cref="CrowdMotion.FromKind"/>; Fault → 0.
        /// </summary>
        public static int ImpulseOf(ScoreKind kind)
        {
            CrowdMotionImpulse motion = CrowdMotion.FromKind(kind);
            if (motion != CrowdMotionImpulse.None)
                return (int)motion;
            // Until FromKind learns these gestures, still kick the hall.
            if (kind == ScoreKind.PhraseStart || kind == ScoreKind.BassHandoff)
                return 1;
            if (kind == ScoreKind.LineLift)
                return 2;
            if (kind == ScoreKind.BassConflict
                || kind == ScoreKind.StaleGroove
                || kind == ScoreKind.Fuss
                || kind == ScoreKind.MissedTransition
                || kind == ScoreKind.LateLoad
                || kind == ScoreKind.DeadAir
                || kind == ScoreKind.HotSwapFumble)
                return 0;
            return -1;
        }

        private string TrackTitle(string id)
        {
            if (string.IsNullOrEmpty(id))
                return "";
            TrackDefinition track;
            return _library.TryGet(id, out track) ? track.DisplayName : id;
        }

        private string BuildCrateSlots()
        {
            bool paged = _records.Count > RecordPageSize + 1;
            var parts = new string[paged ? RecordPageSize + 1 : _records.Count];
            int count = paged ? System.Math.Min(RecordPageSize, _records.Count - _pageStart) : parts.Length;
            for (int i = 0; i < count; i++)
                parts[i] = ShortName(_records[_pageStart + i].DisplayName);
            if (paged)
                parts[RecordPageSize] = Locale.Pick("More >", "Ещё >");
            return string.Join("|", parts);
        }

        private static string ShortName(string display)
        {
            if (string.IsNullOrEmpty(display))
                return "?";
            int space = display.IndexOf(' ');
            if (space > 0 && space <= 8)
                return display.Substring(0, space);
            if (display.Length <= 10)
                return display;
            return display.Substring(0, 10);
        }

        private string PendingLoadLabel()
        {
            string a;
            string b;
            bool hasA = _phraseLoad.TryGetPending(DeckId.A, out a);
            bool hasB = _phraseLoad.TryGetPending(DeckId.B, out b);
            if (!hasA && !hasB)
                return "";
            if (hasA && hasB)
                return Locale.Pick("LOAD A/B → phrase boundary", "ЗАГРУЗКА A/B → граница фразы");
            if (hasA)
                return Locale.Pick("LOAD A → phrase boundary", "ЗАГРУЗКА A → граница фразы");
            return Locale.Pick("LOAD B → phrase boundary", "ЗАГРУЗКА B → граница фразы");
        }

        private DeckReadout Readout(DeckId deck)
        {
            var readout = new DeckReadout();
            readout.BassKilled = _mixer.IsBassKilled(deck);
            readout.Selected = deck == DeckId.A ? _mixer.Crossfader <= 0.5d : _mixer.Crossfader >= 0.5d;
            readout.State = Locale.Pick("EMPTY", "ПУСТО");
            readout.Loop = "loop " + _scheduler.GetLoopLengthBars(deck);
            TrackDefinition track = _rack.Loaded(deck);
            if (track != null)
            {
                readout.TrackName = track.DisplayName;
                readout.Detail = UiSpeech.Genre(track.Genre) + " · " + UiSpeech.Mood(track.Mood);
            }

            if (!_scheduler.IsActive(deck))
                return readout;

            double now = _time.Now;
            if (!_scheduler.TryGetStart(deck, out double start) || now < start)
            {
                readout.Queued = true;
                readout.State = Locale.Pick("WAITING BAR", "ЖДЁТ ТАКТ");
                return readout;
            }

            readout.Playing = true;
            double length = track == null ? TrackDefinition.MvpLengthSeconds : track.LengthSeconds;
            int loop = _backend.CompletedLoops(deck, length, now) + 1;
            // Keep Loop as 1/2/4/8 mode for the LOOP toggle; count goes on State.
            readout.State = Locale.Pick("PLAYING · ", "ИГРАЕТ · ") + loop.ToString(CultureInfo.InvariantCulture);
            readout.SpinDegrees = (float)((now - start) / 2d * 360d);
            return readout;
        }

        private void ReleaseStoppedDeck(DeckId deck)
        {
            if (_scheduler.IsActive(deck) && !_backend.IsRunning(deck))
                _scheduler.MarkStopped(deck);
        }

        private void ApplyCrossfader(float position)
        {
            if (!_mixer.TryApply(MixerCommand.Crossfader(++_commandId, position)))
                return;
            PushGains();
        }

        /// <summary>
        /// Cue the loaded deck that is not the one on the air. Prefers the armed deck.
        /// </summary>
        private void CueWaitingDeck()
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Cue)
                return;
            DeckId deck;
            if (!TryCueDeck(out deck))
                return;
            double start = _clock.GetNextBoundary(MusicalBoundary.Bar, _time.Now + 0.15d);
            if (_backend.TryCueDeck(deck, start) != DeckStartStatus.Started)
                return;
            _scheduler.NotePlayingFrom(deck, start);
            if (deck == DeckId.B && _prepared[(int)deck] != _rack.Loaded(deck))
                _cueBSubmitted = false;
            _prepared[(int)deck] = _rack.Loaded(deck);
            _coachCueArmed = true;
            SetMessage(deck + Locale.Pick(" on cue.", " на кью."));
        }

        private bool TryCueDeck(out DeckId deck)
        {
            if (IsWaitingDeck(_armed))
            {
                deck = _armed;
                return true;
            }

            DeckId other = _armed == DeckId.A ? DeckId.B : DeckId.A;
            if (IsWaitingDeck(other))
            {
                deck = other;
                return true;
            }

            deck = default(DeckId);
            return false;
        }

        private bool IsWaitingDeck(DeckId deck)
        {
            return _rack != null && _rack.Loaded(deck) != null && !IsDeckHeard(deck);
        }

        /// <summary>Snap the crossfader to the other side through the slider path.</summary>
        private void CutCrossfader()
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.HardCut)
                return;
            float current = _mixer != null ? (float)_mixer.Crossfader : 0f;
            float target = current >= 0.5f ? 0f : 1f;
            DeckId incoming = target > 0.5f ? DeckId.B : DeckId.A;
            if (!IsAudible(incoming) || (_mixer.IsBassKilled(incoming)
                && _mixer.PercTrim(incoming) <= 0.01d && _mixer.MusicTrim(incoming) <= 0.01d)
                || _mixer.LineGain(incoming) <= 0.075d)
            {
                SetMessage(Locale.Pick("Start and open the other deck before CUT.", "Перед CUT запусти и открой другую деку."));
                return;
            }
            if (_hud != null)
                _hud.SetCrossfader(target);
            if (_mixer != null && System.Math.Abs(_mixer.Crossfader - target) > 0.001d)
                ApplyCrossfader(target);
            _mixer.TriggerCut(incoming, _time.Now, _clock.BeatDuration);
            PushGains();
            _coachHardCut = true;
        }

        /// <summary>Client API: low-pass amount 0..1 per deck (0 open, 1 fully filtered).</summary>
        public bool SetFilter(DeckId deck, float amount)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Filter)
                return false;
            bool live = IsDeckHeard(deck);
            NoteDeckTouched();
            if (!_mixer.TryApply(MixerCommand.Filter(++_commandId, deck, amount)))
                return false;
            if (amount > 0.04f)
                _coachFilterMoved = true;
            PushGains();
            return true;
        }

        /// <summary>Client API: percussion stem trim 0..1 (multiplies deck gain).</summary>
        public bool SetPerc(DeckId deck, float gain)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Stems)
                return false;
            bool live = IsDeckHeard(deck);
            NoteDeckTouched();
            if (!_mixer.TryApply(MixerCommand.PercGain(++_commandId, deck, gain)))
                return false;
            if (live && System.Math.Abs(gain - 1f) > 0.04f)
                _coachStemsMoved = true;
            PushGains();
            return true;
        }

        /// <summary>Client API: music stem trim 0..1 (multiplies deck gain).</summary>
        public bool SetMusic(DeckId deck, float gain)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Stems)
                return false;
            bool live = IsDeckHeard(deck);
            NoteDeckTouched();
            if (!_mixer.TryApply(MixerCommand.MusicGain(++_commandId, deck, gain)))
                return false;
            if (live && System.Math.Abs(gain - 1f) > 0.04f)
                _coachStemsMoved = true;
            PushGains();
            return true;
        }

        /// <summary>Client API: line channel fader 0..1 (multiplies deck gain).</summary>
        public bool SetLine(DeckId deck, float gain)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Stems)
                return false;
            bool live = IsDeckHeard(deck);
            NoteDeckTouched();
            if (!_mixer.TryApply(MixerCommand.LineGain(++_commandId, deck, gain)))
                return false;
            if (live && System.Math.Abs(gain - 1f) > 0.04f)
                _coachStemsMoved = true;
            PushGains();
            return true;
        }

        /// <summary>Client API: schedule boundary 1|2|4|8 bars for the deck.</summary>
        public bool SetLoopLength(DeckId deck, LoopLengthMode mode)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Loop)
                return false;
            return _scheduler.TrySetLoopLength(++_commandId, deck, mode);
        }

        public bool SetLoopLengthBars(DeckId deck, int bars)
        {
            if (!_ready || _paused || _deckLock == null || !_deckLock.Kit.Loop)
                return false;
            return _scheduler.TrySetLoopLengthBars(++_commandId, deck, bars);
        }

        private void ToggleLoop(DeckId deck)
        {
            NoteDeckTouched();
            LoopLengthMode next = LoopLength.Next(_scheduler.GetLoopLength(deck));
            if (!SetLoopLength(deck, next))
                return;
            _coachLoopEngaged = true;
            int bars = LoopLength.ToBars(next);
            SetMessage(bars == 8
                ? deck + Locale.Pick(": exit loop on a bar boundary.", ": выход из петли на границе такта.")
                : deck + Locale.Pick(": loop ", ": петля ") + bars.ToString(CultureInfo.InvariantCulture)
                    + Locale.Pick(" bars, on a bar boundary.", " такта, на границе такта."));
        }

        private DeckMixer.ProgramMix ReadProgram()
        {
            double now = _time.Now;
            double beat = (now - _clock.Origin) / _clock.BeatDuration;
            return _mixer.DescribeProgram(!_paused && IsAudible(DeckId.A), !_paused && IsAudible(DeckId.B),
                now, _backend.IsShortLoopActive(DeckId.A), _backend.IsShortLoopActive(DeckId.B),
                beat - System.Math.Floor(beat));
        }

        private void PushGains()
        {
            DeckMixer.ProgramMix program = ReadProgram();
            _backend.SetProgram(DeckId.A, program.A);
            _backend.SetProgram(DeckId.B, program.B);
        }

        private void RefreshLoopBoundaries()
        {
            int a = _scheduler.GetLoopLengthBars(DeckId.A);
            int b = _scheduler.GetLoopLengthBars(DeckId.B);
            _wrappedA = _backend.TickLoop(DeckId.A, a < 8 ? a * _clock.BarDuration : 0d, _clock.BarDuration);
            _wrappedB = _backend.TickLoop(DeckId.B, b < 8 ? b * _clock.BarDuration : 0d, _clock.BarDuration);
        }

        private void ReadScore()
        {
            MixSnapshot sample = Sample();
            if (_alignJudge)
            {
                _judge = new SetJudge(_clock);
                BindNightHands();
                _crowd.Reset();
                if (_act1 != null)
                    _judge.BeginNextSet(_act1.CurrentClub.InitialHype);
                _alignJudge = false;
                ClearScoreLine();
                ResetPrepState();
            }

            bool performing = _act1 != null && _act1.Readout.Phase == RunPhase.Performing;
            if (performing)
                TickDeckDepthBeforeAct1(sample);

            if (_act1 != null)
                _act1.Tick(sample);

            if (!performing || !_ready)
            {
                if (_act1 == null || _act1.Readout.Phase != RunPhase.Performing)
                    ClearScoreLine();
                return;
            }

            // UI and choreography consume the SAME accepted events as the campaign.
            // A second judge forgets cue history and can display a different score after resume.
            int count = _act1.LastMixCount;
            _crowd.Apply(_act1.ArcMotion);
            int frameImpulse = -1;
            BoothReaction reaction = BoothReaction.None;
            for (int i = 0; i < count; i++)
            {
                ScoreChange change = _act1.LastMixChange(i);
                _lastScoreKind = change.Kind.ToString();
                if (change.Kind == ScoreKind.CleanTransition)
                {
                    _lastCleanTransitionId = change.Id ?? "";
                    DeckId incoming = sample.GainB > sample.GainA ? DeckId.B : DeckId.A;
                    _cleanPrepEligible = _prepared[(int)incoming] != null
                        && _prepared[(int)incoming] == _rack.Loaded(incoming);
                    _prepared[(int)incoming] = null;
                }

                switch (change.Kind)
                {
                    case ScoreKind.FilterPhrase: reaction = BoothReaction.Filter; break;
                    case ScoreKind.LineLift:
                    case ScoreKind.StemPunch: reaction = BoothReaction.Stems; break;
                    case ScoreKind.LoopSnap: reaction = BoothReaction.Loop; break;
                    case ScoreKind.CleanTransition:
                        if (change.HardCut) reaction = BoothReaction.Cut;
                        break;
                }
                int impulse = change.Response == FloorResponse.Voice.Worn ? -1
                    : change.Response == FloorResponse.Voice.Familiar ? 1 : ImpulseOf(change.Kind);
                if (impulse > frameImpulse)
                    frameImpulse = impulse;
                string note = HeardNote(change, Note(change));
                if (note.Length > 0) SetScoreLine(note, HeardCue(change, CueOf(change.Kind)));
            }

            if (frameImpulse >= 0)
            {
                _crowdImpulse = frameImpulse;
                _reaction = reaction;
                _impulseBeatsLeft = ImpulseHoldBeats;
            }

            if (_act1.Readout.Phase != RunPhase.Performing)
                ClearScoreLine();
        }

        /// <summary>
        /// Cue / presence / club requests → ApplyDeckReactions before Act1.Tick (DJ-103 path).
        /// </summary>
        private void TickDeckDepthBeforeAct1(MixSnapshot sample)
        {
            MusicPosition position = _clock.GetPosition(sample.AudioTime);
            int phrase = position.Phrase;
            bool cueB = !_cueBSubmitted && IsCueReady(DeckId.B);
            bool deadAir = _presence.Tick(sample, _clock.BeatDuration);

            if (_requests != null)
            {
                _requests.Tick(_deckLock.Kit.Cue, phrase);
                if (_requests.IsActive && !_scoreLine)
                    SetMessage(Locale.Pick("Club: prep B (CueReady).", "Клуб: подготовь B (кью)."));

                DeckReactionCues cues = _requests.BuildCues(
                    phrase,
                    cueB,
                    deadAir,
                    false,
                    _cleanPrepEligible,
                    _lastCleanTransitionId);
                _act1.ApplyDeckReactions(sample, cues, out bool honored, out bool prepped);
                _cleanPrepEligible = false;
                if (honored || prepped)
                {
                    if (honored)
                        _cueBSubmitted = true;
                    ScoreChange change = _act1.LastCueChange;
                    bool quiet = change.Response == FloorResponse.Voice.Worn || change.Response == FloorResponse.Voice.Familiar;
                    if (!quiet) ApplyCrowdImpulse(change.Kind);
                    else
                    {
                        _crowdImpulse = change.Response == FloorResponse.Voice.Familiar ? 1 : 0;
                        _impulseBeatsLeft = 1;
                    }
                    _reaction = quiet ? BoothReaction.None : BoothReaction.Cue;
                    string note = prepped ? Locale.Pick("Prepared transition.", "Переход с кью.")
                        : Locale.Pick("Cue request met.", "Зал услышал кью.");
                    SetScoreLine(HeardNote(change, note), HeardCue(change, HallCue.Clean));
                }
            }
        }

        private bool IsCueReady(DeckId deck)
        {
            return _prepared[(int)deck] != null && _prepared[(int)deck] == _rack.Loaded(deck) && IsWaitingDeck(deck);
        }

        private void ResetPrepState()
        {
            System.Array.Clear(_prepared, 0, _prepared.Length);
            _cueBSubmitted = false;
            _reaction = BoothReaction.None;
            _phraseLoad.Reset();
            _barCueA = null;
            _barCueB = null;
            _barCueAfterA = int.MinValue;
            _barCueAfterB = int.MinValue;
            _roomKnows = false;
            _presence.Reset();
            if (_requests != null)
                _requests.Reset();
            _lastScoreKind = "";
            _lastCleanTransitionId = "";
            _cleanPrepEligible = false;
            _crowdImpulse = 0;
            _impulseBeatsLeft = 0;
            _impulsePrevBeat = -1;
            _wasAudibleA = false;
            _wasAudibleB = false;
        }

        private void OnRunAction()
        {
            if (_act1 == null || _betweenClub)
                return;

            switch (_act1.Readout.Phase)
            {
                case RunPhase.PreClub:
                    if (_clubStory != null && _clubStory.IsOpen)
                        return;
                    if (StarterPreloadOwnsTheClock())
                        return;
                    _act1.BeginClub();
                    _alignJudge = true;
                    SetMessage(CampaignCatalog.DisplayName(_act1.CurrentClub.Id) + Locale.Pick(" — set started.", " — сет начат."));
                    break;
                case RunPhase.Result:
                    LeaveWonClubForDay();
                    break;
                case RunPhase.Reward:
                    OpenDayAfterTrack();
                    break;
                case RunPhase.FinalResult:
                    if (_act1.Readout.Outcome == SetOutcome.Win)
                        OpenDayAfterClear();
                    else
                        RestartRun();
                    break;
            }
        }

        /// <summary>
        /// Story beat on every PreClub door — cast dialogue before the set can start.
        /// </summary>
        private void TryShowClubStory()
        {
            if (_act1 == null || _hud == null)
                return;
            if (_act1.Readout.Phase != RunPhase.PreClub)
                return;
            if (GameObject.Find(DayHubOverlay.CanvasName) != null)
                return;
            if (_doorStoryRead == _act1.Readout.ClubIndex)
                return;
            if (_storyClubIndex == _act1.Readout.ClubIndex && _clubStory != null && _clubStory.IsOpen)
                return;

            Transform root = _hud.OverlayRoot;
            if (root == null)
                return;

            Transform existing = root.Find("StoryBeatPanel");
            if (existing != null)
                Object.Destroy(existing.gameObject);

            Act1Readout readout = _act1.Readout;
            StoryBeat beat = CampaignStory.ForClubEntry(readout.ClubId, readout.ClubIndex, readout.IsBoss);
            if (beat.IsEmpty)
                return;

            _storyClubIndex = readout.ClubIndex;
            _clubStory = new StoryBeatPanel(
                root,
                new[] { beat },
                () => { _clubStory = null; },
                readout.IsBoss ? Locale.Pick("BOSS STORY", "ИСТОРИЯ БОССА") : Locale.Pick("CLUB STORY", "ИСТОРИЯ КЛУБА"));
            SetMessage(CampaignCatalog.DisplayName(readout.ClubId) + Locale.Pick(" — story.", " — история."));
        }

        private void RestartRun()
        {
            if (_act1 == null || _act1.Readout.Phase != RunPhase.FinalResult)
                return;

            PersistFinalResult();
            SettleFinishedNight();
            _betweenClub = false;
            _doorStoryRead = -1;
            _clubStory = null;
            DayHubOverlay.DismissBetween();
            DestroyOverlayChild("StoryBeatPanel");
            DestroyOverlayChild("AlleyWalk");
            _envelopeNote = "";
            _runSeed = FreshSeed();
            _act1.Reset(_runSeed);
            RefreshClubRecords();
            Resources.UnloadUnusedAssets();
            _requests = new ClubRequestDirector(_runSeed);
            _alignJudge = true;
            ResetDeckToOpening();
            ResetPrepState();
            _lastPhase = _act1.Readout.Phase;
            _storyClubIndex = -1;
            SaveOpenRun();
            WearShopDeck();
            SetMessage(Locale.Pick("New Act1 run.", "Новая ночь акта I."));
            TryShowClubStory();
        }

        private void TrackNightEconomy()
        {
            if (_act1 == null)
                return;

            RunPhase phase = _act1.Readout.Phase;
            bool paying = phase == RunPhase.Result || phase == RunPhase.FinalResult;
            if (!paying)
                _envelopeNote = "";

            if (_lastPhase == RunPhase.Performing && paying)
            {
                ClaimFinishedGig();
                ResetDeckToOpening();
            }

            NoteHubBirth(phase);

            if (phase == RunPhase.FinalResult && _lastPhase != RunPhase.FinalResult)
            {
                PersistFinalResult();
                SettleFinishedNight();
            }
            else if (phase != _lastPhase)
                SaveOpenRun();

            if (phase != _lastPhase)
                GamelyPlatform.Playing(phase == RunPhase.Performing && !_paused);
            if (_lastPhase == RunPhase.Performing && paying)
                GamelyPlatform.AfterSet();
            _lastPhase = phase;
        }

        /// <summary>
        /// First finished club opens the basement. Later clubs already have it open.
        /// </summary>
        private void NoteHubBirth(RunPhase phase)
        {
            if (phase != RunPhase.Result && phase != RunPhase.FinalResult)
                return;
            if (_lastPhase == phase)
                return;

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;
            if (!new MetaProfile(save.Document).TryUnlockHub())
                return;

            save.Flush(SaveFlushTrigger.MetaWalletChanged);
        }

        /// <summary>
        /// Won club stays on the booth long enough to pick a track.
        /// The day button comes after that pick. Bosses grant their record and still offer a card.
        /// </summary>
        private void LeaveWonClubForDay()
        {
            if (_act1 == null || _betweenClub)
                return;

            BookHubDay(openReward: true);
        }

        /// <summary>
        /// TryUnlockHub, one club-day, and a resume checkpoint.
        /// Ordinary wins also Continue into Reward so the track cards appear.
        /// </summary>
        private void BookHubDay(bool openReward)
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document != null)
            {
                var profile = new MetaProfile(save.Document);
                bool opened = profile.TryUnlockHub();
                bool day = profile.BeginClubDay(CurrentRunId, _act1.Readout.ClubIndex);
                if (opened || day)
                    save.Flush(SaveFlushTrigger.MetaWalletChanged);
            }

            if (openReward && _act1.Readout.Outcome == SetOutcome.Win)
                _act1.Continue();

            RunCheckpoint checkpoint = _act1.CaptureCheckpoint(WornDeckId());
            if (checkpoint.CanResume)
                save.SaveRunCheckpoint(checkpoint, true);
        }

        private void WearShopDeck()
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            _deckLock = RunDeckLock.ForVisit(save.Document, WornDeckId());
            if (_coach == null) _coachGateChecked = false;
            if (_hud != null)
            {
                _hud.ApplyDeckKit(_deckLock.Kit);
                _hud.SetWornConsole(ConsoleTitle(WornDeckId()));
            }

            BindNightHands();
        }

        private void BindNightHands()
        {
            if (_act1 == null || _deckLock == null)
                return;
            _act1.BindHands(_deckLock.Kit);
            _judge?.BindHands(_deckLock.Kit);
            ApplyWornCircuit();
        }

        private void ApplyWornCircuit()
        {
            if (_mixer == null) return;
            ConsoleCircuit next = ConsoleVoice.For(_deckLock != null ? _deckLock.DeckId : "");
            if (next != _mixer.Circuit) _mixer.CancelArticulation();
            _mixer.Circuit = next;
        }

        private void DestroyOverlayChild(string name)
        {
            if (_hud == null || _hud.OverlayRoot == null || string.IsNullOrEmpty(name))
                return;
            Transform child = _hud.OverlayRoot.Find(name);
            if (child == null)
                return;
            child.gameObject.SetActive(false);
            Object.Destroy(child.gameObject);
        }

        private string CurrentRunId
        {
            get { return _runSeed.ToString(CultureInfo.InvariantCulture); }
        }

        private void ClaimFinishedGig()
        {
            if (_act1 == null)
                return;

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            Act1Readout readout = _act1.Readout;
            int coins;
            if (!new MetaProfile(save.Document).TryClaimGig(
                    CurrentRunId,
                    readout.ClubIndex,
                    readout.Outcome,
                    (int)System.Math.Floor(readout.Hype),
                    out coins))
                return;

            save.Flush(SaveFlushTrigger.MetaWalletChanged);
            _envelopeNote = Locale.Pick("Envelope +", "Конверт +") + coins.ToString(CultureInfo.InvariantCulture);
        }

        private void SettleFinishedNight()
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;
            if (new MetaProfile(save.Document).SettleNight(CurrentRunId))
                save.Flush(SaveFlushTrigger.MetaWalletChanged);
        }

        private void PersistFinalResult()
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null || _act1 == null)
                return;

            bool clearedCheckpoint = save.Document.HasResumableCheckpoint;
            if (clearedCheckpoint)
                save.Document.ClearCheckpoint();

            SaveFlushTrigger[] triggers = Act1SaveSync.Apply(save.Document, _act1);
            if (triggers != null && triggers.Length > 0)
            {
                // One disk write covers meta unlock and/or best-rep raise (and cleared checkpoint).
                save.Flush(triggers[0]);
                return;
            }

            if (clearedCheckpoint)
                save.Flush(SaveFlushTrigger.RunCheckpointChanged);
        }

        private void TogglePauseMenu()
        {
            if (_act1 != null && _act1.Readout.Phase == RunPhase.FinalResult)
                return;

            if (_paused)
                ClosePauseMenu();
            else
                OpenPauseMenu();
        }

        private void OpenPauseMenu()
        {
            if (_paused || _hud == null || _hud.OverlayRoot == null)
                return;
            if (_hud.OverlayRoot.Find("PauseMenuPanel") != null)
                return;

            _paused = true;
            GamelyPlatform.Playing(false);
            AudioListener.pause = true;
            _pauseMenu = new PauseMenuPanel(
                _hud.OverlayRoot,
                ClosePauseMenu,
                SaveRunFromPause,
                ReturnToMainMenuFromPause);
            if (_act1 != null)
                _pauseMenu.SetStatus(_act1.CaptureCheckpoint(WornDeckId()).PlaceLine());
            _pauseMenu.SetHandsHelp(HandsHelp(_deckLock.Kit));
            BindConsoleMenu();
        }

        private void ClosePauseMenu()
        {
            _paused = false;
            GamelyPlatform.Playing(_act1 != null && _act1.Readout.Phase == RunPhase.Performing);
            AudioListener.pause = false;
            if (_pauseMenu != null)
            {
                _pauseMenu.Destroy();
                _pauseMenu = null;
            }
        }

        private void SaveRunFromPause()
        {
            if (_act1 == null)
                return;

            RunCheckpoint checkpoint = _act1.CaptureCheckpoint(WornDeckId());
            if (!checkpoint.CanResume)
            {
                if (_pauseMenu != null)
                    _pauseMenu.SetStatus(Locale.Pick("Cannot save this screen", "Этот экран не сохранить"));
                return;
            }

            GameSaveService.Ensure().SaveRunCheckpoint(checkpoint, true);
            if (_pauseMenu != null)
                _pauseMenu.SetStatus(Locale.Pick("Saved · ", "Сохранено · ") + checkpoint.PlaceLine());
        }

        private string WornDeckId()
        {
            return _deckLock != null ? _deckLock.DeckId : "";
        }

        /// <summary>Mixer body, not a deck. The pause menu then wears a console onto this slot.</summary>
        private void SelectConsole()
        {
            _consoleChosen = true;
            if (_hud != null)
                _hud.SetConsoleSelected(true);
            SetMessage(Locale.Pick(
                "Console selected. Open pause and wear one you own.",
                "Пульт выбран. В паузе надень купленный."));
        }

        /// <summary>A deck control drops the mixer selection so the menu does not wear onto a deck.</summary>
        private void NoteDeckTouched()
        {
            if (!_consoleChosen)
                return;
            _consoleChosen = false;
            if (_hud != null)
                _hud.SetConsoleSelected(false);
        }

        /// <summary>
        /// Level is over. Platters, fader, filters, loops, and bass go back to the opening booth.
        /// The worn console stays.
        /// </summary>
        private void ResetDeckToOpening()
        {
            if (_backend != null)
            {
                _backend.CutNow(DeckId.A);
                _backend.CutNow(DeckId.B);
            }

            if (_scheduler != null)
            {
                _scheduler.MarkStopped(DeckId.A);
                _scheduler.MarkStopped(DeckId.B);
                _scheduler.TrySetLoopLength(++_commandId, DeckId.A, LoopLengthMode.Phrase8);
                _scheduler.TrySetLoopLength(++_commandId, DeckId.B, LoopLengthMode.Phrase8);
            }

            if (_rack != null)
                _rack.Clear();

            _mixer = new DeckMixer();
            ApplyWornCircuit();
            _selected = DeckId.A;
            _armed = DeckId.A;
            _consoleChosen = false;
            _wasAudibleA = false;
            _wasAudibleB = false;
            ResetPrepState();
            if (_hud != null)
            {
                _hud.SetConsoleSelected(false);
                _hud.SetCrossfader(0f);
            }

            PushGains();
        }

        private static string HandsHelp(DeckKit kit)
        {
            string help = Locale.Pick("Q/P play · A/L low · arrows blend · Shift fine",
                "Q/P старт · A/L низ · стрелки сводят · Shift точнее");
            if (kit.Filter) help += Locale.Pick(" · F/G,H/J filter", " · F/G,H/J фильтр");
            if (kit.Stems) help += Locale.Pick("\nTab selects · Y/U/I drums/music/line", "\nTab дека · Y/U/I удар/музыка/линия");
            if (kit.Loop) help += Locale.Pick(" · Z/M loop", " · Z/M петля");
            if (kit.Cue) help += Locale.Pick(" · C cue", " · C кью");
            if (kit.HardCut) help += Locale.Pick(" · X cut", " · X срез");
            return help;
        }

        private void BindConsoleMenu()
        {
            if (_pauseMenu == null)
                return;

            var ids = new List<string>();
            var titles = new List<string>();
            CollectOwnedConsoles(ids, titles);
            _pauseMenu.SetConsoles(ids.ToArray(), titles.ToArray(), WornDeckId(), EquipChosenConsole);
        }

        private void EquipChosenConsole(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;
            if (!new MetaProfile(save.Document).TryEquip(id))
                return;

            save.Flush(SaveFlushTrigger.MetaWalletChanged);
            _deckLock = RunDeckLock.ForVisit(save.Document, null);
            BindNightHands();
            if (_hud != null)
            {
                _hud.ApplyDeckKit(_deckLock.Kit);
                _hud.SetWornConsole(ConsoleTitle(_deckLock.DeckId));
            }
            if (_pauseMenu != null)
                _pauseMenu.SetStatus(Locale.Pick("On the booth: ", "На пульте: ") + ConsoleTitle(id));
            BindConsoleMenu();
        }

        private static void CollectOwnedConsoles(List<string> ids, List<string> titles)
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            var profile = new MetaProfile(save.Document);
            string[] order =
            {
                DeckCatalog.StarterId,
                DeckCatalog.FilterId,
                DeckCatalog.StemsId,
                DeckCatalog.LoopId,
                DeckCatalog.CueId,
                DeckCatalog.HardCutId
            };
            for (int i = 0; i < order.Length; i++)
            {
                if (!profile.Owns(order[i]))
                    continue;
                ids.Add(order[i]);
                titles.Add(ConsoleTitle(order[i]));
            }
        }

        private static string ConsoleTitle(string id) => DeckCatalog.DisplayName(id);

        /// <summary>
        /// Writes the open night: club index, phase, and the deck worn in this run.
        /// A finished night stays cleared.
        /// </summary>
        private void SaveOpenRun()
        {
            if (_act1 == null)
                return;

            RunCheckpoint checkpoint = _act1.CaptureCheckpoint(WornDeckId());
            if (!checkpoint.CanResume)
                return;

            GameSaveService.Ensure().SaveRunCheckpoint(checkpoint);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveOpenRun();
        }

        private void OnApplicationQuit()
        {
            SaveOpenRun();
        }

        private void ReturnToMainMenuFromPause()
        {
            SaveRunFromPause();
            ClosePauseMenu();
            SceneManager.LoadScene(ShellScenes.MainMenu);
        }

        private int FreshSeed()
        {
            _seedSalt++;
            int seed = System.Environment.TickCount;
            if (seed == int.MinValue)
                seed = 1;
            seed ^= _seedSalt * 397;
            if (seed == 0)
                seed = _seedSalt;
            return seed;
        }

        /// <summary>
        /// Track id of the audible deck winning the fader. Same gain test as <see cref="Sample"/>.
        /// Empty when nothing is audible, or that deck has no record. Tie goes to B.
        /// </summary>
        private string DominantAudibleTrackId(DeckMixer.ProgramMix program)
        {
            if (!TryProgramLead(program, out DeckId side)) return "";
            TrackDefinition track = _rack.Loaded(side);
            return track == null ? "" : track.Id;
        }

        private static bool TryProgramLead(DeckMixer.ProgramMix program, out DeckId side)
        {
            double a = program.A.Weight, b = program.B.Weight;
            side = b >= a ? DeckId.B : DeckId.A;
            return System.Math.Max(a, b) >= FloorResponse.MinimumProgramGain;
        }

        private static bool DominantLowAudible(DeckMixer.ProgramMix program)
        {
            return TryProgramLead(program, out DeckId side) && program.For(side).AudibleLow > 0.02d;
        }

        private MixSnapshot Sample()
        {
            bool audibleA = IsAudible(DeckId.A);
            bool audibleB = IsAudible(DeckId.B);
            bool startA = audibleA && !_wasAudibleA;
            bool startB = audibleB && !_wasAudibleB;
            _wasAudibleA = audibleA;
            _wasAudibleB = audibleB;
            TrackDefinition trackA = _rack.Loaded(DeckId.A);
            TrackDefinition trackB = _rack.Loaded(DeckId.B);
            // Each platter reports its own 1/2/4/8. Keeping only Half4 and folding
            // Bars1 and Bars2 into DefaultLoopBars (8) hid those loops from
            // MixerExpressionDetector, which scores a loop only when LoopBars != 8.
            int loopA = _scheduler.GetLoopLengthBars(DeckId.A);
            int loopB = _scheduler.GetLoopLengthBars(DeckId.B);
            DeckMixer.ProgramMix program = ReadProgram();
            bool clubMatch = true;
            _roomKnows = false;
            if (_act1 != null)
            {
                string clubId = _act1.Readout.ClubId;
                if (!string.IsNullOrEmpty(clubId))
                {
                    if (!TryProgramLead(program, out DeckId side))
                        clubMatch = false;
                    else
                    {
                        TrackDefinition dominant = side == DeckId.B ? trackB : trackA;
                        clubMatch = RoomDemand.GenreFits(clubId, dominant == null ? "" : dominant.Genre);
                        _roomKnows = clubMatch;
                    }
                }
            }

            return new MixSnapshot(
                _time.Now,
                _paused,
                audibleA,
                audibleB,
                program.A.Gain,
                program.B.Gain,
                program.A.AudibleLow,
                program.B.AudibleLow,
                trackA == null ? "" : trackA.Id,
                trackB == null ? "" : trackB.Id,
                clubMatch,
                _mixer.FilterAmount(DeckId.A),
                _mixer.FilterAmount(DeckId.B),
                _mixer.PercTrim(DeckId.A),
                _mixer.PercTrim(DeckId.B),
                _mixer.MusicTrim(DeckId.A),
                _mixer.MusicTrim(DeckId.B),
                loopA,
                loopB,
                startA,
                startB,
                _mixer.LineGain(DeckId.A),
                _mixer.LineGain(DeckId.B),
                _wrappedA,
                _wrappedB,
                program.A,
                program.B);
        }

        private bool IsDeckBHeard()
        {
            return IsDeckHeard(DeckId.B);
        }

        private bool IsDeckHeard(DeckId deck)
        {
            return _mixer != null && ReadProgram().For(deck).Weight >= DeckActionDetector.AudibleGain;
        }

        private bool IsAudible(DeckId deck)
        {
            if (!_backend.IsRunning(deck))
                return false;
            if (!_scheduler.TryGetStart(deck, out double start))
                return false;
            return _time.Now + 1e-4d >= start;
        }

        private void OnPickReward(string id)
        {
            if (_betweenClub)
                return;
            if (_act1 == null || _act1.Readout.Phase != RunPhase.Reward)
                return;
            if (!_act1.ChooseTrack(id))
                return;

            string name = TrackTitle(id);
            SetMessage(Locale.Pick("In crate: ", "В ящике: ") + name + ". " + Locale.Pick("To the day.", "В день."));
        }

        /// <summary>
        /// Track is in the crate. Open the next club under a checkpoint, then the day street.
        /// The booth door on that street resumes the club.
        /// </summary>
        private void OpenDayAfterTrack()
        {
            if (_act1 == null || _betweenClub)
                return;
            if (_act1.Readout.Phase != RunPhase.Reward)
                return;
            if (string.IsNullOrEmpty(_act1.Readout.ChosenTrackId))
                return;
            if (!_act1.AdvanceFromReward())
                return;

            RefreshClubRecords();
            Resources.UnloadUnusedAssets();
            WearShopDeck();
            RunCheckpoint checkpoint = _act1.CaptureCheckpoint(WornDeckId());
            if (checkpoint.CanResume)
                GameSaveService.Ensure().SaveRunCheckpoint(checkpoint, true);
            DayHubOverlay.ReopenAtCenter();
        }

        /// <summary>
        /// The night is won. The day street opens and does not start another club.
        /// </summary>
        private void OpenDayAfterClear()
        {
            DayHubOverlay.ReopenAtCenter();
        }

        private static int CueOf(ScoreKind kind)
        {
            if (kind == ScoreKind.CleanTransition
                || kind == ScoreKind.CleanPrepTransition
                || kind == ScoreKind.CueReadyHonor
                || kind == ScoreKind.FilterPhrase
                || kind == ScoreKind.PhraseStart
                || kind == ScoreKind.BassHandoff
                || kind == ScoreKind.LineLift
                || kind == ScoreKind.StemPunch
                || kind == ScoreKind.LoopSnap)
                return HallCue.Clean;
            if (kind == ScoreKind.Drop)
                return HallCue.Drop;
            if (kind == ScoreKind.BassConflict
                || kind == ScoreKind.StaleGroove
                || kind == ScoreKind.Fuss
                || kind == ScoreKind.MissedTransition
                || kind == ScoreKind.LateLoad
                || kind == ScoreKind.DeadAir
                || kind == ScoreKind.HotSwapFumble)
                return HallCue.Fault;
            return HallCue.None;
        }

        private static int HeardCue(ScoreChange change, int ordinary)
        {
            return change.Response == FloorResponse.Voice.Worn || change.Response == FloorResponse.Voice.Familiar
                ? HallCue.None : ordinary;
        }

        private static string HeardNote(ScoreChange change, string ordinary)
        {
            switch (change.Response)
            {
                case FloorResponse.Voice.Worn:
                    return Locale.Pick("The floor knows this one. Change the sound.", "Зал знает этот ход. Смени звучание.");
                case FloorResponse.Voice.Familiar:
                    return Locale.Pick("Same sound: the crowd only nods.", "Тот же звук: зал лишь кивает.");
                case FloorResponse.Voice.Pressing:
                    return Locale.Pick("Record perk +3 · ", "Бонус пластинки +3 · ") + ordinary;
                case FloorResponse.Voice.Contrast:
                    return Locale.Pick("They heard the contrast +2.", "Зал услышал контраст +2.");
                default: return ordinary;
            }
        }

        private static string Note(ScoreChange change)
        {
            switch (change.Kind)
            {
                case ScoreKind.CleanTransition:
                    return change.HardCut
                        ? Locale.Pick("Hard cut.", "Жёсткий срез.")
                        : Locale.Pick("Clean transition.", "Чистый переход.");
                case ScoreKind.MissedTransition:
                    return Locale.Pick("Transition missed.", "Переход сорван.");
                case ScoreKind.Drop:
                    return Locale.Pick("Drop.", "Дроп.");
                case ScoreKind.BassConflict:
                    return Locale.Pick("Double bass.", "Двойной бас.");
                case ScoreKind.Fuss:
                    return Locale.Pick("Fuss.", "Суета.");
                case ScoreKind.StaleGroove:
                    return Locale.Pick("Floor cooling.", "Пол стынет.");
                case ScoreKind.PhraseDecay:
                    return "";
                case ScoreKind.CueReadyHonor:
                    return Locale.Pick("Ready.", "Готов.");
                case ScoreKind.LateLoad:
                    return Locale.Pick("Late load.", "Поздняя загрузка.");
                case ScoreKind.DeadAir:
                    return Locale.Pick("Dead air.", "Тишина.");
                case ScoreKind.HotSwapFumble:
                    return Locale.Pick("Hot-swap fumble.", "Срыв смены.");
                case ScoreKind.CleanPrepTransition:
                    return Locale.Pick("Clean prep.", "Чистая подготовка.");
                case ScoreKind.FilterPhrase:
                    return Locale.Pick("Filter into phrase.", "Фильтр в фразу.");
                case ScoreKind.PhraseStart:
                    return Locale.Pick("Phrase start.", "Старт фразы.");
                case ScoreKind.BassHandoff:
                    return Locale.Pick("Bass handoff.", "Передача баса.");
                case ScoreKind.LineLift:
                    return Locale.Pick("Line up.", "Линия вверх.");
                case ScoreKind.StemPunch:
                    return Locale.Pick("Stem punch.", "Удар полосы.");
                case ScoreKind.LoopSnap:
                    return Locale.Pick("Loop on boundary.", "Петля на границе.");
                default:
                    return "";
            }
        }

        private void SetMessage(string value)
        {
            _line = value;
            _scoreLine = false;
            _hallCue = HallCue.None;
        }

        private void SetScoreLine(string value, int cue)
        {
            unchecked { _feedbackSerial++; }
            _line = value;
            _scoreLine = true;
            _hallCue = cue;
        }

        private void ClearScoreLine()
        {
            if (!_scoreLine)
                return;
            _line = "";
            _scoreLine = false;
            _hallCue = HallCue.None;
            if (_impulseBeatsLeft <= 0)
                _crowdImpulse = 0;
        }
    }
}
