using DeckRogue.Client;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using UnityEngine;
using UnityEngine.UI;

namespace DeckRogue.Audio
{
    /// <summary>
    /// Club visual themes for the 480×168 procedural hall.
    /// Keys match club ids and RunChrome.Venue display names.
    /// </summary>
    public enum ClubTheme
    {
        NeonBasement = 0,
        Warehouse = 1,
        BassFactory = 2,
        TheSignal = 3,
        DreamLounge = 4,
        RaveDistrict = 5,
        ChromePier = 6,
        TheStaticThrone = 7,
        GlassCathedral = 8,
        NightExchange = 9,
        RoofRelay = 10,
        FinalFestival = 11
    }

    public enum HallVisualStage
    {
        Solo = 0,
        Trickle = 1,
        Groove = 2,
        Rave = 3,
        Trash = 4,
        Slump = 5
    }

    /// <summary>
    /// 480×168 point-filtered hall. Twelve rooms: four Act1 floors and eight later clubs.
    /// CrowdHeads 0 keeps the cheer climb Solo → Trickle → Groove → Rave → Trash.
    /// A live set draws 1, 3, 6, 15, or 21 from the arc. Fault does not empty that floor.
    /// Pose, palette, and the room silhouette carry the hit. No full-frame strobes.
    /// </summary>
    public sealed partial class PixelClubView
    {
        private const int Width = 480;
        private const int Height = 168;
        /// <summary>Two bars at 4/4 — temporary cheer after Clean/Drop.</summary>
        private const int CheerBumpBeats = 8;
        /// <summary>Quantize motionPhase so bob steps stay crisp (JRPG, no blur).</summary>
        private const int MotionStepsPerBeat = 4;
        /// <summary>One bar of motion steps. Exit walkers cross the floor in this window.</summary>
        private const int WalkerBarSteps = MotionStepsPerBeat * 4;
        private const int DoorX = Width + 14;

        /// <summary>Palette key → ClubTheme mapping for callers / docs.</summary>
        public static readonly string[] PaletteKeys =
        {
            "NeonBasement",
            "Warehouse",
            "BassFactory",
            "TheSignal",
            "DreamLounge",
            "RaveDistrict",
            "ChromePier",
            "TheStaticThrone",
            "GlassCathedral",
            "NightExchange",
            "RoofRelay",
            "FinalFestival"
        };

        private static readonly int[] PackedX = { 62, 112, 162, 212, 262, 312, 362, 412 };
        private static readonly int[] PeakX =
        {
            48, 78, 108, 138, 168, 198, 228, 258, 288, 318, 348, 378, 408, 438
        };
        private static readonly int[] FrontX = { 72, 132, 192, 252, 312, 372, 432 };
        private static readonly int[] FrontPeakX =
        {
            56, 96, 136, 176, 216, 256, 296, 336, 376, 416
        };
        private static readonly int[] DistrictTrickleX = { 56, 128, 200, 272, 344, 416 };
        private static readonly int[] DistrictPackedX = { 40, 80, 120, 160, 200, 240, 280, 320, 360, 400, 440 };
        private static readonly int[] DistrictPeakX =
        {
            30, 58, 86, 114, 142, 170, 198, 226, 254, 282, 310, 338, 366, 394, 422, 450
        };
        private static readonly int[] DistrictFrontX = { 48, 96, 144, 192, 240, 288, 336, 384, 432 };
        private static readonly int[] DistrictFrontPeakX =
        {
            36, 72, 108, 144, 180, 216, 252, 288, 324, 360, 396, 432
        };
        private static readonly int[] FestivalTrickleX = { 48, 104, 160, 216, 272, 328, 384, 440 };
        private static readonly int[] FestivalPackedX =
        {
            32, 64, 96, 128, 160, 192, 224, 256, 288, 320, 352, 384, 416, 448
        };
        private static readonly int[] FestivalPeakX =
        {
            24, 48, 72, 96, 120, 144, 168, 192, 216, 240, 264, 288, 312, 336, 360, 384, 408, 432
        };
        private static readonly int[] FestivalFrontX =
        {
            32, 70, 108, 146, 184, 222, 260, 298, 336, 374, 412, 450
        };
        private static readonly int[] FestivalFrontPeakX =
        {
            28, 60, 92, 124, 156, 188, 220, 252, 284, 316, 348, 380, 412, 444
        };
        private static readonly int[] SoloX = { 236 };
        private static readonly int[] LadderThreeX = { 72, 236, 408 };
        private static readonly int[] LadderSixX = { 56, 128, 200, 272, 344, 416 };
        private static readonly int[] TrickleX = { 148, 204, 268, 332 };
        private static readonly int[] SlumpX = { 168, 236, 304 };
        private static readonly int[] ConfettiX = { 40, 90, 130, 180, 220, 270, 310, 360, 410, 450 };
        private static readonly int[] ConfettiY = { 48, 70, 58, 88, 64, 96, 52, 80, 60, 74 };
        private static readonly int[] AuraMoteX = { 40, 90, 140, 190, 250, 310, 370, 430 };
        private static readonly int[] AuraMoteY = { 52, 70, 58, 80, 64, 76, 50, 81 };


        private readonly Texture2D _texture;
        private readonly Color32[] _pixels = new Color32[Width * Height];
        private ClubTheme _theme = ClubTheme.NeonBasement;
        private ClubPalette _pal;
        private int _drawnBeat = -1;
        private int _band = -1;
        private int _cue = -1;
        private int _riser = -1;
        private int _intensity = -1;
        private int _impulse = -1;
        private int _population = -1;
        private readonly int[] _soloSlot = { 0 };
        private int _motionStep = -1;
        private bool _signFlash;
        private TrackMood _trackMood = TrackMood.None;
        private TrackMood _drawnMood = TrackMood.None;
        private int _prevBeat = -1;
        private int _bumpBeatsLeft;
        private int _bumpFloor;
        private int _drawnHeads;
        private int _residentHeads;
        private int _exitCount;
        private int _drawnExitCount;
        private int _walkerMotionStep = int.MinValue;
        private bool _drawnBass = true;
        private string _drawnTrack = "";
        private float _drawnAisle = 1f;
        private bool _drawnClash;
        private BoothReaction _reaction;
        private int _verbBeat = -2;
        private bool _verbBass;
        private bool _verbReduced;
        private string _verbTrack = "";
        private CrowdVerbPose _verbPose;
        private readonly int[] _slotX = new int[24];
        private readonly int[] _slotFoot = new int[24];
        private readonly int[] _keepX = new int[24];
        private readonly int[] _keepFoot = new int[24];
        private readonly byte[] _slotTaken = new byte[24];
        private readonly ExitWalker[] _exits = new ExitWalker[24];

        private struct ExitWalker
        {
            public int StartX;
            public int Person;
            public int Foot;
            public int StepsLeft;
        }

        private struct ClubPalette
        {
            public Color32 Void;
            public Color32 Wall;
            public Color32 Floor;
            public Color32 FloorLine;
            public Color32 Shadow;
            public Color32 Panel;
            public Color32 Brick;
            public Color32 Stage;
            public Color32 StageEdge;
            public Color32 CrowdCold;
            public Color32 CrowdMid;
            public Color32 CrowdHot;
            public Color32 AccentA;
            public Color32 AccentADim;
            public Color32 AccentB;
            public Color32 AccentBDim;
            public Color32 Mint;
            public Color32 Amber;
            public Color32 Ray;
            public Color32 Fog;
            public Color32 Beam;
        }

        private Color32[] _hallArt;
        private const int ProjectionSize = 48;
        private readonly Color32[] _projections;
        private const int PropWidth = 128;
        private readonly Color32[] _propPixels = new Color32[PropWidth * Height];
        private readonly Color32[] _danceCast;
        private const int CastWidth = 32;
        private const int CastHeight = 40;
        private const int CastFrames = 8;
        private const int CastMoves = 6;
        private const int CastPeople = 6;
        private enum DanceMove { Nod, Step, Reach, Crouch, Walk, Sway, HeelToe, Jack, Signal }

        private void DrawDancer(int x, int foot, int person, DanceMove move, float phase)
        {
            if (move != DanceMove.Walk)
                ReactDancer(ref x, ref foot, person, ref move, ref phase);
            int frame = Mathf.FloorToInt(Mathf.Repeat(phase, 2f) * 4f);
            int stride = CastFrames * CastWidth;
            // Unity stores the bottom scanline first. Artwork rows run from top to bottom.
            bool extra = (int)move >= CastMoves && _pressureDance != null;
            int moves = extra ? 3 : CastMoves;
            int pose = extra ? (int)move - CastMoves : (int)move % CastMoves;
            Color32[] sheet = extra ? _pressureDance : _danceCast;
            int row = CastPeople * moves - 1 - (person % CastPeople * moves + pose);
            int start = row * CastHeight * stride + frame * CastWidth;
            for (int sy = 0; sy < CastHeight; sy++)
            {
                int y = foot + sy - 2;
                if ((uint)y >= Height) continue;
                for (int sx = 0; sx < CastWidth; sx++)
                {
                    int dx = x - CastWidth / 2 + sx;
                    Color32 c = sheet[start + sy * stride + sx];
                    if (c.a != 0 && (uint)dx < Width)
                    {
                        if (_mixLive && !_mixFault && sy > 20 && sx > 0
                            && sheet[start + sy * stride + sx - 1].a == 0)
                            c = Color.Lerp(c, _pal.Mint, Mathf.Clamp01(_mixEnergy * 0.2f + _eventStrength * 0.3f));
                        _pixels[y * Width + dx] = c;
                    }
                }
            }
            if (move != DanceMove.Walk) DrawAudienceGesture(x, foot, person);
        }

        public PixelClubView(RawImage target)
        {
            _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.hideFlags = HideFlags.HideAndDontSave;
            var cast = Resources.Load<Texture2D>("DanceCast");
            if (cast != null && cast.width == CastWidth * CastFrames && cast.height == CastHeight * CastMoves * CastPeople)
                _danceCast = cast.GetPixels32();
            LoadPressureArt();
            var projections = Resources.Load<Texture2D>("RewardProjections");
            if (projections != null && projections.width == ProjectionSize * 13 && projections.height == ProjectionSize)
                _projections = projections.GetPixels32();
            target.texture = _texture;
            target.color = Color.white;
            target.raycastTarget = false;
            LoadClubLook(_theme);
            _drawnBeat = 0;
            _band = 0;
            _cue = HallCue.None;
            _riser = 0;
            _intensity = 0;
            _population = 0;
            Draw(0, 0, HallCue.None, 0, false, 0, 0, 0f, 0, 0, 0, "", true, 1f, false);
        }

        public ClubTheme Theme
        {
            get { return _theme; }
        }

        /// <summary>
        /// Switch hall palette. Accepts ClubTheme name, Act1ClubIds, or Venue display string.
        /// </summary>
        public void SetClubTheme(string clubId)
        {
            SetClubTheme(ResolveTheme(clubId));
        }

        public void SetClubTheme(ClubTheme theme)
        {
            if (theme == _theme)
                return;
            _theme = theme;
            LoadClubLook(theme);
            _drawnBeat = -1;
        }

        private void LoadClubLook(ClubTheme theme)
        {
            _pal = BuildPalette(theme);
            var hall = Resources.Load<Texture2D>("Hall" + theme);
            _hallArt = hall != null && hall.width == Width && hall.height == Height ? hall.GetPixels32() : null;
            InstallPressureRig(theme);
        }

        /// <summary>
        /// Dominant deck. A special record washes the hall; anything else clears it.
        /// Call before <see cref="SetPerformance"/> on the same HUD refresh.
        /// </summary>
        public void SetActiveTrack(string trackId)
        {
            TrackMood next = TrackAura.MoodOf(trackId);
            if (next == _trackMood)
                return;
            _trackMood = next;
            _drawnBeat = -1;
        }

        /// <summary>
        /// Existing performance draw. Optional clubId refreshes the palette before paint.
        /// cheerIntensity −1 derives from band + cue; 0..3 drives pose / rays / Signal beams.
        /// crowdImpulse −1 derives from cue; motionPhase is continuous bar phase in beats [0,4).
        /// crowdHeads 0 keeps that cheer population. 1, 3, 6, 15, or 21 is the set-arc floor.
        /// aisleOccupancy 0..1 is how much aisle the winning side holds. bassClash is both lows.
        /// </summary>
        public void SetPerformance(int beatInBar, int crowdBand, int hallCue, int riserLevel, bool signFlash)
        {
            SetPerformance(beatInBar, crowdBand, hallCue, riserLevel, signFlash, null, -1, -1, beatInBar);
        }

        public void SetPerformance(
            int beatInBar,
            int crowdBand,
            int hallCue,
            int riserLevel,
            bool signFlash,
            string clubId)
        {
            SetPerformance(beatInBar, crowdBand, hallCue, riserLevel, signFlash, clubId, -1, -1, beatInBar);
        }

        public void SetPerformance(
            int beatInBar,
            int crowdBand,
            int hallCue,
            int riserLevel,
            bool signFlash,
            string clubId,
            int cheerIntensity)
        {
            SetPerformance(beatInBar, crowdBand, hallCue, riserLevel, signFlash, clubId, cheerIntensity, -1, beatInBar);
        }

        public void SetPerformance(
            int beatInBar,
            int crowdBand,
            int hallCue,
            int riserLevel,
            bool signFlash,
            string clubId,
            int cheerIntensity,
            int crowdImpulse,
            float motionPhase,
            int crowdHeads = 0,
            string dominantTrackId = null,
            bool bassHeard = true,
            float aisleOccupancy = 1f,
            bool bassClash = false,
            BoothReaction reaction = BoothReaction.None)
        {
            if (!string.IsNullOrEmpty(clubId))
                SetClubTheme(clubId);

            int beat = Mathf.Clamp(beatInBar, 0, 3);
            int band = Mathf.Clamp(crowdBand, 0, 2);
            int cue = hallCue;
            if (cue != HallCue.Clean && cue != HallCue.Drop && cue != HallCue.Fault)
                cue = HallCue.None;
            int riser = riserLevel < 0 ? 0 : (riserLevel > 2 ? 2 : riserLevel);
            int baseIntensity = cheerIntensity;
            if (baseIntensity < 0 || baseIntensity > 3)
                baseIntensity = MapIntensity(band, cue, riser);
            // Cheer is pose energy, rays, and confetti. It does not choose CrowdHeads.
            int population = baseIntensity;

            AdvanceCheerBump(beat, cue);
            int intensity = baseIntensity;
            if (_bumpBeatsLeft > 0 && _bumpFloor > intensity)
                intensity = _bumpFloor;

            int impulse = crowdImpulse;
            if (impulse < 0 || impulse > 3)
                impulse = MapImpulse(cue, intensity);
            // Fault freezes motion even if cheer band is high.
            if (cue == HallCue.Fault)
                impulse = 0;
            // Successful cues keep density floor while impulse holds.
            if (impulse >= 2 && intensity < impulse)
                intensity = impulse;

            float phase = motionPhase;
            if (float.IsNaN(phase) || phase < 0f)
                phase = beat;
            int motionStep = QuantizeMotion(phase);

            // DJ-017: reduced flashing softens sign strobe + mint downbeat flash.
            if (GameSettings.ReducedFlashing)
                signFlash = false;

            if (crowdHeads < 0)
                crowdHeads = 0;
            string trackKey = dominantTrackId ?? "";
            if (crowdHeads <= 0)
                ClearLadderResidents();
            else
            {
                AdvanceExitWalkers(motionStep);
                NoteHeadcount(crowdHeads);
            }

            bool ladderSame = crowdHeads == _drawnHeads
                && _exitCount == _drawnExitCount
                && bassHeard == _drawnBass && trackKey == _drawnTrack;
            bool aisleSame = Mathf.Abs(aisleOccupancy - _drawnAisle) <= 0.02f;
            if (beat == _drawnBeat
                && band == _band
                && cue == _cue
                && riser == _riser
                && intensity == _intensity
                && impulse == _impulse
                && population == _population
                && motionStep == _motionStep
                && signFlash == _signFlash
                && _trackMood == _drawnMood
                && ladderSame
                && aisleSame
                && reaction == _reaction
                && bassClash == _drawnClash)
                return;
            _drawnBeat = beat;
            _band = band;
            _cue = cue;
            _riser = riser;
            _intensity = intensity;
            _impulse = impulse;
            _population = population;
            _motionStep = motionStep;
            _signFlash = signFlash;
            _drawnMood = _trackMood;
            _drawnHeads = crowdHeads;
            _drawnExitCount = _exitCount;
            _drawnBass = bassHeard;
            _drawnTrack = trackKey;
            _drawnAisle = aisleOccupancy;
            _drawnClash = bassClash;
            _reaction = reaction;
            Draw(beat, band, cue, riser, signFlash, intensity, impulse, phase, population, motionStep, crowdHeads, trackKey, bassHeard, aisleOccupancy, bassClash);
        }

        /// <summary>
        /// Population sets headcount: 0 Solo, 1 Trickle, 2 Groove, 3 Rave.
        /// Impulse below 3 does not add bodies. Trash needs impulse ≥ 3 and population ≥ 2.
        /// Fault is always Slump.
        /// </summary>
        public static HallVisualStage ResolveStage(int intensity, int impulse, bool fault)
        {
            if (fault)
                return HallVisualStage.Slump;
            if (intensity < 0)
                intensity = 0;
            else if (intensity > 3)
                intensity = 3;
            if (impulse < 0)
                impulse = 0;
            else if (impulse > 3)
                impulse = 3;
            if (impulse >= 3 && intensity >= 2)
                return HallVisualStage.Trash;
            if (intensity <= 0)
                return HallVisualStage.Solo;
            if (intensity == 1)
                return HallVisualStage.Trickle;
            if (intensity == 2)
                return HallVisualStage.Groove;
            return HallVisualStage.Rave;
        }

        /// <summary>Cue / cheer → impulse when session left CrowdImpulse unset.</summary>
        public static int MapImpulse(int hallCue, int cheerIntensity)
        {
            if (hallCue == HallCue.Fault)
                return 0;
            if (hallCue == HallCue.Drop)
                return 3;
            if (hallCue == HallCue.Clean)
                return 2;
            if (cheerIntensity < 0)
                return 0;
            return cheerIntensity > 3 ? 3 : cheerIntensity;
        }

        private static int QuantizeMotion(float motionPhase)
        {
            float wrapped = motionPhase % 4f;
            if (wrapped < 0f)
                wrapped += 4f;
            return Mathf.Clamp(Mathf.FloorToInt(wrapped * MotionStepsPerBeat), 0, 4 * MotionStepsPerBeat - 1);
        }

        /// <summary>Public mapping for docs / HUD fallbacks.</summary>
        public static int MapIntensity(int crowdBand, int hallCue, int riserLevel)
        {
            if (hallCue == HallCue.Fault)
                return 0;
            int intensity = crowdBand < 0 ? 0 : (crowdBand > 2 ? 2 : crowdBand);
            if (riserLevel >= 2 && intensity < 2)
                intensity = 2;
            else if (riserLevel >= 1 && intensity < 1)
                intensity = 1;
            if (hallCue == HallCue.Drop)
                return 3;
            if (hallCue == HallCue.Clean && intensity < 2)
                intensity = 2;
            return intensity;
        }

        private void AdvanceCheerBump(int beat, int cue)
        {
            if (cue == HallCue.Fault)
            {
                _bumpBeatsLeft = 0;
                _bumpFloor = 0;
            }
            else if (cue == HallCue.Clean || cue == HallCue.Drop)
            {
                int floor = cue == HallCue.Drop ? 3 : 2;
                if (cue != _cue || _bumpBeatsLeft <= 0)
                {
                    _bumpBeatsLeft = CheerBumpBeats;
                    _bumpFloor = floor;
                }
                else if (floor > _bumpFloor)
                    _bumpFloor = floor;
            }

            if (_prevBeat >= 0 && beat != _prevBeat && _bumpBeatsLeft > 0)
                _bumpBeatsLeft--;
            _prevBeat = beat;
        }

        public static ClubTheme ResolveTheme(string clubId)
        {
            if (string.IsNullOrEmpty(clubId))
                return ClubTheme.NeonBasement;

            string key = clubId.Trim();
            int boss = key.IndexOf(" · ", System.StringComparison.Ordinal);
            if (boss >= 0)
                key = key.Substring(0, boss).Trim();

            string lower = key.ToLowerInvariant();
            if (lower == "neonbasement"
                || lower == "club_neon_basement"
                || lower == "neon basement")
                return ClubTheme.NeonBasement;
            if (lower == "warehouse"
                || lower == "club_warehouse_pulse"
                || lower == "warehouse pulse")
                return ClubTheme.Warehouse;
            if (lower == "bassfactory"
                || lower == "club_bass_factory"
                || lower == "bass factory")
                return ClubTheme.BassFactory;
            if (lower == "thesignal"
                || lower == "club_the_signal"
                || lower == "the signal")
                return ClubTheme.TheSignal;
            if (lower == "dreamlounge"
                || lower == "club_dream_lounge"
                || lower == "dream lounge")
                return ClubTheme.DreamLounge;
            if (lower == "ravedistrict"
                || lower == "club_rave_district"
                || lower == "rave district")
                return ClubTheme.RaveDistrict;
            if (lower == "chromepier"
                || lower == "club_chrome_pier"
                || lower == "chrome pier")
                return ClubTheme.ChromePier;
            if (lower == "thestaticthrone"
                || lower == "club_the_static_throne"
                || lower == "the static throne")
                return ClubTheme.TheStaticThrone;
            if (lower == "glasscathedral"
                || lower == "club_glass_cathedral"
                || lower == "glass cathedral")
                return ClubTheme.GlassCathedral;
            if (lower == "nightexchange"
                || lower == "club_night_exchange"
                || lower == "night exchange")
                return ClubTheme.NightExchange;
            if (lower == "roofrelay"
                || lower == "club_roof_relay"
                || lower == "roof relay")
                return ClubTheme.RoofRelay;
            if (lower == "finalfestival"
                || lower == "club_final_festival"
                || lower == "final festival")
                return ClubTheme.FinalFestival;

            return ClubTheme.NeonBasement;
        }

        private static ClubPalette BuildPalette(ClubTheme theme)
        {
            switch (theme)
            {
                case ClubTheme.Warehouse:
                    // Sodium and steel. The room is yellow, not a purple wash.
                    return new ClubPalette
                    {
                        Void = new Color32(12, 8, 6, 255),
                        Wall = new Color32(32, 26, 18, 255),
                        Floor = new Color32(18, 14, 10, 255),
                        FloorLine = new Color32(56, 44, 28, 255),
                        Shadow = new Color32(8, 6, 4, 255),
                        Panel = new Color32(48, 40, 30, 255),
                        Brick = new Color32(78, 60, 36, 255),
                        Stage = new Color32(20, 16, 12, 255),
                        StageEdge = new Color32(96, 76, 40, 255),
                        CrowdCold = new Color32(110, 90, 64, 255),
                        CrowdMid = new Color32(168, 132, 72, 255),
                        CrowdHot = new Color32(214, 176, 88, 255),
                        AccentA = new Color32(244, 196, 64, 255),
                        AccentADim = new Color32(128, 92, 32, 255),
                        AccentB = new Color32(140, 148, 156, 255),
                        AccentBDim = new Color32(70, 74, 80, 255),
                        Mint = new Color32(244, 196, 64, 255),
                        Amber = new Color32(244, 196, 64, 255),
                        Ray = new Color32(244, 196, 64, 26),
                        Fog = new Color32(78, 60, 36, 28),
                        Beam = new Color32(244, 196, 64, 32)
                    };
                case ClubTheme.BassFactory:
                    return new ClubPalette
                    {
                        Void = new Color32(12, 4, 2, 255),
                        Wall = new Color32(36, 16, 10, 255),
                        Floor = new Color32(16, 6, 4, 255),
                        FloorLine = new Color32(72, 32, 16, 255),
                        Shadow = new Color32(8, 4, 2, 255),
                        Panel = new Color32(56, 40, 36, 255),
                        Brick = new Color32(88, 48, 32, 255),
                        Stage = new Color32(22, 8, 6, 255),
                        StageEdge = new Color32(140, 56, 24, 255),
                        CrowdCold = new Color32(150, 80, 48, 255),
                        CrowdMid = new Color32(204, 104, 48, 255),
                        CrowdHot = new Color32(240, 150, 64, 255),
                        AccentA = new Color32(255, 100, 36, 255),
                        AccentADim = new Color32(120, 44, 16, 255),
                        AccentB = new Color32(180, 186, 190, 255),
                        AccentBDim = new Color32(80, 72, 68, 255),
                        Mint = new Color32(255, 100, 36, 255),
                        Amber = new Color32(240, 150, 64, 255),
                        Ray = new Color32(255, 100, 36, 28),
                        Fog = new Color32(88, 48, 32, 26),
                        Beam = new Color32(255, 100, 36, 34)
                    };
                case ClubTheme.TheSignal:
                    return new ClubPalette
                    {
                        Void = new Color32(6, 4, 16, 255),
                        Wall = new Color32(20, 12, 42, 255),
                        Floor = new Color32(8, 6, 18, 255),
                        FloorLine = new Color32(44, 30, 78, 255),
                        Shadow = new Color32(4, 2, 12, 255),
                        Panel = new Color32(24, 16, 52, 255),
                        Brick = new Color32(48, 32, 84, 255),
                        Stage = new Color32(18, 10, 40, 255),
                        StageEdge = new Color32(96, 72, 170, 255),
                        CrowdCold = new Color32(88, 64, 140, 255),
                        CrowdMid = new Color32(150, 90, 190, 255),
                        CrowdHot = new Color32(210, 160, 230, 255),
                        AccentA = new Color32(120, 220, 255, 255),
                        AccentADim = new Color32(40, 56, 110, 255),
                        AccentB = new Color32(170, 110, 230, 255),
                        AccentBDim = new Color32(72, 40, 110, 255),
                        Mint = new Color32(120, 220, 255, 255),
                        Amber = new Color32(170, 110, 230, 255),
                        Ray = new Color32(170, 110, 230, 24),
                        Fog = new Color32(48, 32, 84, 30),
                        Beam = new Color32(120, 220, 255, 40)
                    };
                case ClubTheme.DreamLounge:
                    // Night room. Warm lamps are the practical. Not a daylight wash.
                    return new ClubPalette
                    {
                        Void = new Color32(8, 6, 16, 255),
                        Wall = new Color32(24, 16, 36, 255),
                        Floor = new Color32(10, 8, 18, 255),
                        FloorLine = new Color32(32, 22, 40, 255),
                        Shadow = new Color32(6, 4, 12, 255),
                        Panel = new Color32(36, 24, 44, 255),
                        Brick = new Color32(64, 40, 56, 255),
                        Stage = new Color32(16, 10, 26, 255),
                        StageEdge = new Color32(80, 52, 68, 255),
                        CrowdCold = new Color32(96, 76, 104, 255),
                        CrowdMid = new Color32(150, 110, 124, 255),
                        CrowdHot = new Color32(190, 150, 140, 255),
                        AccentA = new Color32(232, 156, 64, 255),
                        AccentADim = new Color32(112, 68, 32, 255),
                        AccentB = new Color32(120, 72, 110, 255),
                        AccentBDim = new Color32(64, 36, 58, 255),
                        Mint = new Color32(120, 72, 110, 255),
                        Amber = new Color32(232, 156, 64, 255),
                        Ray = new Color32(232, 156, 64, 18),
                        Fog = new Color32(24, 16, 36, 40),
                        Beam = new Color32(232, 156, 64, 22)
                    };
                case ClubTheme.RaveDistrict:
                    return new ClubPalette
                    {
                        Void = new Color32(6, 6, 16, 255),
                        Wall = new Color32(16, 18, 40, 255),
                        Floor = new Color32(8, 10, 22, 255),
                        FloorLine = new Color32(36, 40, 72, 255),
                        Shadow = new Color32(4, 6, 14, 255),
                        Panel = new Color32(24, 28, 56, 255),
                        Brick = new Color32(40, 44, 80, 255),
                        Stage = new Color32(12, 14, 32, 255),
                        StageEdge = new Color32(70, 78, 140, 255),
                        CrowdCold = new Color32(70, 80, 140, 255),
                        CrowdMid = new Color32(180, 150, 64, 255),
                        CrowdHot = new Color32(220, 190, 80, 255),
                        AccentA = new Color32(255, 214, 72, 255),
                        AccentADim = new Color32(120, 96, 28, 255),
                        AccentB = new Color32(80, 140, 255, 255),
                        AccentBDim = new Color32(32, 56, 120, 255),
                        Mint = new Color32(80, 140, 255, 255),
                        Amber = new Color32(255, 214, 72, 255),
                        Ray = new Color32(255, 214, 72, 20),
                        Fog = new Color32(16, 18, 40, 36),
                        Beam = new Color32(80, 140, 255, 28)
                    };
                case ClubTheme.ChromePier:
                    return new ClubPalette
                    {
                        Void = new Color32(4, 10, 14, 255),
                        Wall = new Color32(12, 28, 36, 255),
                        Floor = new Color32(6, 16, 22, 255),
                        FloorLine = new Color32(28, 56, 64, 255),
                        Shadow = new Color32(4, 8, 12, 255),
                        Panel = new Color32(22, 40, 48, 255),
                        Brick = new Color32(40, 64, 72, 255),
                        Stage = new Color32(8, 20, 26, 255),
                        StageEdge = new Color32(90, 140, 150, 255),
                        CrowdCold = new Color32(80, 110, 118, 255),
                        CrowdMid = new Color32(140, 170, 168, 255),
                        CrowdHot = new Color32(190, 210, 200, 255),
                        AccentA = new Color32(64, 210, 200, 255),
                        AccentADim = new Color32(20, 72, 76, 255),
                        AccentB = new Color32(230, 170, 64, 255),
                        AccentBDim = new Color32(110, 78, 28, 255),
                        Mint = new Color32(64, 210, 200, 255),
                        Amber = new Color32(230, 170, 64, 255),
                        Ray = new Color32(64, 210, 200, 22),
                        Fog = new Color32(12, 28, 36, 34),
                        Beam = new Color32(64, 210, 200, 30)
                    };
                case ClubTheme.TheStaticThrone:
                    return new ClubPalette
                    {
                        Void = new Color32(8, 8, 10, 255),
                        Wall = new Color32(22, 22, 26, 255),
                        Floor = new Color32(12, 12, 14, 255),
                        FloorLine = new Color32(40, 40, 48, 255),
                        Shadow = new Color32(6, 6, 8, 255),
                        Panel = new Color32(36, 36, 42, 255),
                        Brick = new Color32(54, 52, 60, 255),
                        Stage = new Color32(16, 16, 20, 255),
                        StageEdge = new Color32(120, 120, 128, 255),
                        CrowdCold = new Color32(90, 90, 98, 255),
                        CrowdMid = new Color32(130, 128, 138, 255),
                        CrowdHot = new Color32(168, 166, 176, 255),
                        AccentA = new Color32(196, 196, 204, 255),
                        AccentADim = new Color32(72, 72, 80, 255),
                        AccentB = new Color32(132, 96, 168, 255),
                        AccentBDim = new Color32(60, 40, 80, 255),
                        Mint = new Color32(196, 196, 204, 255),
                        Amber = new Color32(132, 96, 168, 255),
                        Ray = new Color32(196, 196, 204, 16),
                        Fog = new Color32(22, 22, 26, 28),
                        Beam = new Color32(196, 196, 204, 24)
                    };
                case ClubTheme.GlassCathedral:
                    return new ClubPalette
                    {
                        Void = new Color32(4, 8, 18, 255),
                        Wall = new Color32(12, 24, 48, 255),
                        Floor = new Color32(6, 12, 28, 255),
                        FloorLine = new Color32(28, 48, 88, 255),
                        Shadow = new Color32(4, 8, 20, 255),
                        Panel = new Color32(18, 36, 64, 255),
                        Brick = new Color32(36, 64, 100, 255),
                        Stage = new Color32(8, 16, 36, 255),
                        StageEdge = new Color32(80, 120, 160, 255),
                        CrowdCold = new Color32(70, 100, 140, 255),
                        CrowdMid = new Color32(110, 140, 170, 255),
                        CrowdHot = new Color32(160, 190, 200, 255),
                        AccentA = new Color32(170, 210, 240, 255),
                        AccentADim = new Color32(40, 70, 110, 255),
                        AccentB = new Color32(220, 180, 90, 255),
                        AccentBDim = new Color32(100, 72, 32, 255),
                        Mint = new Color32(170, 210, 240, 255),
                        Amber = new Color32(220, 180, 90, 255),
                        Ray = new Color32(170, 210, 240, 20),
                        Fog = new Color32(12, 24, 48, 32),
                        Beam = new Color32(220, 180, 90, 24)
                    };
                case ClubTheme.NightExchange:
                    return new ClubPalette
                    {
                        Void = new Color32(4, 6, 12, 255),
                        Wall = new Color32(10, 16, 32, 255),
                        Floor = new Color32(6, 10, 18, 255),
                        FloorLine = new Color32(24, 40, 32, 255),
                        Shadow = new Color32(4, 6, 10, 255),
                        Panel = new Color32(16, 28, 24, 255),
                        Brick = new Color32(28, 40, 36, 255),
                        Stage = new Color32(8, 12, 18, 255),
                        StageEdge = new Color32(160, 130, 48, 255),
                        CrowdCold = new Color32(64, 90, 80, 255),
                        CrowdMid = new Color32(150, 130, 64, 255),
                        CrowdHot = new Color32(210, 180, 80, 255),
                        AccentA = new Color32(64, 200, 120, 255),
                        AccentADim = new Color32(20, 72, 44, 255),
                        AccentB = new Color32(210, 72, 56, 255),
                        AccentBDim = new Color32(90, 32, 28, 255),
                        Mint = new Color32(64, 200, 120, 255),
                        Amber = new Color32(160, 130, 48, 255),
                        Ray = new Color32(160, 130, 48, 20),
                        Fog = new Color32(10, 16, 32, 30),
                        Beam = new Color32(64, 200, 120, 24)
                    };
                case ClubTheme.RoofRelay:
                    return new ClubPalette
                    {
                        Void = new Color32(2, 6, 16, 255),
                        Wall = new Color32(8, 16, 40, 255),
                        Floor = new Color32(4, 8, 20, 255),
                        FloorLine = new Color32(20, 40, 80, 255),
                        Shadow = new Color32(2, 4, 12, 255),
                        Panel = new Color32(14, 28, 60, 255),
                        Brick = new Color32(24, 44, 80, 255),
                        Stage = new Color32(6, 12, 28, 255),
                        StageEdge = new Color32(48, 90, 150, 255),
                        CrowdCold = new Color32(50, 72, 120, 255),
                        CrowdMid = new Color32(80, 110, 160, 255),
                        CrowdHot = new Color32(130, 160, 190, 255),
                        AccentA = new Color32(255, 186, 48, 255),
                        AccentADim = new Color32(110, 72, 16, 255),
                        AccentB = new Color32(90, 160, 255, 255),
                        AccentBDim = new Color32(28, 56, 110, 255),
                        Mint = new Color32(90, 160, 255, 255),
                        Amber = new Color32(255, 186, 48, 255),
                        Ray = new Color32(90, 160, 255, 20),
                        Fog = new Color32(8, 16, 40, 36),
                        Beam = new Color32(255, 186, 48, 28)
                    };
                case ClubTheme.FinalFestival:
                    return new ClubPalette
                    {
                        Void = new Color32(12, 4, 6, 255),
                        Wall = new Color32(36, 10, 14, 255),
                        Floor = new Color32(16, 6, 8, 255),
                        FloorLine = new Color32(72, 28, 24, 255),
                        Shadow = new Color32(10, 4, 6, 255),
                        Panel = new Color32(56, 20, 18, 255),
                        Brick = new Color32(96, 28, 28, 255),
                        Stage = new Color32(24, 8, 10, 255),
                        StageEdge = new Color32(180, 120, 40, 255),
                        CrowdCold = new Color32(130, 50, 44, 255),
                        CrowdMid = new Color32(180, 80, 40, 255),
                        CrowdHot = new Color32(230, 150, 56, 255),
                        AccentA = new Color32(255, 196, 64, 255),
                        AccentADim = new Color32(120, 80, 20, 255),
                        AccentB = new Color32(220, 56, 64, 255),
                        AccentBDim = new Color32(100, 20, 28, 255),
                        Mint = new Color32(255, 196, 64, 255),
                        Amber = new Color32(255, 196, 64, 255),
                        Ray = new Color32(220, 56, 64, 22),
                        Fog = new Color32(36, 10, 14, 28),
                        Beam = new Color32(255, 196, 64, 28)
                    };
                default:
                    return new ClubPalette
                    {
                        Void = new Color32(8, 6, 22, 255),
                        Wall = new Color32(22, 16, 48, 255),
                        Floor = new Color32(10, 8, 24, 255),
                        FloorLine = new Color32(42, 32, 72, 255),
                        Shadow = new Color32(6, 4, 16, 255),
                        Panel = new Color32(28, 22, 52, 255),
                        Brick = new Color32(52, 36, 78, 255),
                        Stage = new Color32(14, 10, 32, 255),
                        StageEdge = new Color32(80, 64, 150, 255),
                        CrowdCold = new Color32(96, 80, 150, 255),
                        CrowdMid = new Color32(200, 110, 170, 255),
                        CrowdHot = new Color32(130, 210, 230, 255),
                        AccentA = new Color32(110, 230, 255, 255),
                        AccentADim = new Color32(36, 64, 112, 255),
                        AccentB = new Color32(230, 110, 180, 255),
                        AccentBDim = new Color32(100, 44, 96, 255),
                        Mint = new Color32(110, 230, 255, 255),
                        Amber = new Color32(230, 110, 180, 255),
                        Ray = new Color32(230, 110, 180, 26),
                        Fog = new Color32(52, 36, 78, 32),
                        Beam = new Color32(110, 230, 255, 36)
                    };
            }
        }

        private void Draw(
            int beat,
            int band,
            int cue,
            int riser,
            bool signFlash,
            int intensity,
            int impulse,
            float motionPhase,
            int population,
            int motionStep,
            int crowdHeads,
            string trackId,
            bool bassHeard,
            float aisleOccupancy,
            bool bassClash)
        {
            ClubPalette p = _pal;
            if (_hallArt != null)
            {
                System.Array.Copy(_hallArt, _pixels, _pixels.Length);
            }
            else
            {
                Fill(p.Void);
                FillRect(0, 40, Width, Height - 40, p.Wall);
                FillRect(0, 0, Width, 34, p.Floor);
                FillRect(0, 32, Width, 5, p.FloorLine);
            }

            bool fault = cue == HallCue.Fault;
            bool down = beat == 0;
            HallVisualStage stage = ResolveStage(population, impulse, fault);
            int mood = MoodFor(stage);
            // Lamps and the shell follow the room, not a cheer bump on an empty floor.
            bool hotCones = !fault && down
                && (stage == HallVisualStage.Rave || stage == HallVisualStage.Trash);
            if (_hallArt == null)
            {
                DrawAtmosphere(mood);
                DrawStageShell(p, mood);
                DrawArchitecture(p, hotCones);
            }
            else if (hotCones && !GameSettings.ReducedFlashing)
            {
                BlendRect(0, 0, Width, 4, p.Fog);
            }

            bool mintPeak = !fault && down
                && (stage == HallVisualStage.Rave || stage == HallVisualStage.Trash);
            Color32 leftBulb = fault
                ? p.AccentADim
                : (mintPeak ? p.Mint : (down ? p.AccentA : p.AccentADim));
            Color32 rightBulb = fault
                ? p.Amber
                : (mintPeak ? p.Mint : (down ? p.AccentB : p.AccentBDim));
            if (!fault && !mintPeak && riser > 0)
            {
                leftBulb = riser >= 2 ? p.Amber : p.AccentBDim;
                rightBulb = riser >= 2 ? p.Amber : p.AccentB;
            }

            // Solo keeps a foot pool, not shafts. Slump stays dark.
            if (mood > 0)
                DrawGodrays(leftBulb, rightBulb, down, mood);
            DrawLamp(116, 108, leftBulb, p);
            DrawLamp(340, 108, rightBulb, p);
            DrawSign(156, 92, leftBulb, signFlash, p);
            if (_theme == ClubTheme.DreamLounge)
            {
                // Warm rope over the couches. The helper stays warm with the bass off. The hall stays night.
                bool still = GameSettings.ReducedFlashing;
                WarmLampRopeSilhouette.StampLounge(_pixels, Width, Height, 84, 100, beat, bassHeard, still, bassClash);
                WarmLampRopeSilhouette.StampLounge(_pixels, Width, Height, 396, 100, beat, bassHeard, still, bassClash);
            }

            if (_theme == ClubTheme.ChromePier)
                FillRect(0, 8, Width, 2, p.AccentB);

            DrawRewardProjection(motionPhase, bassHeard, bassClash);
            DrawMixLighting(motionPhase);
            DrawPressingEvent(trackId, motionPhase);
            if (crowdHeads > 0)
                DrawLadderCrowd(beat, impulse, motionPhase, motionStep, crowdHeads, trackId, bassHeard, p);
            else
                DrawCrowd(beat, impulse, motionPhase, motionStep, stage, p);

            DrawRewardProp(RewardBody.ForTrack(trackId), beat, bassHeard, aisleOccupancy, bassClash);

            if (mintPeak && !GameSettings.ReducedFlashing && _theme != ClubTheme.RaveDistrict)
                DrawMintBeatFlash(p);

            if (Has(HallLook(), ClubSilhouette.Antenna))
                DrawSignalBeams(beat, down, GameSettings.ReducedFlashing ? Mathf.Min(mood, 1) : mood, p);

            DrawTrackWash(GameSettings.ReducedFlashing ? 0 : beat);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        private void DrawRewardProp(RewardBody.Kind kind, int beat, bool bassHeard, float aisleOccupancy, bool bassClash)
        {
            if (kind == RewardBody.Kind.None)
                return;
            System.Array.Clear(_propPixels, 0, _propPixels.Length);
            switch (kind)
            {
                case RewardBody.Kind.Giraffe:
                    GiraffeSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.GlassSheet:
                    GlassSheetSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.SmokeColumn:
                    SmokeColumnSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.Chair:
                    ChairSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.WeldingMask:
                    WeldingMaskSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.IceCourier:
                    IceCourierSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.EmptyCoat:
                    EmptyCoatSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                case RewardBody.Kind.LampRope:
                    WarmLampRopeSilhouette.Stamp(_propPixels, PropWidth, Height, PropWidth / 2, 18, beat, bassHeard, GameSettings.ReducedFlashing, aisleOccupancy, bassClash);
                    break;
                default:
                    RewardStageArt.Stamp(_propPixels, PropWidth, 18, kind, beat,
                        bassHeard && !bassClash && !GameSettings.ReducedFlashing);
                    break;
            }

            // Side light separates the moving prop from the detailed hall behind it.
            int offset = (Width - PropWidth) / 2;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 1; x < PropWidth - 1; x++)
                {
                    int i = y * PropWidth + x;
                    Color32 c = _propPixels[i];
                    if (c.a == 0)
                    {
                        // One pixel of dark ink keeps the silhouette readable over bright crowds.
                        if (_propPixels[i - 1].a != 0 || _propPixels[i + 1].a != 0 ||
                            (y > 0 && _propPixels[i - PropWidth].a != 0) ||
                            (y + 1 < Height && _propPixels[i + PropWidth].a != 0))
                            _pixels[y * Width + offset + x] = new Color32(12, 9, 24, 255);
                        continue;
                    }
                    if (y > 23 && _propPixels[i - 1].a == 0)
                        c = Color32.Lerp(c, new Color32(94, 178, 253, 255), 0.60f);
                    else if (y > 23 && _propPixels[i + 1].a == 0)
                        c = Color32.Lerp(c, new Color32(253, 168, 118, 255), 0.46f);
                    int at = y * Width + offset + x;
                    float opacity = _propPixels[i].a / 255f;
                    c.a = 255;
                    _pixels[at] = opacity >= 1f ? c : Color32.Lerp(_pixels[at], c, opacity);
                }
            }
        }

        private void DrawRewardProjection(float phase, bool bass, bool clash)
        {
            if (_trackMood == TrackMood.None || _projections == null)
                return;

            bool still = GameSettings.ReducedFlashing || !bass || clash;
            float t = still ? 0f : Mathf.Repeat(phase, 4f);
            float pulse = (1f - Mathf.Cos(t * Mathf.PI * 2f)) * 0.5f;
            int x0 = 41;
            int y0 = 114;
            // Later rewards have no aisle actor. Their projection is the event on stage.
            switch (_trackMood)
            {
                case TrackMood.StaticCrown:
                    x0 = 216;
                    y0 = 42 + Mathf.RoundToInt(3f * pulse);
                    for (int i = 0; i < 5; i++)
                        BlendRect(x0 - 8 + i * 15, y0 - 3, 5, 1, new Color32(228, 230, 255, 135));
                    break;
                case TrackMood.Ledger:
                    x0 = 216;
                    y0 = 30;
                    for (int i = 0; i < 4; i++)
                    {
                        float arc = Mathf.Repeat(t * 0.5f + i * 0.25f, 1f);
                        int cy = y0 + 34 + Mathf.RoundToInt(18f * Mathf.Sin(arc * Mathf.PI));
                        BlendRect(x0 - 9 + Mathf.RoundToInt(arc * 65f), cy, 3, 4,
                            new Color32(255, 206, 84, 220));
                    }
                    break;
                case TrackMood.Skywire:
                    x0 = 174;
                    y0 = 34;
                    for (int i = 0; i < 24; i++)
                    {
                        float u = i / 23f;
                        int sy = y0 + 36 + Mathf.RoundToInt(20f * Mathf.Sin(u * Mathf.PI));
                        byte alpha = Mathf.Abs(u - t * 0.25f) < 0.12f ? (byte)220 : (byte)85;
                        BlendRect(x0 + 33 + i * 4, sy, 3, 2, new Color32(125, 225, 255, alpha));
                    }
                    break;
                case TrackMood.FestivalAnthem:
                    x0 = 216;
                    y0 = 37;
                    for (int i = 0; i < 16; i++)
                    {
                        int rise = (i * 13 + Mathf.FloorToInt(t * 12f)) % 48;
                        int dx = (i % 2 == 0 ? -1 : 1) * (12 + rise + i % 5);
                        BlendRect(Width / 2 + dx, y0 + 8 + rise, 3, 2,
                            i % 3 == 0 ? _pal.AccentA : _pal.Amber);
                    }
                    break;
            }

            int cell = (int)_trackMood * ProjectionSize;
            int stride = ProjectionSize * 13;
            for (int y = 0; y < ProjectionSize; y++)
            {
                for (int x = 0; x < ProjectionSize; x++)
                {
                    Color32 ink = _projections[y * stride + cell + x];
                    if (ink.a < 24) continue;
                    int at = (y0 + y) * Width + x0 + x;
                    float opacity = ((y & 3) == 0 ? 0.66f : 0.85f) + 0.07f * pulse;
                    _pixels[at] = Color32.Lerp(_pixels[at], ink, opacity * ink.a / 255f);
                }
            }
        }

        /// <summary>
        /// Special-record wash over the finished hall. Alphas stay low so bodies keep their silhouette.
        /// Reduced flashing holds sweeps (rain, siren, hush motes, hardline, ledger, anthem squares).
        /// No full-frame blink.
        /// </summary>
        private void DrawTrackWash(int beat)
        {
            switch (_trackMood)
            {
                case TrackMood.AmberBloom:
                {
                    BlendRect(0, 0, Width, 34, new Color32(255, 176, 64, 110));
                    for (int i = 0; i < AuraMoteX.Length; i++)
                        FillRect(AuraMoteX[i], AuraMoteY[i] + beat * 3, 2, 2, new Color32(255, 210, 90, 200));
                    break;
                }
                case TrackMood.VoidStatic:
                {
                    for (int y = 40; y <= 160; y += 4)
                        BlendRect(0, y, Width, 1, new Color32(180, 190, 210, 80));
                    BlendRect(0, 140, Width, Height - 140, new Color32(20, 24, 40, 90));
                    break;
                }
                case TrackMood.GlassRain:
                {
                    bool hold = GameSettings.ReducedFlashing;
                    for (int i = 0; i < 8; i++)
                    {
                        int drift = hold ? i * 11 : beat * 10 + i * 11;
                        BlendRect(24 + i * 58, 48 + (drift % 70), 2, 36, new Color32(120, 220, 255, 130));
                    }
                    break;
                }
                case TrackMood.RedlineSiren:
                {
                    int sweepX = GameSettings.ReducedFlashing ? 180 : (beat * 120) % (Width - 72);
                    BlendRect(sweepX, 148, 72, 5, new Color32(255, 48, 56, 160));
                    BlendRect(96, 120, 8, 4, new Color32(255, 64, 72, 200));
                    BlendRect(360, 120, 8, 4, new Color32(255, 64, 72, 200));
                    break;
                }
                case TrackMood.VelvetHush:
                {
                    BlendRect(0, Height - 28, Width, 28, new Color32(112, 48, 150, 96));
                    int drift = GameSettings.ReducedFlashing ? 0 : beat * 2;
                    for (int i = 0; i < 6; i++)
                        BlendRect(48 + i * 72 + drift, 146 + (i & 1) * 6, 2, 2, new Color32(198, 150, 220, 90));
                    break;
                }
                case TrackMood.Hardline:
                {
                    int step = GameSettings.ReducedFlashing ? 0 : beat * 8;
                    BlendRect(100 + step, 44, 4, 84, new Color32(255, 210, 40, 96));
                    BlendRect(236 + step, 44, 4, 84, new Color32(255, 210, 40, 96));
                    BlendRect(364 + step, 44, 4, 84, new Color32(255, 196, 32, 80));
                    break;
                }
                case TrackMood.SaltChrome:
                {
                    BlendRect(0, 78, Width, 1, new Color32(80, 220, 230, 72));
                    BlendRect(0, 110, Width, 1, new Color32(160, 236, 240, 56));
                    break;
                }
                case TrackMood.StaticCrown:
                {
                    for (int y = 52; y <= 128; y += 8)
                        BlendRect(0, y, Width, 1, new Color32(148, 148, 156, 36));
                    BlendRect((Width - 36) / 2, Height - 3, 36, 3, new Color32(236, 236, 242, 100));
                    break;
                }
                case TrackMood.PrismChoir:
                {
                    Color32 shard = new Color32(214, 220, 240, 76);
                    for (int i = 0; i < 6; i++)
                    {
                        int x0 = 40 + i * 72;
                        int y0 = 64 + (i & 1) * 18;
                        for (int s = 0; s < 5; s++)
                            BlendRect(x0 + s * 2, y0 + s * 2, 2, 2, shard);
                    }
                    break;
                }
                case TrackMood.Ledger:
                {
                    int slide = GameSettings.ReducedFlashing ? 0 : beat * 4;
                    Color32 tick = new Color32(232, 168, 48, 100);
                    for (int i = 0; i < 12; i++)
                        BlendRect(16 + i * 38 + slide, 32, 2, 2, tick);
                    break;
                }
                case TrackMood.Skywire:
                {
                    for (int i = 0; i < 8; i++)
                        BlendRect(36 + i * 56, Height - 64, 1, 64, new Color32(150, 196, 230, 64));
                    break;
                }
                case TrackMood.FestivalAnthem:
                {
                    BlendRect(0, 0, Width, 8, new Color32(255, 188, 48, 88));
                    int lift = GameSettings.ReducedFlashing ? 0 : beat * 2;
                    BlendRect(70, 16 + lift, 2, 2, new Color32(255, 210, 96, 100));
                    BlendRect(150, 20 + lift, 2, 2, new Color32(255, 210, 96, 100));
                    BlendRect(240, 16 + lift, 2, 2, new Color32(255, 196, 72, 96));
                    BlendRect(330, 20 + lift, 2, 2, new Color32(255, 210, 96, 100));
                    BlendRect(410, 16 + lift, 2, 2, new Color32(255, 210, 96, 100));
                    break;
                }
            }
        }

        /// <summary>Ray / shell level. Slump and Solo stay at 0.</summary>
        private static int MoodFor(HallVisualStage stage)
        {
            if (stage == HallVisualStage.Trickle)
                return 1;
            if (stage == HallVisualStage.Groove || stage == HallVisualStage.Rave)
                return 2;
            if (stage == HallVisualStage.Trash)
                return 3;
            return 0;
        }

        private static string ThemeClubId(ClubTheme theme)
        {
            switch (theme)
            {
                case ClubTheme.Warehouse:
                    return Act1ClubIds.WarehousePulse;
                case ClubTheme.BassFactory:
                    return Act1ClubIds.BassFactory;
                case ClubTheme.TheSignal:
                    return Act1ClubIds.TheSignal;
                case ClubTheme.DreamLounge:
                    return CampaignClubIds.DreamLounge;
                case ClubTheme.RaveDistrict:
                    return CampaignClubIds.RaveDistrict;
                case ClubTheme.ChromePier:
                    return CampaignClubIds.ChromePier;
                case ClubTheme.TheStaticThrone:
                    return CampaignClubIds.TheStaticThrone;
                case ClubTheme.GlassCathedral:
                    return CampaignClubIds.GlassCathedral;
                case ClubTheme.NightExchange:
                    return CampaignClubIds.NightExchange;
                case ClubTheme.RoofRelay:
                    return CampaignClubIds.RoofRelay;
                case ClubTheme.FinalFestival:
                    return CampaignClubIds.FinalFestival;
                default:
                    return Act1ClubIds.NeonBasement;
            }
        }

        private ClubSilhouette HallLook()
        {
            return ClubLook.Mask(ThemeClubId(_theme));
        }

        private static bool Has(ClubSilhouette mask, ClubSilhouette bit)
        {
            return (mask & bit) != 0;
        }

        private void DrawAtmosphere(int intensity)
        {
            ClubPalette p = _pal;
            ClubSilhouette look = HallLook();
            // Deep night void strip at the top — Octopath-style black sky.
            FillRect(0, 150, Width, 18, p.Void);
            BlendRect(0, 140, Width, 16, p.Fog);

            if (Has(look, ClubSilhouette.Truss))
            {
                BlendRect(0, 60, Width, 40, p.Fog);
                BlendRect(20, 90, 80, 28, p.Fog);
                BlendRect(380, 90, 80, 28, p.Fog);
            }
            else if (Has(look, ClubSilhouette.EmberFloor))
            {
                // Static soot. Ember glow is the floor, not a downbeat flash.
                BlendRect(0, 34, Width, 16, p.Fog);
            }
            else if (Has(look, ClubSilhouette.LowCeiling))
            {
                BlendRect(0, 120, Width, 24, p.Fog);
            }

            if (intensity >= 2)
            {
                Color32 ray = p.Ray;
                ray.a = (byte)(intensity >= 3 ? 48 : 36);
                BlendRect(100, 50, 280, 60, ray);
            }
        }

        private void DrawStageShell(ClubPalette p, int intensity)
        {
            // Raised deck is the rig. Side frame changes with the room.
            FillRect(96, 70, 288, 42, p.Stage);
            FillRect(88, 68, 304, 4, p.StageEdge);
            if (intensity >= 1)
                FillRect(86, 66, 308, 2, p.StageEdge);
            FillRect(108, 74, 264, 3, p.Shadow);
            if (intensity >= 2)
                FillRect(112, 76, 256, 5, p.Shadow);
            FillRect(120, 78, 240, 28, p.Panel);

            ClubSilhouette look = HallLook();
            if (Has(look, ClubSilhouette.Towers))
                DrawLightTowers(p);
            else if (Has(look, ClubSilhouette.LowCeiling))
                DrawBasementPillars(p, intensity);

            if (Has(look, ClubSilhouette.BossAxis))
            {
                // Symmetric boss frame. Diamond sits under the marquee, on the deck.
                FillRect(236, 70, 8, 52, p.AccentADim);
                FillRect(232, 118, 16, 4, p.AccentA);
                FillRect(100, 66, 280, 2, p.AccentADim);
                DrawDiamondOutline(240, 80, 8, p.AccentA);
            }
        }

        /// <summary>Short basement columns. Top stays near y=122 — below the signal towers.</summary>
        private void DrawBasementPillars(ClubPalette p, int intensity)
        {
            FillRect(72, 70, 18, 52, p.Stage);
            FillRect(390, 70, 18, 52, p.Stage);
            FillRect(76, 112, 10, 4, p.StageEdge);
            FillRect(394, 112, 10, 4, p.StageEdge);
            if (intensity >= 2)
            {
                FillRect(70, 68, 2, 56, p.StageEdge);
                FillRect(408, 68, 2, 56, p.StageEdge);
            }
        }

        /// <summary>Edge light towers. Cap pixel clears the basement pillar tops.</summary>
        private void DrawLightTowers(ClubPalette p)
        {
            DrawLightTower(0, 0, p);
            DrawLightTower(470, 464, p);
        }

        private void DrawLightTower(int x, int headX, ClubPalette p)
        {
            FillRect(x, 52, 10, 100, p.Panel);
            FillRect(headX, 148, 16, 8, p.StageEdge);
            FillRect(x + 2, 136, 6, 6, p.AccentA);
            FillRect(x + 4, 156, 2, 6, p.AccentA);
        }

        /// <summary>2px diamond outline. Hollow — no label.</summary>
        private void DrawDiamondOutline(int cx, int cy, int radius, Color32 color)
        {
            for (int i = 0; i <= radius; i++)
            {
                int rise = radius - i;
                FillRect(cx + i, cy + rise, 2, 2, color);
                FillRect(cx - i, cy + rise, 2, 2, color);
                FillRect(cx + i, cy - rise, 2, 2, color);
                FillRect(cx - i, cy - rise, 2, 2, color);
            }
        }

        /// <summary>
        /// Intensity 3 downbeat: mint rim ticks only — not a full-screen strobe.
        /// </summary>
        private void DrawMintBeatFlash(ClubPalette p)
        {
            Color32 mint = p.Mint;
            mint.a = 90;
            BlendRect(118, 68, 36, 2, mint);
            BlendRect(326, 68, 36, 2, mint);
            BlendRect(232, 66, 16, 2, mint);
            mint.a = 56;
            BlendRect(140, 110, 8, 4, mint);
            BlendRect(332, 110, 8, 4, mint);
        }

        private void DrawArchitecture(ClubPalette p, bool hotCones)
        {
            ClubSilhouette look = HallLook();

            if (Has(look, ClubSilhouette.LowCeiling))
                DrawPlasterCeiling(p);
            if (Has(look, ClubSilhouette.Racks))
                DrawRacks(p);
            if (Has(look, ClubSilhouette.Truss))
                DrawTruss(p);
            if (Has(look, ClubSilhouette.Pipes))
                DrawPipes(p);
            if (Has(look, ClubSilhouette.Press))
                DrawPress(p);
            if (Has(look, ClubSilhouette.DockDoor))
                DrawDockDoor(p);
            if (Has(look, ClubSilhouette.Antenna))
                DrawHallMast(p);

            // Rig, every room. Speakers sit in front of wall racks.
            FillRect(48, 86, 32, 36, p.Panel);
            FillRect(52, 108, 24, 6, p.AccentADim);
            FillRect(52, 98, 24, 6, p.CrowdMid);
            FillRect(52, 88, 24, 6, p.AccentBDim);
            DrawSpeaker(8, 36, hotCones ? p.AccentA : p.AccentADim, p);
            DrawSpeaker(436, 36, hotCones ? p.AccentB : p.AccentBDim, p);

            if (Has(look, ClubSilhouette.Curtain))
                DrawCurtain(p);
            if (Has(look, ClubSilhouette.Bar))
                DrawBar(p);
            if (_theme == ClubTheme.NeonBasement)
                DrawNeonTubes(p);
            if (Has(look, ClubSilhouette.EmberFloor))
                DrawEmberFloor(p);
            DrawFarRoom(p);
        }

        /// <summary>Low plaster courses, y=142–167. No truss.</summary>
        private void DrawPlasterCeiling(ClubPalette p)
        {
            FillRect(0, 142, Width, 26, p.Brick);
            FillRect(0, 142, Width, 4, p.Shadow);
            FillRect(0, 151, Width, 3, p.Panel);
            FillRect(0, 159, Width, 3, p.Shadow);
            FillRect(0, 164, Width, 4, p.Wall);
            FillRect(48, 146, 26, 6, p.Wall);
            FillRect(200, 154, 36, 4, p.Panel);
            FillRect(360, 145, 22, 5, p.Shadow);
        }

        /// <summary>Broken purple runs and two side drops. Not a word, not one full-width bar.</summary>
        private void DrawNeonTubes(ClubPalette p)
        {
            FillRect(16, 156, 120, 2, p.AccentB);
            FillRect(344, 156, 120, 2, p.AccentB);
            FillRect(176, 150, 40, 2, p.AccentA);
            FillRect(264, 150, 40, 2, p.AccentA);
            FillRect(24, 120, 2, 36, p.AccentB);
            FillRect(454, 120, 2, 36, p.AccentA);
        }

        /// <summary>Left folds only, x=4–18, y=90–150.</summary>
        private void DrawCurtain(ClubPalette p)
        {
            FillRect(4, 90, 15, 60, p.Shadow);
            FillRect(4, 90, 3, 60, p.Brick);
            FillRect(8, 90, 2, 60, p.AccentB);
            FillRect(11, 90, 3, 60, p.Panel);
            FillRect(15, 90, 4, 60, p.Brick);
            FillRect(6, 90, 2, 5, p.Wall);
            FillRect(12, 90, 2, 7, p.Wall);
            FillRect(4, 146, 15, 4, p.AccentBDim);
        }

        /// <summary>Right counter, x=430–468, y=100–150. Four 2px bottles, no letters.</summary>
        private void DrawBar(ClubPalette p)
        {
            FillRect(430, 100, 38, 28, p.Panel);
            FillRect(430, 126, 38, 4, p.StageEdge);
            FillRect(434, 104, 30, 4, p.Shadow);
            FillRect(436, 130, 2, 12, p.AccentA);
            FillRect(444, 130, 2, 20, p.AccentB);
            FillRect(452, 130, 2, 10, p.Amber);
            FillRect(460, 130, 2, 16, p.Mint);
        }

        /// <summary>Diagonal 2px steps between chords, y=148–164.</summary>
        private void DrawTruss(ClubPalette p)
        {
            FillRect(0, 148, Width, 2, p.Brick);
            FillRect(0, 162, Width, 2, p.StageEdge);
            for (int x = 0; x < Width; x += 32)
                FillRect(x, 148, 2, 16, p.Brick);
            FillRect(478, 148, 2, 16, p.Brick);

            bool rise = true;
            for (int bay = 0; bay < Width; bay += 16)
            {
                for (int s = 0; s < 8; s++)
                {
                    int y = rise ? 148 + s * 2 : 162 - s * 2;
                    FillRect(bay + s * 2, y, 2, 2, p.FloorLine);
                }

                rise = !rise;
            }
        }

        /// <summary>Centered roll-up, x=200–280, y=124–164, 4px amber slit.</summary>
        private void DrawDockDoor(ClubPalette p)
        {
            FillRect(200, 124, 80, 40, p.Panel);
            FillRect(200, 160, 80, 4, p.StageEdge);
            FillRect(200, 124, 80, 3, p.Shadow);
            for (int i = 0; i < 4; i++)
                FillRect(204, 130 + i * 8, 72, 2, p.Shadow);
            FillRect(238, 128, 4, 32, p.Amber);
        }

        private void DrawRacks(ClubPalette p)
        {
            DrawRackBay(2, p);
            DrawRackBay(448, p);
        }

        /// <summary>Shelf ticks inside the side margins, y=80–150.</summary>
        private void DrawRackBay(int x, ClubPalette p)
        {
            FillRect(x, 80, 3, 70, p.Brick);
            FillRect(x + 26, 80, 3, 70, p.Panel);
            for (int i = 0; i < 5; i++)
            {
                int y = 84 + i * 12;
                FillRect(x, y, 29, 2, p.StageEdge);
                if ((i & 1) == 0)
                    FillRect(x + 6, y + 2, 10, 8, p.Shadow);
                else
                    FillRect(x + 14, y + 2, 8, 6, p.Brick);
            }
        }

        /// <summary>Chunky inverted U in the sky band. Legs flank the marquee, clear of the lamps.</summary>
        private void DrawPress(ClubPalette p)
        {
            FillRect(96, 124, 18, 32, p.Brick);
            FillRect(366, 124, 18, 32, p.Brick);
            FillRect(96, 144, 288, 12, p.Panel);
            FillRect(114, 148, 252, 4, p.Shadow);
        }

        /// <summary>Margin risers, elbow blocks, one ceiling run.</summary>
        private void DrawPipes(ClubPalette p)
        {
            FillRect(0, 40, 6, 122, p.Brick);
            FillRect(474, 40, 6, 122, p.Brick);
            FillRect(0, 154, 16, 12, p.Panel);
            FillRect(464, 154, 16, 12, p.Panel);
            FillRect(6, 162, 468, 4, p.AccentADim);
            FillRect(0, 78, 8, 4, p.Shadow);
            FillRect(0, 110, 8, 4, p.Shadow);
            FillRect(472, 78, 8, 4, p.Shadow);
            FillRect(472, 110, 8, 4, p.Shadow);
        }

        /// <summary>Static floor glow. Not beat-gated, no sparks.</summary>
        private void DrawEmberFloor(ClubPalette p)
        {
            Color32 glow = p.Amber;
            glow.a = 78;
            BlendRect(150, 28, 180, 12, glow);
            Color32 core = p.AccentA;
            core.a = 46;
            BlendRect(190, 31, 100, 6, core);
        }

        /// <summary>Mast and dish on the center axis. Not a word.</summary>
        private void DrawHallMast(ClubPalette p)
        {
            FillRect(238, 140, 4, 26, p.StageEdge);
            FillRect(242, 158, 12, 2, p.AccentA);
            FillRect(254, 152, 6, 10, p.Panel);
            FillRect(252, 154, 2, 6, p.AccentA);
        }

        private void DrawGodrays(Color32 leftBulb, Color32 rightBulb, bool down, int intensity)
        {
            ClubPalette p = _pal;
            byte strength = (byte)(28 + intensity * 8 + (down ? 8 : 0));
            if (strength > 72)
                strength = 72;
            Color32 leftRay = leftBulb;
            leftRay.a = strength;
            Color32 rightRay = rightBulb;
            rightRay.a = strength;

            // Soft vertical shafts — godray-lite rectangles, not full-frame flash.
            int shaft = intensity >= 2 ? 12 : 10;
            BlendRect(118, 40, shaft, 68, leftRay);
            BlendRect(124, 50, intensity >= 2 ? 22 : 18, 50, p.Ray);
            BlendRect(342, 40, shaft, 68, rightRay);
            BlendRect(330, 50, intensity >= 2 ? 22 : 18, 50, p.Ray);

            if (Has(HallLook(), ClubSilhouette.LowCeiling))
            {
                BlendRect(200, 48, 8, 56, p.Beam);
                BlendRect(272, 48, 8, 56, p.Beam);
            }
        }

        private void DrawSignalBeams(int beat, bool down, int intensity, ClubPalette p)
        {
            // Boss motif: centered cyan beam + mirrored side shafts; pulse scales with cheer.
            int pulse = (down ? 10 : 2) + intensity * 6;
            Color32 core = p.AccentA;
            core.a = (byte)Mathf.Clamp(56 + pulse * 3, 40, 140);
            Color32 wing = p.Beam;
            wing.a = (byte)Mathf.Clamp(28 + pulse * 2, 24, 100);

            int coreW = intensity >= 2 ? 10 : 8;
            int wingW = 20 + intensity * 4;
            BlendRect(240 - coreW / 2, 34, coreW, 90, core);
            BlendRect(240 - wingW / 2, 50, wingW, 60, wing);
            BlendRect(180 - beat - intensity, 56, 6 + intensity / 2, 50, wing);
            BlendRect(294 + beat + intensity, 56, 6 + intensity / 2, 50, wing);
            FillRect(234, 124, 12, 2, p.AccentA);
            FillRect(220, 126, 40, 2, p.AccentADim);
            if (intensity >= 3 && down)
            {
                Color32 mint = p.Mint;
                mint.a = 70;
                BlendRect(238, 36, 4, 20, mint);
            }
        }

        private enum DancerKind
        {
            Hood = 0,
            Phones = 1,
            Scarf = 2,
            Vest = 3,
            Visor = 4
        }

        private enum BodyPose
        {
            Weak = 0,
            Groove = 1,
            Peak = 2,
            Trash = 3,
            Slump = 4,
            GrooveRow = 5,
            TrickleRow = 6
        }

        /// <summary>
        /// Arc floor. Count is CrowdHeads. Cheer only changes bob, rays, and confetti.
        /// A drop in count keeps the difference walking toward the right edge for one bar.
        /// </summary>
        private void DrawLadderCrowd(
            int beat,
            int impulse,
            float motionPhase,
            int motionStep,
            int heads,
            string trackId,
            bool bassHeard,
            ClubPalette p)
        {
            if (heads < 1)
                heads = 1;
            if (heads >= 6)
            {
                HallVisualStage ticks = heads >= 21 ? HallVisualStage.Trash : HallVisualStage.Groove;
                DrawFloorTicks(ticks, beat, p);
            }

            int n = LayoutDancers(heads, _slotX, _slotFoot);
            bool frozen = _theme == ClubTheme.TheStaticThrone;
            bool verbRow = heads == 6;
            CrowdVerbPose verb = default(CrowdVerbPose);
            if (verbRow)
                verb = VerbFor(trackId, beat, bassHeard);

            HallVisualStage paint = PaintForHeads(heads);
            for (int i = 0; i < n; i++)
            {
                int x = ParkOffBeam(i, n);
                int foot = _slotFoot[i];
                int amp = AmpForHeads(heads, impulse);
                if (frozen)
                    amp = 0;
                float phase = motionPhase;
                if (heads != 21)
                    phase += (i % 5) * 0.35f;
                int grounded = foot + BobStep(phase, amp);
                if (_danceCast == null)
                    ReactBody(ref x, ref grounded, i, ref phase);
                bool leftUp = ((i + beat) & 1) == 0;
                Color32 color = CrowdPaint(paint, i, foot < 28, i == 1, p);
                FillRect(x - 5, foot - 2, 10, 2, p.Shadow);

                if (_danceCast != null)
                {
                    DanceMove move = DanceMove.Nod;
                    if (verbRow)
                    {
                        move = verb.ArmDy < -2 ? DanceMove.Reach :
                            verb.Knee > 0 ? DanceMove.Step : DanceMove.Sway;
                        x += verb.Lean * 2;
                        grounded -= verb.HeadDy / 2;
                    }
                    else if (heads >= 21 || impulse >= 3) move = DanceMove.Reach;
                    else if (heads >= 3) move = (i & 1) == 0 ? DanceMove.Step : DanceMove.Sway;
                    if (!frozen)
                    {
                        switch (_reaction)
                        {
                            case BoothReaction.Filter:
                                move = DanceMove.Sway;
                                phase = motionPhase + i * 0.4f;
                                break;
                            case BoothReaction.Stems:
                                move = DanceMove.Step;
                                phase = motionPhase;
                                break;
                            case BoothReaction.Loop:
                                move = DanceMove.Crouch;
                                phase = Mathf.Repeat(motionPhase, 1f) * 2f;
                                break;
                            case BoothReaction.Cue:
                                move = (i & 1) == (beat & 1) ? DanceMove.Reach : DanceMove.Nod;
                                break;
                            case BoothReaction.Cut:
                                move = DanceMove.Reach;
                                phase = motionPhase;
                                break;
                        }
                    }
                    DrawDancer(x, grounded, i, move, frozen ? 0f : phase);
                    continue;
                }

                int headTop;
                BodyPose drawn;
                if (_mixLive && _mixFault)
                {
                    DrawSlump(x, grounded, color, out headTop);
                    drawn = BodyPose.Slump;
                }
                else if (!frozen && (_reaction == BoothReaction.Cut || _eventCue == HallCue.Drop && _eventStrength > 0f))
                {
                    DrawPeak(x, grounded, color, true, p, out headTop);
                    drawn = BodyPose.Peak;
                }
                else if (!frozen && _reaction != BoothReaction.None)
                {
                    if (_reaction == BoothReaction.Filter)
                        x += Mathf.RoundToInt(Mathf.Sin((motionPhase - i * 0.3f) * Mathf.PI) * 3f);
                    if (_reaction == BoothReaction.Loop)
                        grounded -= (beat & 1) == 0 ? 5 : 0;
                    bool arm = _reaction == BoothReaction.Cue ? leftUp : (beat & 1) == 0;
                    DrawGroove(x, grounded, color, arm, out headTop);
                    drawn = BodyPose.Groove;
                }
                else if (verbRow)
                {
                    DrawVerbBody(x, grounded, color, verb, leftUp, out headTop);
                    drawn = BodyPose.Groove;
                }
                else if (heads >= 21)
                {
                    DrawPeak(x, grounded, color, beat == 0, p, out headTop);
                    drawn = BodyPose.Peak;
                }
                else if (heads >= 15 || (heads >= 3 && impulse >= 2))
                {
                    DrawGroove(x, grounded, color, leftUp, out headTop);
                    drawn = BodyPose.Groove;
                }
                else
                {
                    DrawWeak(x, grounded, color, leftUp, out headTop);
                    drawn = BodyPose.Weak;
                }

                DressLadderHead(i, beat, x, grounded, headTop, drawn, paint, p);
                DrawAudienceGesture(x, grounded, i);
            }

            DrawExitWalkers(p);
            if (impulse >= 3 && CrowdSparkle())
                DrawConfetti(motionStep, p);
        }

        private static int AmpForHeads(int heads, int impulse)
        {
            if (heads >= 21)
                return 6;
            if (heads >= 15)
                return impulse >= 2 ? 3 : 2;
            if (heads >= 6)
                return impulse >= 3 ? 3 : 2;
            if (heads >= 3)
                return impulse >= 2 ? 2 : (impulse > 0 ? 1 : 0);
            return impulse > 0 ? 1 : 0;
        }

        private static HallVisualStage PaintForHeads(int heads)
        {
            if (heads <= 1)
                return HallVisualStage.Solo;
            if (heads <= 3)
                return HallVisualStage.Trickle;
            if (heads <= 6)
                return HallVisualStage.Groove;
            return HallVisualStage.Rave;
        }

        private static int LayoutLadder(int heads, int[] xs, int[] feet)
        {
            if (heads < 1)
                heads = 1;
            if (heads > xs.Length)
                heads = xs.Length;

            if (heads == 1)
            {
                xs[0] = SoloX[0];
                feet[0] = 34;
                return 1;
            }

            if (heads == 3)
            {
                for (int i = 0; i < LadderThreeX.Length; i++)
                {
                    xs[i] = LadderThreeX[i];
                    feet[i] = 34;
                }

                return 3;
            }

            if (heads == 6)
            {
                for (int i = 0; i < LadderSixX.Length; i++)
                {
                    xs[i] = LadderSixX[i];
                    feet[i] = 34;
                }

                return 6;
            }

            if (heads == 15)
                return StackRows(PackedX, 34, FrontX, 12, xs, feet);
            if (heads == 21)
                return StackRows(PeakX, 34, FrontX, 12, xs, feet);

            int span = Width - 72;
            for (int i = 0; i < heads; i++)
            {
                xs[i] = 36 + (i * span) / (heads - 1);
                feet[i] = 34;
            }

            return heads;
        }

        private static int StackRows(int[] back, int backFoot, int[] front, int frontFoot, int[] xs, int[] feet)
        {
            int n = 0;
            for (int i = 0; i < back.Length && n < xs.Length; i++)
            {
                xs[n] = back[i];
                feet[n] = backFoot;
                n++;
            }

            for (int i = 0; i < front.Length && n < xs.Length; i++)
            {
                xs[n] = front[i];
                feet[n] = frontFoot;
                n++;
            }

            return n;
        }

        private CrowdVerbPose VerbFor(string trackId, int beat, bool bassHeard)
        {
            string key = trackId ?? "";
            bool reduced = GameSettings.ReducedFlashing;
            if (_verbBeat == beat && _verbBass == bassHeard && _verbReduced == reduced && _verbTrack == key)
                return _verbPose;

            _verbBeat = beat;
            _verbBass = bassHeard;
            _verbReduced = reduced;
            _verbTrack = key;
            _verbPose = CrowdVerbPoses.Sample(CrowdVerbMap.For(key), beat, bassHeard, reduced);
            return _verbPose;
        }

        /// <summary>
        /// HeadDy and ArmDy are pixels, negative up. Lean is -1/0/1 (side). Knee 0 is straight, 1 is bent.
        /// </summary>
        private void DrawVerbBody(int x, int foot, Color32 color, CrowdVerbPose pose, bool leftUp, out int headTop)
        {
            int side = pose.Lean;
            if (side < -1)
                side = -1;
            else if (side > 1)
                side = 1;
            int lean = side * 4;
            int headUp = VerbUp(pose.HeadDy);
            int armUp = VerbUp(pose.ArmDy);
            int bent = pose.Knee > 0 ? 4 : 0;
            int cx = x + lean;

            const int leg = 8;
            FillRect(x - 5, foot, 3, leg, color);
            FillRect(x + 2, foot, 3, leg, color);
            if (bent > 0)
            {
                FillRect(x - 7, foot + 3, 3, 4, color);
                FillRect(x + 4, foot + 3, 3, 4, color);
            }

            int hip = foot + leg - bent;
            FillRect(cx - 4, hip, 8, 7, color);
            int shoulder = hip + 6;
            int armH = 12;
            int armBase = shoulder;
            if (armUp >= 0)
                armH = 12 + armUp;
            else
                armBase = shoulder + armUp;
            if (armH < 4)
                armH = 4;
            else if (armH > 22)
                armH = 22;
            if (leftUp)
            {
                FillRect(cx - 8, armBase, 3, armH, color);
                FillRect(cx + 4, armBase - 2, 3, 6, color);
            }
            else
            {
                FillRect(cx + 5, armBase, 3, armH, color);
                FillRect(cx - 7, armBase - 2, 3, 6, color);
            }

            int headY = hip + 10 + headUp;
            FillRect(cx - 3, headY, 6, 6, color);
            headTop = headY + 6;
        }

        private static int VerbUp(int dy)
        {
            int up = -dy;
            if (up < -8)
                return -8;
            if (up > 12)
                return 12;
            return up;
        }

        private void DressLadderHead(
            int index,
            int beat,
            int x,
            int foot,
            int headTop,
            BodyPose drawn,
            HallVisualStage paint,
            ClubPalette p)
        {
            ClubSilhouette look = HallLook();
            if (Has(look, ClubSilhouette.Antenna))
            {
                DrawAntenna(x, headTop, p);
                return;
            }

            DancerKind kind = (DancerKind)((index * 2 + beat) % 5);
            if (Has(look, ClubSilhouette.Press))
                kind = DancerKind.Visor;
            else if (Has(look, ClubSilhouette.Truss))
                kind = ((index + beat) & 1) == 0 ? DancerKind.Hood : DancerKind.Vest;

            bool rim = paint == HallVisualStage.Rave;
            int headWidth = drawn == BodyPose.Weak ? 4 : 6;
            DrawArchetype(x, foot, headTop, headWidth, kind, rim, p);
        }

        /// <summary>
        /// Signal's mast covers the center. Shift a body out of that column without stacking it on a neighbor.
        /// Other clubs return the slot unchanged, so the rung count stays exact.
        /// </summary>
        private int ParkOffBeam(int index, int count)
        {
            int x = _slotX[index];
            if (!InSignalGap(x))
                return x;

            int dir = x < (Width / 2) ? -1 : 1;
            for (int step = 1; step <= 40; step++)
            {
                int candidate = x + (dir * step);
                if (candidate < 20 || candidate > Width - 20)
                    break;
                if (InSignalGap(candidate))
                    continue;
                if (!StackedOnSlot(candidate, index, count))
                    return candidate;
            }

            return x;
        }

        private bool StackedOnSlot(int candidate, int index, int count)
        {
            for (int j = 0; j < count; j++)
            {
                if (j == index)
                    continue;
                if (Mathf.Abs(_slotX[j] - candidate) < 16)
                    return true;
            }

            return false;
        }

        private void DrawExitWalkers(ClubPalette p)
        {
            for (int i = 0; i < _exitCount; i++)
            {
                ExitWalker w = _exits[i];
                float t = 1f - (w.StepsLeft / (float)WalkerBarSteps);
                if (t < 0f)
                    t = 0f;
                else if (t > 1f)
                    t = 1f;
                int x = Mathf.RoundToInt(Mathf.Lerp(w.StartX, DoorX, t));
                bool stride = ((w.StepsLeft / MotionStepsPerBeat) & 1) == 0;
                int drawX = x + (stride ? 2 : 0);
                FillRect(drawX - 5, w.Foot - 2, 10, 2, p.Shadow);
                if (_danceCast != null)
                {
                    DrawDancer(drawX, w.Foot, w.Person, DanceMove.Walk,
                        (WalkerBarSteps - w.StepsLeft) / (float)MotionStepsPerBeat);
                    continue;
                }
                int ignored;
                DrawWeak(drawX, w.Foot, p.CrowdCold, stride, out ignored);
            }
        }

        private void ClearLadderResidents()
        {
            _residentHeads = 0;
            _exitCount = 0;
            _walkerMotionStep = int.MinValue;
        }

        private void AdvanceExitWalkers(int motionStep)
        {
            if (_walkerMotionStep == int.MinValue)
            {
                _walkerMotionStep = motionStep;
                return;
            }

            int delta = motionStep - _walkerMotionStep;
            if (delta < 0)
                delta += WalkerBarSteps;
            _walkerMotionStep = motionStep;
            if (delta <= 0 || _exitCount == 0)
                return;
            if (delta > WalkerBarSteps)
                delta = WalkerBarSteps;

            int write = 0;
            for (int i = 0; i < _exitCount; i++)
            {
                ExitWalker w = _exits[i];
                w.StepsLeft -= delta;
                if (w.StepsLeft <= 0)
                    continue;
                _exits[write++] = w;
            }

            _exitCount = write;
        }

        private void NoteHeadcount(int heads)
        {
            if (heads < 1)
                heads = 1;
            if (_residentHeads <= 0)
            {
                _residentHeads = heads;
                return;
            }

            if (heads >= _residentHeads)
            {
                _residentHeads = heads;
                return;
            }

            int oldN = LayoutDancers(_residentHeads, _slotX, _slotFoot);
            for (int i = 0; i < oldN; i++)
            {
                _keepX[i] = _slotX[i];
                _keepFoot[i] = _slotFoot[i];
                _slotTaken[i] = 0;
            }

            int newN = LayoutDancers(heads, _slotX, _slotFoot);
            for (int k = 0; k < newN; k++)
            {
                int best = -1;
                int bestDist = int.MaxValue;
                for (int i = 0; i < oldN; i++)
                {
                    if (_slotTaken[i] != 0)
                        continue;
                    int dist = Mathf.Abs(_keepX[i] - _slotX[k]) + Mathf.Abs(_keepFoot[i] - _slotFoot[k]) * 2;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = i;
                    }
                }

                if (best >= 0)
                    _slotTaken[best] = 1;
            }

            for (int i = 0; i < oldN; i++)
            {
                if (_slotTaken[i] == 0)
                    AddWalker(_keepX[i], _keepFoot[i], i);
            }

            _residentHeads = heads;
        }

        private void AddWalker(int x, int foot, int person)
        {
            if (_exitCount >= _exits.Length)
            {
                int oldest = 0;
                for (int i = 1; i < _exitCount; i++)
                {
                    if (_exits[i].StepsLeft < _exits[oldest].StepsLeft)
                        oldest = i;
                }

                _exitCount--;
                _exits[oldest] = _exits[_exitCount];
            }

            _exits[_exitCount].StartX = x;
            _exits[_exitCount].Person = person;
            _exits[_exitCount].Foot = foot;
            _exits[_exitCount].StepsLeft = WalkerBarSteps;
            _exitCount++;
        }

        private void DrawCrowd(
            int beat,
            int impulse,
            float motionPhase,
            int motionStep,
            HallVisualStage stage,
            ClubPalette p)
        {
            bool signal = _theme == ClubTheme.TheSignal;
            bool trashGesture = impulse >= 3
                && (stage == HallVisualStage.Solo || stage == HallVisualStage.Trickle);
            bool cheer = beat == 0
                && (stage == HallVisualStage.Rave
                    || stage == HallVisualStage.Trash
                    || trashGesture);

            int[] trickleRow = TrickleX;
            int[] packedRow = PackedX;
            int[] peakRow = PeakX;
            int[] frontRow = FrontX;
            int[] frontPeakRow = FrontPeakX;
            if (_theme == ClubTheme.RaveDistrict)
            {
                trickleRow = DistrictTrickleX;
                packedRow = DistrictPackedX;
                peakRow = DistrictPeakX;
                frontRow = DistrictFrontX;
                frontPeakRow = DistrictFrontPeakX;
            }
            else if (_theme == ClubTheme.FinalFestival)
            {
                trickleRow = FestivalTrickleX;
                packedRow = FestivalPackedX;
                peakRow = FestivalPeakX;
                frontRow = FestivalFrontX;
                frontPeakRow = FestivalFrontPeakX;
            }

            if (stage == HallVisualStage.Groove
                || stage == HallVisualStage.Rave
                || stage == HallVisualStage.Trash)
                DrawFloorTicks(stage, beat, p);

            if (stage == HallVisualStage.Slump)
            {
                DrawBodies(SlumpX, 34, beat, motionPhase, 0, BodyPose.Slump, false, false, false, true, stage, p);
                return;
            }

            if (stage == HallVisualStage.Solo)
            {
                int x = SoloX[0];
                if (InSignalGap(x))
                    x = 200;
                if (_theme == ClubTheme.NightExchange)
                    x = 150;
                // Foot pool only — not the ceiling band and not the room wash.
                BlendRect(x - 24, 18, 48, 16, p.Fog);
                _soloSlot[0] = x;
                BodyPose pose = BodyPose.Weak;
                int amp = 1;
                if (trashGesture)
                {
                    pose = BodyPose.Trash;
                    amp = 2;
                }
                else if (impulse >= 2)
                {
                    pose = BodyPose.Groove;
                    amp = 2;
                }
                else if (impulse >= 1)
                    amp = 2;
                DrawBodies(_soloSlot, 34, beat, motionPhase, amp, pose, cheer, trashGesture, false, false, stage, p);
                if (trashGesture && CrowdSparkle())
                    DrawConfettiPinch(x, motionStep, p);
                return;
            }

            if (stage == HallVisualStage.Trickle)
            {
                BodyPose pose = trashGesture ? BodyPose.Trash : BodyPose.TrickleRow;
                DrawBodies(trickleRow, 34, beat, motionPhase, 2, pose, cheer, trashGesture, false, true, stage, p);
                if (trashGesture && CrowdSparkle())
                    DrawConfettiPinch(trickleRow[1], motionStep, p);
                return;
            }

            if (stage == HallVisualStage.Groove)
            {
                DrawBodies(packedRow, 34, beat, motionPhase, 2, BodyPose.GrooveRow, false, false, false, true, stage, p);
                return;
            }

            if (stage == HallVisualStage.Rave)
            {
                DrawBodies(peakRow, 34, beat, motionPhase, 2, BodyPose.Peak, cheer, false, false, false, stage, p);
                DrawBodies(frontRow, 12, beat, motionPhase, 2, BodyPose.Peak, cheer, false, true, true, stage, p);
                return;
            }

            // Trash: back row stays low. Only five front bodies jump.
            bool syncedKick = signal;
            DrawBodies(peakRow, 34, beat, motionPhase, 2, BodyPose.Trash, cheer, syncedKick, false, false, stage, p);
            DrawBodies(frontPeakRow, 12, beat, motionPhase, 2, BodyPose.Trash, cheer, syncedKick, true, false, stage, p);
            if (CrowdSparkle())
                DrawConfetti(motionStep, p);
        }

        /// <summary>Spark shower. Signal, the throne, and Rave District stay unflashed.</summary>
        private bool CrowdSparkle()
        {
            if (GameSettings.ReducedFlashing)
                return false;
            if (_theme == ClubTheme.TheSignal)
                return false;
            if (_theme == ClubTheme.TheStaticThrone)
                return false;
            if (_theme == ClubTheme.RaveDistrict)
                return false;
            return true;
        }

        private void DrawBodies(
            int[] xs,
            int foot,
            int beat,
            float motionPhase,
            int bobAmp,
            BodyPose pose,
            bool cheer,
            bool kick,
            bool front,
            bool shiftGap,
            HallVisualStage stage,
            ClubPalette p)
        {
            bool signal = _theme == ClubTheme.TheSignal;
            for (int i = 0; i < xs.Length; i++)
            {
                int x = xs[i];
                if (InSignalGap(x))
                {
                    if (!shiftGap)
                        continue;
                    int landing = x < (Width / 2) ? 200 : 280;
                    if (InSignalGap(landing) || LandsOnNeighbor(xs, i, landing))
                        continue;
                    x = landing;
                }

                if (_theme == ClubTheme.DreamLounge && xs.Length > 2 && (i & 1) != 0)
                    continue;
                if (_theme == ClubTheme.NightExchange && x > 188 && x < 292)
                {
                    if (xs.Length <= 2)
                        x = x < (Width / 2) ? 150 : 330;
                    else
                        continue;
                }
                if (_theme == ClubTheme.RoofRelay)
                    x += GameSettings.ReducedFlashing ? 2 : beat * 2;

                int amp = bobAmp;
                bool doKick = kick;
                if (stage == HallVisualStage.Trash && front && !signal)
                {
                    bool jump = ((i + beat) & 1) == 0;
                    amp = jump ? 6 : 2;
                    doKick = jump;
                }

                if (_theme == ClubTheme.DreamLounge && amp > 1)
                    amp = 1;
                if (_theme == ClubTheme.TheStaticThrone)
                    amp = 0;

                float phase = motionPhase;
                if (!signal)
                    phase += (i % 5) * 0.5f;
                int grounded = foot + BobStep(phase, amp);

                if (_danceCast == null)
                    ReactBody(ref x, ref grounded, i, ref phase);

                BodyPose drawn = pose;
                if (pose == BodyPose.GrooveRow)
                    drawn = (i == 2 || i == 5) ? BodyPose.Peak : BodyPose.Groove;
                else if (pose == BodyPose.TrickleRow)
                    drawn = i == 1 ? BodyPose.Groove : BodyPose.Weak;
                if (_mixLive && _theme != ClubTheme.TheStaticThrone)
                {
                    if (_mixFault) drawn = BodyPose.Slump;
                    else if (_eventStrength > 0f && (_eventCue == HallCue.Drop || _eventReaction == BoothReaction.Cut))
                        drawn = BodyPose.Peak;
                    else if (_eventStrength > 0f && _eventReaction != BoothReaction.None)
                        drawn = BodyPose.Groove;
                }

                // Signal is one organism: no per-index arm flip.
                bool leftUp = signal || ((i + beat) & 1) == 0;
                bool cathedral = _theme == ClubTheme.GlassCathedral;
                bool chrome = _theme == ClubTheme.ChromePier;
                if (_theme == ClubTheme.TheStaticThrone && drawn != BodyPose.Slump)
                {
                    drawn = BodyPose.Weak;
                    leftUp = true;
                    doKick = false;
                }
                else if ((_theme == ClubTheme.RaveDistrict || _theme == ClubTheme.FinalFestival)
                    && drawn != BodyPose.Slump)
                {
                    drawn = BodyPose.Peak;
                    if (_theme == ClubTheme.RaveDistrict)
                        cheer = false;
                }

                Color32 color = CrowdPaint(stage, i, front, i == 1, p);
                FillRect(x - 5, foot - 2, 10, 2, p.Shadow);

                if (_danceCast != null)
                {
                    DanceMove move = DanceMove.Step;
                    if (drawn == BodyPose.Slump) move = DanceMove.Crouch;
                    else if (drawn == BodyPose.Weak) move = DanceMove.Nod;
                    else if (drawn == BodyPose.Peak || doKick) move = DanceMove.Reach;
                    else if (cathedral || chrome) move = DanceMove.Sway;
                    DrawDancer(x, grounded, i + (front ? 3 : 0), move,
                        _theme == ClubTheme.TheStaticThrone ? 0f : phase);
                    continue;
                }

                int headTop;
                int dressX = x;
                DrawAudienceGesture(x, grounded, i);
                if (drawn == BodyPose.Slump)
                    DrawSlump(x, grounded, color, out headTop);
                else if (cathedral)
                    DrawTallThin(x, grounded, color, p, out headTop);
                else if (chrome)
                {
                    DrawLean(x, grounded, color, out headTop);
                    dressX = x + 3;
                }
                else if (drawn == BodyPose.Weak)
                    DrawWeak(x, grounded, color, leftUp, out headTop);
                else if (drawn == BodyPose.Groove)
                    DrawGroove(x, grounded, color, leftUp, out headTop);
                else if (drawn == BodyPose.Trash)
                    DrawTrash(x, grounded, color, i + beat, doKick, cheer, signal, p, out headTop);
                else
                    DrawPeak(x, grounded, color, cheer, p, out headTop);

                if (drawn == BodyPose.Slump || cathedral)
                    continue;

                ClubSilhouette look = HallLook();
                if (Has(look, ClubSilhouette.Antenna))
                {
                    DrawAntenna(dressX, headTop, p);
                }
                else
                {
                    DancerKind kind = (DancerKind)((i * 2 + beat) % 5);
                    if (Has(look, ClubSilhouette.Press))
                        kind = DancerKind.Visor;
                    else if (Has(look, ClubSilhouette.Truss))
                        kind = ((i + beat) & 1) == 0 ? DancerKind.Hood : DancerKind.Vest;

                    bool rim = stage == HallVisualStage.Rave || stage == HallVisualStage.Trash;
                    int headWidth = drawn == BodyPose.Weak ? 4 : 6;
                    DrawArchetype(dressX, grounded, headTop, headWidth, kind, rim, p);
                }
            }
        }

        /// <summary>
        /// Beam column x=232–248, plus 8px of air. Body span used here is the packed 18px.
        /// </summary>
        private bool InSignalGap(int x)
        {
            if (_theme != ClubTheme.TheSignal)
                return false;
            int left = x - 9;
            int right = x + 8;
            return right >= 224 && left <= 256;
        }

        /// <summary>18px body plus 8px of air needs 26px between centers.</summary>
        private bool LandsOnNeighbor(int[] xs, int index, int landing)
        {
            for (int j = 0; j < xs.Length; j++)
            {
                if (j == index)
                    continue;
                int other = xs[j];
                int otherX = other;
                if (InSignalGap(other))
                {
                    otherX = other < (Width / 2) ? 200 : 280;
                    if (otherX == landing)
                        return true;
                }

                if (Mathf.Abs(otherX - landing) < 26)
                    return true;
            }

            return false;
        }

        private static Color32 CrowdPaint(HallVisualStage stage, int index, bool front, bool lead, ClubPalette p)
        {
            if (stage == HallVisualStage.Slump)
                return p.CrowdCold;
            if (stage == HallVisualStage.Solo)
                return p.CrowdHot;
            if (stage == HallVisualStage.Trickle)
            {
                if (lead)
                    return p.CrowdHot;
                return (index & 1) == 0 ? p.CrowdCold : p.CrowdMid;
            }

            if (front)
                return p.CrowdHot;
            return (index & 1) == 0 ? p.CrowdMid : p.CrowdHot;
        }

        private void DrawFloorTicks(HallVisualStage stage, int beat, ClubPalette p)
        {
            int count = stage == HallVisualStage.Trash ? 16 : 8;
            int step = count == 16 ? 28 : 56;
            int origin = count == 16 ? 12 : 16;
            Color32 lit = stage == HallVisualStage.Trash ? p.AccentA : p.FloorLine;
            for (int i = 0; i < count; i++)
            {
                if (((i + beat) & 1) != 0)
                    continue;
                FillRect(origin + i * step, 30, 8, 2, lit);
            }
        }

        /// <summary>Two sparks by the body. Street drop on a small floor, not a hall-wide shower.</summary>
        private void DrawConfettiPinch(int anchorX, int motionStep, ClubPalette p)
        {
            if (_theme == ClubTheme.TheSignal || GameSettings.ReducedFlashing)
                return;
            int hop = (motionStep < 0 ? 0 : motionStep & 3) * 2;
            FillRect(anchorX - 10, 46 + hop, 2, 2, p.Mint);
            FillRect(anchorX + 8, 54 + hop, 2, 2, p.Amber);
        }

        private void DrawConfetti(int motionStep, ClubPalette p)
        {
            int step = motionStep < 0 ? 0 : motionStep;
            for (int i = 0; i < ConfettiX.Length; i++)
            {
                int y = ConfettiY[i] + ((step + i * 3) % 5) * 2;
                Color32 color = p.Mint;
                int slot = i % 3;
                if (slot == 1)
                    color = p.Amber;
                else if (slot == 2)
                    color = p.AccentA;
                FillRect(ConfettiX[i], y, 2, 2, color);
            }
        }

        /// <summary>Legacy discrete bob (beat index). Prefer <see cref="BobPhase"/>.</summary>
        private static int Bob(int beat, int intensity)
        {
            return BobPhase(beat, intensity);
        }

        /// <summary>
        /// Vertical bob amplitude scales with impulse/intensity.
        /// motionPhase in beat units; Abs(Sin(π·phase)) peaks on each beat — crisp JRPG hops.
        /// </summary>
        private static int BobPhase(float motionPhase, int impulse)
        {
            if (impulse <= 0)
                return 0;

            float wave = Mathf.Abs(Mathf.Sin(motionPhase * Mathf.PI));
            int amp;
            if (impulse == 1)
                amp = 2;
            else if (impulse == 2)
                amp = 4;
            else
                amp = 6; // Drop jump frames

            int bob = Mathf.RoundToInt(wave * amp);
            // Keep a tiny off-beat lift so the hall never reads as frozen while hot.
            if (bob == 0 && impulse >= 2)
                bob = 1;
            return bob;
        }

        /// <summary>Crisp hop. Amp is already the stage cap (never above 8).</summary>
        private static int BobStep(float phase, int amp)
        {
            if (amp <= 0)
                return 0;
            if (amp > 8)
                amp = 8;
            float wave = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
            return Mathf.RoundToInt(wave * amp);
        }

        /// <summary>Feet stay put. Torso and head shift 3px so the pier crowd leans.</summary>
        private void DrawLean(int x, int foot, Color32 color, out int headTop)
        {
            FillRect(x - 2, foot, 2, 7, color);
            FillRect(x + 1, foot, 2, 7, color);
            int lean = x + 3;
            FillRect(lean - 3, foot + 6, 6, 9, color);
            FillRect(lean - 2, foot + 14, 4, 6, color);
            headTop = foot + 20;
            FillRect(lean - 5, foot + 10, 2, 10, color);
            FillRect(lean + 3, foot + 10, 2, 10, color);
        }

        /// <summary>Narrow column, taller than a weak dancer. A 2px glass spike, no wide hat.</summary>
        private void DrawTallThin(int x, int foot, Color32 color, ClubPalette p, out int headTop)
        {
            FillRect(x - 2, foot, 2, 14, color);
            FillRect(x + 1, foot, 2, 14, color);
            FillRect(x - 2, foot + 13, 4, 12, color);
            FillRect(x - 1, foot + 24, 3, 6, color);
            headTop = foot + 30;
            FillRect(x - 4, foot + 16, 2, 14, color);
            FillRect(x + 3, foot + 16, 2, 14, color);
            FillRect(x, headTop, 2, 4, p.AccentA);
        }

        /// <summary>Hunched, feet together, crown at least 4px under the weak dancer.</summary>
        private void DrawSlump(int x, int foot, Color32 color, out int headTop)
        {
            FillRect(x - 2, foot, 2, 5, color);
            FillRect(x, foot, 2, 5, color);
            FillRect(x - 4, foot + 1, 2, 7, color);
            FillRect(x + 2, foot + 1, 2, 7, color);
            FillRect(x - 3, foot + 4, 6, 6, color);
            FillRect(x - 2, foot + 8, 4, 6, color);
            headTop = foot + 14;
        }

        /// <summary>Trying, not dancing. Arms stay inside the ribs. Width ≤ 12, height ≤ 26.</summary>
        private void DrawWeak(int x, int foot, Color32 color, bool leadLeft, out int headTop)
        {
            FillRect(x - 3, foot, 2, 7, color);
            FillRect(x + 1, foot, 2, 7, color);
            FillRect(x - 3, foot + 6, 6, 9, color);
            FillRect(x - 2, foot + 7, 2, 5, color);
            if (leadLeft)
                FillRect(x - 2, foot + 9, 2, 6, color);
            else
                FillRect(x, foot + 9, 2, 6, color);
            FillRect(x - 2, foot + 15, 4, 6, color);
            headTop = foot + 21;
        }

        /// <summary>One arm up. Column stays ≤ 16px so a trickle pocket does not become a packed row.</summary>
        private void DrawGroove(int x, int foot, Color32 color, bool leftUp, out int headTop)
        {
            FillRect(x - 5, foot, 3, 8, color);
            FillRect(x + 2, foot, 3, 8, color);
            FillRect(x - 4, foot + 7, 8, 7, color);
            if (leftUp)
                FillRect(x + 4, foot + 8, 3, 6, color);
            else
                FillRect(x - 7, foot + 8, 3, 6, color);

            FillRect(x - 3, foot + 12, 6, 6, color);
            headTop = foot + 18;
            int armBase = foot + 10;
            int armH = 16;
            if (leftUp)
                FillRect(x - 8, armBase, 3, armH, color);
            else
                FillRect(x + 5, armBase, 3, armH, color);
        }

        /// <summary>Both arms clear the crown by 8px. Outer pixels stay inside x−9..x+8.</summary>
        private void DrawPeak(int x, int foot, Color32 color, bool cheer, ClubPalette p, out int headTop)
        {
            FillRect(x - 5, foot, 3, 8, color);
            FillRect(x + 2, foot, 3, 8, color);
            FillRect(x - 4, foot + 7, 8, 7, color);
            FillRect(x - 3, foot + 12, 6, 6, color);
            headTop = foot + 18;
            int armBase = foot + 10;
            int armH = 16;
            FillRect(x - 9, armBase, 3, armH, color);
            FillRect(x + 6, armBase, 3, armH, color);
            if (cheer)
            {
                FillRect(x - 9, armBase + armH - 4, 4, 4, p.Mint);
                FillRect(x + 5, armBase + armH - 4, 4, 4, p.Mint);
            }
        }

        /// <summary>
        /// Unequal arms (about 16 vs 22). Kick is 4px out and up.
        /// Head shift is 0 when the hall is one organism.
        /// </summary>
        private void DrawTrash(
            int x,
            int foot,
            Color32 color,
            int variant,
            bool kick,
            bool cheer,
            bool synced,
            ClubPalette p,
            out int headTop)
        {
            int shift = 0;
            bool kickLeft = true;
            bool longLeft = true;
            if (!synced)
            {
                shift = ((variant % 3) - 1) * 2;
                kickLeft = (variant & 1) == 0;
                longLeft = ((variant >> 1) & 1) == 0;
            }

            if (kick && kickLeft)
            {
                FillRect(x - 9, foot + 4, 3, 6, color);
                FillRect(x + 2, foot, 3, 8, color);
            }
            else if (kick)
            {
                FillRect(x - 5, foot, 3, 8, color);
                FillRect(x + 6, foot + 4, 3, 6, color);
            }
            else if (longLeft)
            {
                FillRect(x - 6, foot, 3, 8, color);
                FillRect(x + 2, foot, 3, 7, color);
            }
            else
            {
                FillRect(x - 5, foot, 3, 7, color);
                FillRect(x + 3, foot, 3, 8, color);
            }

            FillRect(x - 4, foot + 7, 8, 7, color);
            int headY = foot + 12 + shift;
            FillRect(x - 3, headY, 6, 6, color);
            headTop = headY + 6;

            int crown = headTop - 1;
            int armBase = foot + 10;
            int shortH = (crown + 8) - armBase + 1;
            int longH = (crown + 14) - armBase + 1;
            if (longLeft)
            {
                FillRect(x - 9, armBase, 3, longH, color);
                FillRect(x + 6, armBase, 3, shortH, color);
                if (cheer)
                {
                    FillRect(x - 9, armBase + longH - 4, 4, 4, p.Mint);
                    FillRect(x + 5, armBase + shortH - 4, 4, 4, p.Mint);
                }
            }
            else
            {
                FillRect(x + 6, armBase, 3, longH, color);
                FillRect(x - 9, armBase, 3, shortH, color);
                if (cheer)
                {
                    FillRect(x + 5, armBase + longH - 4, 4, 4, p.Mint);
                    FillRect(x - 9, armBase + shortH - 4, 4, 4, p.Mint);
                }
            }
        }

        private void DrawAntenna(int x, int headTop, ClubPalette p)
        {
            // 1px of empty air, then 2×6. Same offset on every head in the row.
            FillRect(x - 1, headTop + 1, 2, 6, p.AccentA);
        }

        private void DrawArchetype(
            int x,
            int foot,
            int headTop,
            int headWidth,
            DancerKind kind,
            bool rim,
            ClubPalette p)
        {
            if (kind == DancerKind.Hood)
            {
                FillRect(x - 4, headTop, 8, 2, p.AccentADim);
                FillRect(x - 2, headTop + 2, 4, 2, p.AccentADim);
                FillRect(x - 1, headTop + 4, 2, 1, p.AccentADim);
            }
            else if (kind == DancerKind.Phones)
            {
                int skullLeft = headWidth <= 4 ? x - 2 : x - 3;
                int skullRight = skullLeft + headWidth - 1;
                FillRect(skullLeft - 4, headTop - 4, 4, 4, p.AccentA);
                FillRect(skullRight + 1, headTop - 4, 4, 4, p.AccentA);
                FillRect(skullLeft, headTop - 1, headWidth, 1, p.AccentA);
            }
            else if (kind == DancerKind.Scarf)
            {
                FillRect(x - 6, headTop - 9, 12, 3, p.AccentB);
            }
            else if (kind == DancerKind.Vest)
            {
                FillRect(x - 3, foot + 9, 3, 3, p.Brick);
                FillRect(x + 1, foot + 9, 3, 3, p.Brick);
            }
            else
            {
                FillRect(x - 4, headTop - 2, 8, 2, p.Amber);
            }

            if (rim && (kind == DancerKind.Phones || kind == DancerKind.Scarf))
                FillRect(x - 5, foot + 8, 1, 8, p.AccentA);
        }

        private void DrawSpeaker(int x, int y, Color32 cone, ClubPalette p)
        {
            FillRect(x, y, 36, 58, p.Panel);
            FillRect(x + 6, y + 32, 24, 18, p.Void);
            FillRect(x + 10, y + 36, 16, 10, cone);
            FillRect(x + 14, y + 39, 8, 4, p.Void);
            FillRect(x + 8, y + 10, 20, 8, p.Brick);
        }

        private void DrawLamp(int x, int y, Color32 bulb, ClubPalette p)
        {
            FillRect(x, y, 20, 16, p.Panel);
            FillRect(x + 4, y + 4, 12, 8, bulb);
        }

        private void DrawSign(int x, int y, Color32 neon, bool flash, ClubPalette p)
        {
            if (DrawClubIdentifier(x, y, neon, flash, p)) return;
            const int boardWidth = 168;
            const int boardHeight = 44;
            FillRect(x, y, boardWidth, boardHeight, p.Panel);
            // Reduced flash: border / glyph accent only — no full board fill strobe.
            Color32 glow = neon;
            if (flash)
            {
                FillRect(x + 4, y + 4, boardWidth - 8, 2, p.AccentA);
                FillRect(x + 4, y + boardHeight - 6, boardWidth - 8, 2, p.AccentA);
                glow = p.Mint;
            }

            FillRect(x, y, boardWidth, 4, glow);
            FillRect(x, y + boardHeight - 4, boardWidth, 4, glow);
            FillRect(x, y, 4, boardHeight, glow);
            FillRect(x + boardWidth - 4, y, 4, boardHeight, glow);

            Color32 ink = flash ? p.AccentA : neon;
            int center = x + boardWidth / 2;
            if (_theme == ClubTheme.BassFactory)
            {
                DrawWordLine(center, y + 24, "BASS", 2, 2, ink);
                DrawWordLine(center, y + 8, "FACTORY", 2, 2, ink);
            }
            else
            {
                string word;
                int scale;
                int gap;
                SignWord(_theme, out word, out scale, out gap);
                int baseline = y + (boardHeight - 5 * scale) / 2;
                DrawWordLine(center, baseline, word, scale, gap, ink);
            }

            if (_theme == ClubTheme.TheSignal)
                DrawSignalMastFigure(x, y + boardHeight, p);
        }

        private static void SignWord(ClubTheme theme, out string word, out int scale, out int gap)
        {
            switch (theme)
            {
                case ClubTheme.Warehouse:
                    word = "WAREHOUSE";
                    scale = 2;
                    gap = 2;
                    return;
                case ClubTheme.TheSignal:
                    word = "THE SIGNAL";
                    scale = 2;
                    gap = 2;
                    return;
                case ClubTheme.DreamLounge:
                    word = "DREAM";
                    scale = 3;
                    gap = 2;
                    return;
                case ClubTheme.RaveDistrict:
                    word = "RAVE";
                    scale = 4;
                    gap = 4;
                    return;
                case ClubTheme.ChromePier:
                    word = "PIER";
                    scale = 4;
                    gap = 4;
                    return;
                case ClubTheme.TheStaticThrone:
                    word = "THRONE";
                    scale = 3;
                    gap = 2;
                    return;
                case ClubTheme.GlassCathedral:
                    word = "GLASS";
                    scale = 3;
                    gap = 2;
                    return;
                case ClubTheme.NightExchange:
                    word = "EXCHANGE";
                    scale = 2;
                    gap = 2;
                    return;
                case ClubTheme.RoofRelay:
                    word = "ROOF";
                    scale = 4;
                    gap = 4;
                    return;
                case ClubTheme.FinalFestival:
                    word = "FESTIVAL";
                    scale = 2;
                    gap = 2;
                    return;
                default:
                    word = "NEON";
                    scale = 4;
                    gap = 4;
                    return;
            }
        }

        private static int WordWidth(string word, int scale, int gap)
        {
            int width = 0;
            bool pendingGap = false;
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                if (c == ' ')
                {
                    width += scale * 2;
                    pendingGap = false;
                    continue;
                }

                if (pendingGap)
                    width += gap;
                width += 5 * scale;
                pendingGap = true;
            }

            return width;
        }

        private void DrawWordLine(int centerX, int baseline, string word, int scale, int gap, Color32 ink)
        {
            int cursor = centerX - WordWidth(word, scale, gap) / 2;
            bool pendingGap = false;
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                if (c == ' ')
                {
                    cursor += scale * 2;
                    pendingGap = false;
                    continue;
                }

                if (pendingGap)
                    cursor += gap;
                string bits = GlyphBits(c);
                if (bits != null)
                    DrawBits(cursor, baseline, bits, scale, ink);
                cursor += 5 * scale;
                pendingGap = true;
            }
        }

        private void DrawBits(int x, int y, string bits, int scale, Color32 color)
        {
            if (bits == null || bits.Length != 25 || scale < 1)
                return;

            for (int row = 0; row < 5; row++)
            {
                int py = y + (4 - row) * scale;
                for (int col = 0; col < 5; col++)
                {
                    if (bits[row * 5 + col] == '1')
                        FillRect(x + col * scale, py, scale, scale, color);
                }
            }
        }

        private static string GlyphBits(char c)
        {
            switch (c)
            {
                case 'A': return "0111010001111111000110001";
                case 'B': return "1111010001111101000111110";
                case 'C': return "0111110000100001000001111";
                case 'D': return "1111010001100011000111110";
                case 'E': return "1111110000111101000011111";
                case 'F': return "1111110000111101000010000";
                case 'G': return "0111110000101111000101110";
                case 'H': return "1000110001111111000110001";
                case 'I': return "1111100100001000010011111";
                case 'L': return "1000010000100001000011111";
                case 'M': return "1000111011101011000110001";
                case 'N': return "1000111001101011001110001";
                case 'O': return "0111010001100011000101110";
                case 'P': return "1111010001111101000010000";
                case 'R': return "1111010001111101010010010";
                case 'S': return "0111110000011100000111110";
                case 'T': return "1111100100001000010000100";
                case 'U': return "1000110001100011000101110";
                case 'V': return "1000110001010100101000100";
                case 'W': return "1000110001101011010101010";
                case 'X': return "1000101010001000101010001";
                case 'Y': return "1000101010001000010000100";
                default: return null;
            }
        }

        /// <summary>
        /// Figure and arcs sit on the sign. They do not flash. The beam under the board is the pulse.
        /// </summary>
        private void DrawSignalMastFigure(int boardX, int boardTop, ClubPalette p)
        {
            int cx = boardX + 84;
            int y = boardTop;
            FillRect(cx - 3, y, 6, 4, p.AccentADim);
            FillRect(cx - 2, y + 4, 4, 6, p.AccentA);
            FillRect(cx - 5, y + 6, 3, 3, p.AccentA);
            FillRect(cx + 2, y + 6, 3, 3, p.AccentA);
            FillRect(cx - 2, y + 10, 4, 4, p.AccentA);
            FillRect(cx - 1, y + 14, 2, 8, p.AccentA);
            FillRect(cx - 4, y + 20, 8, 2, p.AccentA);
            FillRect(cx - 14, y + 8, 2, 2, p.AccentB);
            FillRect(cx - 16, y + 12, 2, 4, p.AccentB);
            FillRect(cx - 14, y + 18, 2, 2, p.AccentB);
            FillRect(cx + 12, y + 8, 2, 2, p.AccentB);
            FillRect(cx + 14, y + 12, 2, 4, p.AccentB);
            FillRect(cx + 12, y + 18, 2, 2, p.AccentB);
        }

        private void DrawFarRoom(ClubPalette p)
        {
            switch (_theme)
            {
                case ClubTheme.NeonBasement:
                    DrawPinkPosters(p);
                    break;
                case ClubTheme.Warehouse:
                    DrawSodiumLamps(p);
                    break;
                case ClubTheme.BassFactory:
                    DrawForgeRoom(p);
                    break;
                case ClubTheme.DreamLounge:
                    DrawLoungeCouches(p);
                    break;
                case ClubTheme.RaveDistrict:
                    DrawCrossingGantry(p);
                    break;
                case ClubTheme.ChromePier:
                    DrawPierCrane(p);
                    break;
                case ClubTheme.TheStaticThrone:
                    DrawThrone(p);
                    break;
                case ClubTheme.GlassCathedral:
                    DrawRoseWindow(p);
                    break;
                case ClubTheme.NightExchange:
                    DrawTickerBoard(p);
                    break;
                case ClubTheme.RoofRelay:
                    DrawRoofBeacon(p);
                    break;
                case ClubTheme.FinalFestival:
                    DrawBunting(p);
                    break;
            }
        }

        private void DrawPinkPosters(ClubPalette p)
        {
            DrawPoster(36, 96, p, true);
            DrawPoster(396, 96, p, false);
        }

        private void DrawPoster(int x, int y, ClubPalette p, bool smiley)
        {
            FillRect(x, y, 28, 36, p.AccentB);
            FillRect(x + 2, y + 2, 24, 32, p.Shadow);
            if (smiley)
            {
                FillRect(x + 8, y + 22, 4, 4, p.AccentB);
                FillRect(x + 16, y + 22, 4, 4, p.AccentB);
                FillRect(x + 8, y + 12, 4, 2, p.AccentB);
                FillRect(x + 12, y + 10, 4, 2, p.AccentB);
                FillRect(x + 16, y + 12, 4, 2, p.AccentB);
            }
            else
            {
                FillRect(x + 6, y + 14, 16, 4, p.AccentB);
                FillRect(x + 6, y + 18, 4, 8, p.AccentB);
                FillRect(x + 12, y + 18, 4, 12, p.AccentB);
                FillRect(x + 18, y + 18, 4, 8, p.AccentB);
            }
        }

        private void DrawSodiumLamps(ClubPalette p)
        {
            DrawHangLamp(64, 146, 22, p);
            DrawHangLamp(120, 146, 30, p);
            DrawHangLamp(360, 146, 30, p);
            DrawHangLamp(416, 146, 22, p);
        }

        private void DrawHangLamp(int x, int yoke, int drop, ClubPalette p)
        {
            FillRect(x, yoke - drop, 2, drop, p.Brick);
            FillRect(x - 6, yoke - drop - 8, 14, 8, p.AccentADim);
            FillRect(x - 4, yoke - drop - 6, 10, 4, p.AccentA);
        }

        private void DrawForgeRoom(ClubPalette p)
        {
            FillRect(0, 160, Width, 2, p.AccentB);
            FillRect(0, 152, Width, 2, p.Panel);
            for (int x = 8; x < Width; x += 48)
                FillRect(x, 152, 2, 10, p.AccentB);
            DrawVent(18, 108, p);
            DrawVent(438, 108, p);
            FillRect(200, 72, 80, 16, p.Shadow);
            FillRect(208, 76, 64, 8, p.AccentA);
            FillRect(220, 78, 40, 4, p.Amber);
        }

        private void DrawVent(int x, int y, ClubPalette p)
        {
            FillRect(x, y, 24, 24, p.Panel);
            FillRect(x + 4, y + 4, 16, 16, p.Shadow);
            FillRect(x + 10, y + 4, 4, 16, p.AccentB);
            FillRect(x + 4, y + 10, 16, 4, p.AccentB);
            FillRect(x + 10, y + 10, 4, 4, p.AccentA);
        }

        private void DrawLoungeCouches(ClubPalette p)
        {
            DrawCouch(52, 44, p);
            DrawCouch(364, 44, p);
        }

        private void DrawCouch(int x, int y, ClubPalette p)
        {
            FillRect(x, y, 64, 10, p.AccentBDim);
            FillRect(x, y + 10, 64, 16, p.Brick);
            FillRect(x + 4, y + 14, 56, 8, p.Shadow);
            FillRect(x, y, 6, 22, p.Panel);
            FillRect(x + 58, y, 6, 22, p.Panel);
            FillRect(x + 4, y - 4, 4, 4, p.Shadow);
            FillRect(x + 56, y - 4, 4, 4, p.Shadow);
        }

        private void DrawCrossingGantry(ClubPalette p)
        {
            FillRect(36, 146, 408, 4, p.Brick);
            FillRect(36, 146, 4, 12, p.Brick);
            FillRect(440, 146, 4, 12, p.Brick);
            FillRect(78, 134, 16, 12, p.Panel);
            FillRect(82, 136, 8, 6, p.AccentA);
            FillRect(386, 134, 16, 12, p.Panel);
            FillRect(390, 136, 8, 6, p.AccentB);
        }

        private void DrawPierCrane(ClubPalette p)
        {
            FillRect(48, 80, 6, 76, p.Panel);
            FillRect(48, 154, 96, 4, p.Brick);
            FillRect(140, 128, 2, 26, p.AccentB);
            FillRect(134, 124, 14, 4, p.AccentA);
        }

        private void DrawThrone(ClubPalette p)
        {
            FillRect(188, 42, 104, 8, p.Panel);
            FillRect(188, 42, 8, 24, p.StageEdge);
            FillRect(284, 42, 8, 24, p.StageEdge);
            FillRect(196, 50, 28, 36, p.Brick);
            FillRect(256, 50, 28, 36, p.Brick);
            FillRect(204, 80, 12, 6, p.AccentB);
            FillRect(264, 80, 12, 6, p.AccentB);
        }

        private void DrawRoseWindow(ClubPalette p)
        {
            int cx = 240;
            int cy = 152;
            FillRect(cx - 2, cy - 10, 4, 20, p.AccentA);
            FillRect(cx - 10, cy - 2, 20, 4, p.AccentB);
            FillRect(cx - 8, cy - 8, 4, 4, p.AccentA);
            FillRect(cx + 4, cy - 8, 4, 4, p.AccentB);
            FillRect(cx - 8, cy + 4, 4, 4, p.AccentB);
            FillRect(cx + 4, cy + 4, 4, 4, p.AccentA);
            FillRect(cx - 14, cy - 1, 4, 2, p.StageEdge);
            FillRect(cx + 10, cy - 1, 4, 2, p.StageEdge);
            FillRect(cx - 1, cy + 12, 2, 4, p.StageEdge);
            FillRect(cx - 1, cy - 16, 2, 4, p.StageEdge);
        }

        private void DrawTickerBoard(ClubPalette p)
        {
            FillRect(24, 108, 100, 40, p.Panel);
            FillRect(28, 112, 92, 32, p.Shadow);
            for (int row = 0; row < 4; row++)
            {
                int y = 136 - row * 8;
                Color32 lit = (row & 1) == 0 ? p.AccentA : p.AccentB;
                FillRect(32, y, 20 + row * 8, 2, lit);
                FillRect(70, y, 36 - row * 6, 2, p.AccentADim);
            }
        }

        private void DrawRoofBeacon(ClubPalette p)
        {
            FillRect(0, 100, 28, 44, p.Panel);
            FillRect(452, 104, 28, 40, p.Brick);
            FillRect(8, 124, 6, 8, p.AccentBDim);
            FillRect(460, 128, 6, 8, p.AccentADim);
            FillRect(230, 156, 20, 8, p.AccentA);
            FillRect(236, 158, 8, 4, p.Amber);
        }

        private void DrawBunting(ClubPalette p)
        {
            bool gold = true;
            for (int x = 24; x < Width - 16; x += 16)
            {
                Color32 c = gold ? p.AccentA : p.AccentB;
                FillRect(x, 146, 12, 2, c);
                FillRect(x + 2, 144, 8, 2, c);
                FillRect(x + 4, 142, 4, 2, c);
                gold = !gold;
            }
        }

        private void Fill(Color32 color)
        {
            for (int i = 0; i < _pixels.Length; i++)
                _pixels[i] = color;
        }

        private void FillRect(int x, int y, int width, int height, Color32 color)
        {
            int x1 = Mathf.Clamp(x, 0, Width);
            int y1 = Mathf.Clamp(y, 0, Height);
            int x2 = Mathf.Clamp(x + width, 0, Width);
            int y2 = Mathf.Clamp(y + height, 0, Height);
            for (int py = y1; py < y2; py++)
            {
                int row = py * Width;
                for (int px = x1; px < x2; px++)
                    _pixels[row + px] = color;
            }
        }

        private void BlendRect(int x, int y, int width, int height, Color32 color)
        {
            int x1 = Mathf.Clamp(x, 0, Width);
            int y1 = Mathf.Clamp(y, 0, Height);
            int x2 = Mathf.Clamp(x + width, 0, Width);
            int y2 = Mathf.Clamp(y + height, 0, Height);
            int srcA = color.a;
            if (srcA <= 0)
                return;
            int inv = 255 - srcA;
            for (int py = y1; py < y2; py++)
            {
                int row = py * Width;
                for (int px = x1; px < x2; px++)
                {
                    Color32 dst = _pixels[row + px];
                    _pixels[row + px] = new Color32(
                        (byte)((color.r * srcA + dst.r * inv) / 255),
                        (byte)((color.g * srcA + dst.g * inv) / 255),
                        (byte)((color.b * srcA + dst.b * inv) / 255),
                        255);
                }
            }
        }
    }
}
