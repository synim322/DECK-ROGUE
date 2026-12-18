using System;
using System.Collections;
using System.IO;
using DeckRogue.Core;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Audio
{
    /// <summary>
    /// Paints the live booth and hall, then writes PNGs. Added only by ClubShotBatch.
    /// It is not in a shipped scene.
    /// </summary>
    public sealed class ClubShotDriver : MonoBehaviour
    {
        private const int Width = 1920;
        private const int Height = 1080;

        private struct Shot
        {
            public string File;
            public string ClubId;
            public int ClubIndex;
            public bool Boss;
            public int Heads;
            public int Hype;
            public DeckKit Kit;
            public string Console;
            public string TrackA;
            public string NameA;
            public string DetailA;
            public string NameB;
            public string DetailB;
            public bool PlayB;
            public bool QueueB;
            public float Fader;
            public bool BassA;
            public bool BassB;
            public string Dominant;
            public float Aisle;
            public int Impulse;
            public bool CueB;
            public string LoopA;
            public float MusicA;
        }

        private IEnumerator Start()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_shots", "live"));
            Directory.CreateDirectory(dir);
            Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
            yield return null;
            Debug.Log("CLUB_SHOTS_DIR " + dir + " screen " + Screen.width + "x" + Screen.height);
            yield return StartCoroutine(Run(dir));
        }

        private IEnumerator Run(string dir)
        {

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObject = new GameObject("ShotCamera");
                cam = camObject.AddComponent<Camera>();
                camObject.tag = "MainCamera";
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.102f, 0.094f, 0.188f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 30f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.allowMSAA = false;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = Width / (float)Height;

            BoothHud hud = new BoothHud(
                cam.transform,
                Nop, Nop, Nop, Nop,
                _ => { },
                Nop, Nop, Nop, Nop,
                Nop, _ => { });

            Canvas canvas = hud.OverlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 8f;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.matchWidthOrHeight = 0.5f;

            yield return null;
            Canvas.ForceUpdateCanvases();

            Shot[] shots = BuildShots();
            for (int i = 0; i < shots.Length; i++)
            {
                Paint(hud, shots[i]);
                Canvas.ForceUpdateCanvases();
                yield return null;
                cam.Render();
                string path = Path.Combine(dir, shots[i].File);
                WritePng(rt, path);
                Debug.Log("CLUB_SHOT " + path);
            }

            cam.targetTexture = null;
            rt.Release();
            Debug.Log("CLUB_SHOTS_DONE " + shots.Length);
            File.WriteAllText(Path.Combine(dir, "DONE.txt"), shots.Length.ToString());
            Application.Quit();
        }

        private static void Paint(BoothHud hud, Shot shot)
        {
            hud.ApplyDeckKit(shot.Kit);
            hud.SetWornConsole(shot.Console);
            hud.SetCrossfader(shot.Fader);
            hud.Refresh(Frame(shot));
        }

        private static BoothSnapshot Frame(Shot shot)
        {
            int target = (int)Club(shot.ClubId).TargetHype;
            int bars = Club(shot.ClubId).DurationBars;
            int left = bars;
            var snap = new BoothSnapshot
            {
                BeatInBar = 1,
                BarInPhrase = 3,
                PhraseNumber = 4,
                ElapsedSeconds = 40d,
                Hype = shot.Hype,
                Combo = shot.Heads >= 15 ? 3 : 1,
                HasRun = true,
                TargetHype = target,
                Venue = RunChrome.Venue(shot.ClubId),
                ClubLookId = shot.ClubId,
                SetLabel = Locale.Pick("club ", "клуб ")
                    + (shot.ClubIndex + 1).ToString()
                    + "/"
                    + Act1Route.ClubCount.ToString()
                    + (shot.Boss ? Locale.Pick(" · boss", " · босс") : "")
                    + Locale.Pick(" · live", " · эфир"),
                GoalLabel = RunChrome.Act1BriefingGoal(shot.ClubId, shot.ClubIndex, shot.Boss),
                ClockLabel = Locale.Pick("left ", "осталось ") + (left / 60).ToString() + ":" + (left % 60).ToString("00"),
                CrowdHeads = shot.Heads,
                CrowdBand = shot.Heads >= 15 ? 2 : (shot.Heads >= 6 ? 1 : 0),
                CheerIntensity = shot.Heads >= 21 ? 3 : (shot.Heads >= 6 ? 2 : 1),
                CrowdImpulse = shot.Impulse,
                MotionPhase = 1.6f,
                DominantTrackId = shot.Dominant,
                DominantBassHeard = true,
                AisleOccupancy = shot.Aisle,
                BassClash = false,
                HasAct1 = false,
                Cue = HallCue.None,
                SignFlash = false,
                FilterA = shot.Kit.Filter ? 0.22f : 0f,
                FilterB = shot.Kit.Filter ? 0.08f : 0f,
                PercA = 1f,
                PercB = 1f,
                MusicA = shot.MusicA,
                MusicB = 0.7f,
                LineA = 1f,
                LineB = 1f,
                LoopLengthBars = 8,
                CrateLabel = Locale.Pick("CRATE", "ЯЩИК"),
                CrateSlots = "Neon Pulse|Bass Reactor|Afterhours|City Static",
                CueReadyB = shot.CueB,
                A = Deck(shot.TrackA, shot.NameA, shot.DetailA, true, false, shot.BassA, shot.LoopA, true),
                B = Deck("", shot.NameB, shot.DetailB, shot.PlayB, shot.QueueB, shot.BassB, "loop 8", false)
            };
            return snap;
        }

        private static DeckReadout Deck(
            string id,
            string name,
            string detail,
            bool playing,
            bool queued,
            bool bassOn,
            string loop,
            bool selected)
        {
            return new DeckReadout
            {
                TrackName = name ?? "",
                Detail = string.IsNullOrEmpty(detail) ? "" : detail,
                State = playing ? "" : (queued ? Locale.Pick("CUE", "КЬЮ") : ""),
                Loop = loop,
                Playing = playing,
                Queued = queued,
                BassKilled = !bassOn,
                Selected = selected || playing,
                SpinDegrees = playing ? 48f : 0f
            };
        }

        private static Act1ClubDefinition Club(string id)
        {
            if (id == Act1ClubIds.WarehousePulse)
                return Act1ClubDefinition.WarehousePulse;
            if (id == Act1ClubIds.BassFactory)
                return Act1ClubDefinition.BassFactory;
            if (id == Act1ClubIds.TheSignal)
                return Act1ClubDefinition.TheSignal;
            if (id == CampaignClubIds.DreamLounge)
                return Act1ClubDefinition.DreamLounge;
            if (id == CampaignClubIds.RaveDistrict)
                return Act1ClubDefinition.RaveDistrict;
            if (id == CampaignClubIds.ChromePier)
                return Act1ClubDefinition.ChromePier;
            if (id == CampaignClubIds.GlassCathedral)
                return Act1ClubDefinition.GlassCathedral;
            return Act1ClubDefinition.NeonBasement;
        }

        private static Shot[] BuildShots()
        {
            DeckKit starter = DeckKit.For(DeckCatalog.StarterId);
            DeckKit filter = DeckKit.For(DeckCatalog.FilterId);
            DeckKit stems = DeckKit.Union(filter, DeckKit.For(DeckCatalog.StemsId));
            DeckKit loop = DeckKit.Union(stems, DeckKit.For(DeckCatalog.LoopId));
            DeckKit cue = DeckKit.Union(loop, DeckKit.For(DeckCatalog.CueId));
            DeckKit full = DeckKit.Union(cue, DeckKit.For(DeckCatalog.HardCutId));

            return new[]
            {
                new Shot
                {
                    File = "01-neon-starter.png",
                    ClubId = Act1ClubIds.NeonBasement,
                    ClubIndex = 0,
                    Heads = 1,
                    Hype = 14,
                    Kit = starter,
                    Console = Locale.Pick("Rough", "Черновая"),
                    TrackA = "track_neon_pulse",
                    NameA = "Neon Pulse",
                    DetailA = "House",
                    Dominant = "track_neon_pulse",
                    Fader = 0f,
                    BassA = true,
                    Aisle = 1f,
                    Impulse = 1,
                    MusicA = 0.35f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "02-warehouse-six.png",
                    ClubId = Act1ClubIds.WarehousePulse,
                    ClubIndex = 1,
                    Heads = 6,
                    Hype = 36,
                    Kit = filter,
                    Console = Locale.Pick("Cut", "Срез"),
                    TrackA = "track_afterhours",
                    NameA = "Afterhours",
                    DetailA = "Deep House",
                    NameB = "City Static",
                    DetailB = "Electro House",
                    PlayB = true,
                    Fader = 0.72f,
                    BassA = false,
                    BassB = true,
                    Dominant = "track_city_static",
                    Aisle = 0.72f,
                    Impulse = 2,
                    MusicA = 0.4f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "03-factory-giraffe.png",
                    ClubId = Act1ClubIds.BassFactory,
                    ClubIndex = 2,
                    Heads = 15,
                    Hype = 58,
                    Kit = stems,
                    Console = Locale.Pick("Strips", "Полосы"),
                    TrackA = "track_redline_siren",
                    NameA = "Redline Siren",
                    DetailA = "Bass Tech",
                    NameB = "Bass Reactor",
                    DetailB = "Tech House",
                    PlayB = true,
                    Fader = 0.18f,
                    BassA = true,
                    BassB = false,
                    Dominant = "track_redline_siren",
                    Aisle = 0.82f,
                    Impulse = 2,
                    MusicA = 0.85f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "04-lounge-chair.png",
                    ClubId = CampaignClubIds.DreamLounge,
                    ClubIndex = 4,
                    Heads = 3,
                    Hype = 24,
                    Kit = filter,
                    Console = Locale.Pick("Cut", "Срез"),
                    TrackA = "track_amber_bloom",
                    NameA = "Amber Bloom",
                    DetailA = "Deep House",
                    NameB = "Afterhours",
                    DetailB = "Deep House",
                    PlayB = true,
                    Fader = 0.2f,
                    BassA = true,
                    BassB = false,
                    Dominant = "track_amber_bloom",
                    Aisle = 0.7f,
                    Impulse = 1,
                    MusicA = 0.55f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "05-cathedral-lamps.png",
                    ClubId = CampaignClubIds.GlassCathedral,
                    ClubIndex = 8,
                    Heads = 15,
                    Hype = 61,
                    Kit = loop,
                    Console = Locale.Pick("Latch", "Засов"),
                    TrackA = "track_prism_choir",
                    NameA = "Prism Choir",
                    DetailA = "Glass Techno",
                    NameB = "City Static",
                    DetailB = "Electro House",
                    PlayB = true,
                    Fader = 0.22f,
                    BassA = true,
                    BassB = false,
                    Dominant = "track_prism_choir",
                    Aisle = 0.78f,
                    Impulse = 2,
                    MusicA = 0.6f,
                    LoopA = "loop 4"
                },
                new Shot
                {
                    File = "06-pier-courier.png",
                    ClubId = CampaignClubIds.ChromePier,
                    ClubIndex = 6,
                    Heads = 6,
                    Hype = 40,
                    Kit = cue,
                    Console = Locale.Pick("Ear", "Ухо"),
                    TrackA = "track_hardline_yellow",
                    NameA = "Hardline Yellow",
                    DetailA = "Bass Tech",
                    NameB = "Neon Pulse",
                    DetailB = "House",
                    PlayB = true,
                    Fader = 0.24f,
                    BassA = true,
                    BassB = false,
                    Dominant = "track_hardline_yellow",
                    Aisle = 0.76f,
                    Impulse = 2,
                    CueB = true,
                    MusicA = 0.7f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "07-rave-twentyone.png",
                    ClubId = CampaignClubIds.RaveDistrict,
                    ClubIndex = 5,
                    Heads = 21,
                    Hype = 86,
                    Kit = full,
                    Console = Locale.Pick("Knife", "Нож"),
                    TrackA = "track_bass_reactor",
                    NameA = "Bass Reactor",
                    DetailA = "Tech House",
                    NameB = "Afterhours",
                    DetailB = "Deep House",
                    PlayB = true,
                    Fader = 0.58f,
                    BassA = false,
                    BassB = true,
                    Dominant = "track_afterhours",
                    Aisle = 0.58f,
                    Impulse = 3,
                    MusicA = 1f,
                    LoopA = "loop 8"
                },
                new Shot
                {
                    File = "08-the-signal.png",
                    ClubId = Act1ClubIds.TheSignal,
                    ClubIndex = 3,
                    Boss = true,
                    Heads = 6,
                    Hype = 48,
                    Kit = cue,
                    Console = Locale.Pick("Ear", "Ухо"),
                    TrackA = "track_afterhours",
                    NameA = "Afterhours",
                    DetailA = "Deep House",
                    NameB = "Signal Carrier",
                    DetailB = "Industrial",
                    PlayB = false,
                    QueueB = true,
                    Fader = 0.08f,
                    BassA = true,
                    BassB = true,
                    Dominant = "track_afterhours",
                    Aisle = 1f,
                    Impulse = 2,
                    CueB = true,
                    MusicA = 0.45f,
                    LoopA = "loop 8"
                }
            };
        }

        private static void WritePng(RenderTexture rt, string path)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        private static void Nop()
        {
        }
    }
}
