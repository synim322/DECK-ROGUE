using DeckRogue.Client;
using UnityEngine;

namespace DeckRogue.Audio
{
    // One static club patch per look change; the moving art uses the existing 480×168 raster.
    // These are fictional production designs, not portraits, logos or recreations of real clubs.
    public sealed partial class PixelClubView
    {
        private Color32[] _pressureRig, _pressureDance;
        private const int RigHeight = 90, RigCount = 4;
        private string _pressTitle;
        private uint _pressPrint;
        private int _pressShape, _pressBar, _pressLevel, _programVisualKey;
        private bool _hasProgramMix;
        private float _pressBass, _pressPerc, _pressMusic, _pressBalance;

        private void LoadPressureArt()
        {
            var rig = Resources.Load<Texture2D>("PressureRigs");
            if (rig != null && rig.width == Width && rig.height == RigHeight * RigCount)
                _pressureRig = rig.GetPixels32();
            var dancers = Resources.Load<Texture2D>("PressureDance");
            if (dancers != null && dancers.width == CastWidth * CastFrames && dancers.height == CastHeight * 3 * CastPeople)
                _pressureDance = dancers.GetPixels32();
        }

        private void InstallPressureRig(ClubTheme theme)
        {
            if (_pressureRig == null || _hallArt == null) return;
            int art, top;
            switch (theme)
            {
                case ClubTheme.NeonBasement: art = 0; top = 56; break;
                case ClubTheme.Warehouse: art = 1; top = 50; break;
                case ClubTheme.BassFactory: art = 2; top = 62; break;
                case ClubTheme.TheSignal: art = 3; top = 60; break;
                case ClubTheme.DreamLounge: art = 0; top = 61; break;
                case ClubTheme.RaveDistrict: art = 1; top = 56; break;
                case ClubTheme.ChromePier: art = 3; top = 52; break;
                case ClubTheme.TheStaticThrone: art = 2; top = 55; break;
                case ClubTheme.GlassCathedral: art = 1; top = 59; break;
                case ClubTheme.NightExchange: art = 0; top = 53; break;
                case ClubTheme.RoofRelay: art = 3; top = 54; break;
                default: art = 2; top = 57; break;
            }
            int source = (RigCount - 1 - art) * RigHeight * Width;
            int target = (Height - top - RigHeight) * Width;
            for (int i = 0; i < RigHeight * Width; i++)
            {
                Color32 fg = _pressureRig[source + i];
                if (fg.a == 0) continue;
                if (fg.a == 255) { _hallArt[target + i] = fg; continue; }
                Color32 bg = _hallArt[target + i];
                int a = fg.a, b = 255 - a;
                _hallArt[target + i] = new Color32((byte)((fg.r*a + bg.r*b + 127)/255),
                    (byte)((fg.g*a + bg.g*b + 127)/255), (byte)((fg.b*a + bg.b*b + 127)/255), 255);
            }
        }

        // A pocket by a sub, room to pass behind a pair, and a different front cluster in each room.
        // Old/new population layouts share this path, so exit walkers start where they were standing.
        private static readonly int[,] FloorPockets =
        {
            { 66, 104, 128, 192, 230, 257, 336, 398, 85, 148, 172, 245, 308, 339, 411 },
            { 56, 103, 128, 209, 278, 302, 354, 397, 79, 159, 186, 271, 336, 361, 416 },
            { 57, 84, 150, 195, 223, 307, 337, 395, 96, 123, 194, 273, 302, 363, 414 },
            { 48, 96, 123, 178, 207, 284, 348, 405, 69, 113, 171, 282, 325, 376, 414 }
        };
        private static readonly int[] RelayWall = { 41,67,92,118,149,178,205,276,302,327,352,377,401,428 };
        private static readonly int[] RailDepth = { 38,30,36,43,29,33,41,31,39,34,27,42,31,37 };
        private static readonly int[] FrontDepth = { 14,22,17,8,19,12,23 };
        private int LayoutDancers(int heads, int[] xs, int[] feet)
        {
            int n=LayoutLadder(Mathf.Clamp(heads,1,xs.Length),xs,feet);
            if (heads < 3 || (heads > 6 && heads != 15 && heads != 21) || _theme == ClubTheme.TheStaticThrone) return n;
            int room = (int)_theme, plan = room % 4;
            if (heads < 15)
            {
                for (int i=0; i<n; i++)
                {
                    xs[i]+=((i*5+room*3)%7)-3;
                    feet[i]+=((i*7+room*2)%9)-4;
                }
                return n;
            }
            int back = n-7;
            for (int i=0; i<n; i++)
            {
                bool near=i>=back;
                if (heads==15 || near)
                    xs[i]=FloorPockets[plan,near?8+i-back:i];
                else if (_theme==ClubTheme.TheSignal)
                    xs[i]=RelayWall[i];
                else
                {
                    float bunch = Mathf.Sin((i+plan*.66f)*2.12f)*6.5f + Mathf.Cos((i+plan)*.9f)*3.5f;
                    xs[i]=Mathf.RoundToInt(Width*.5f+(xs[i]-Width*.5f)*.92f+bunch);
                }
                if (room > 3 && _theme!=ClubTheme.TheSignal)
                    xs[i]+=((room*11+i*5)%9)-4;
                feet[i]=near?FrontDepth[(i-back+room*2)%7]:RailDepth[(i+room*3)%14];
            }
            return n;
        }

        // Ordinary clubs get a lit metal nameplate rather than a giant blank panel covering the
        // actual building. Keep the two bosses' symbolic stage boards and the festival marquee.
        private bool DrawClubIdentifier(int x, int y, Color32 neon, bool flash, ClubPalette p)
        {
            if (_pressureRig == null || _hallArt==null || _theme==ClubTheme.TheSignal ||
                _theme==ClubTheme.TheStaticThrone || _theme==ClubTheme.FinalFestival) return false;
            string name;
            int scale, gap;
            SignWord(_theme, out name, out scale, out gap);
            if (_theme==ClubTheme.NeonBasement) name="NEON BASEMENT";
            if (_theme==ClubTheme.BassFactory) name="BASS FACTORY";
            const int typeSize = 1, tracking = 2;
            int w = WordWidth(name,typeSize,tracking) + 18, cx = x+84, baseY = y+19;
            Color32 metal=p.Shadow; metal.a=220;
            BlendRect(cx-w/2,baseY-4,w,14,metal);
            Color32 rail=p.Brick; rail.a=175;
            BlendRect(cx-w/2,baseY+9,w,1,rail);
            Color32 ink=Color.Lerp(flash?p.Mint:neon, new Color32(215,218,204,255), .51f);
            DrawWordLine(cx,baseY,name,typeSize,tracking,ink);
            FillRect(cx-w/2+2,baseY+1,2,2,flash?p.Mint:p.AccentADim);
            FillRect(cx+w/2-4,baseY+1,2,2,flash?p.Mint:p.AccentBDim);
            return true;
        }

        private void SetPressingLevels(BoothSnapshot s, float a, float b, bool hidden)
        {
            // A turning platter need not feed the audience. No phantom projector on a closed line.
            float ea = Mathf.Max(s.A.BassKilled ? 0f : 1f, Mathf.Max(s.PercA, s.MusicA));
            float eb = Mathf.Max(s.B.BassKilled ? 0f : 1f, Mathf.Max(s.PercB, s.MusicB));
            _hasProgramMix = s.HasProgramMix;
            // Program* is supplied by the same gain/filter path the two playing decks use.
            // Legacy art fixtures do not set it; they use their authored readout instead.
            float mix = a*ea + b*eb, denom = Mathf.Max(.001f, a+b);
            _pressBass = Mathf.Clamp01(_hasProgramMix ? s.ProgramBass :
                ((s.A.BassKilled ? 0f : a) + (s.B.BassKilled ? 0f : b))/denom);
            _pressPerc = Mathf.Clamp01(_hasProgramMix ? s.ProgramPerc : (s.PercA*a + s.PercB*b)/denom);
            _pressMusic = Mathf.Clamp01(_hasProgramMix ? s.ProgramMusic : (s.MusicA*a + s.MusicB*b)/denom);
            _pressBalance = Mathf.Clamp(_hasProgramMix ? s.ProgramBalance : (b-a)/denom, -1f, 1f);
            int level = hidden ? 0 : Mathf.RoundToInt(15f * Mathf.Clamp01(_hasProgramMix ? s.ProgramLevel : mix));
            int visualKey = Mathf.RoundToInt(_pressBass*12f) + 17*Mathf.RoundToInt(_pressPerc*12f)
                + 269*Mathf.RoundToInt(_pressMusic*12f) + 4093*Mathf.RoundToInt((_pressBalance+1f)*8f);
            if (visualKey != _programVisualKey) _drawnBeat = -1;
            _programVisualKey = visualKey;
            int bar = Mathf.Clamp(s.BarInPhrase, 0, 7);
            if (level != _pressLevel || bar != _pressBar) _drawnBeat = -1;
            _pressLevel = level; _pressBar = bar;
        }

        private void CuePressing(string id)
        {
            if (_pressTitle == id) return;
            _pressTitle = id;
            uint h = 2166136261u;
            if (id != null)
                for (int i = 0; i < id.Length; i++) h = unchecked((h ^ id[i]) * 16777619u);
            _pressPrint = h;
            // Each catalogue number has its own stencil, geometry offsets, ray spacing and dance cue.
            // Art-direct the motif rather than assigning a random colour to the track.
            switch (id)
            {
                case "track_neon_pulse": case "track_night_tram": case "track_freight_lift":
                case "track_hardline_yellow": case "track_press_line": case "track_market_click":
                    _pressShape = 0; break; // passing gates
                case "track_bass_reactor": case "track_foundry_drop": case "track_favor_bass":
                case "track_torque_drum": case "track_ratchet_works": case "track_throne_hum":
                    _pressShape = 1; break; // descending machine pistons
                case "track_warehouse_line": case "track_return_duct": case "track_pier_roll":
                case "track_ledger_tick": case "track_night_ledger": case "track_district_hat":
                    _pressShape = 2; break; // punched shutters
                case "track_signal_carrier": case "track_signal_breach": case "track_relay_dub":
                case "track_city_static": case "track_void_static": case "track_static_crown":
                    _pressShape = 3; break; // transmitter / receiver
                case "track_strobe_grid": case "track_festival_grid": case "track_prism_pane":
                case "track_mirror_shunt": case "track_phase_fault": case "track_carbon_copy":
                    _pressShape = 4; break; // shifting lattice
                case "track_chrome_wake": case "track_pier_salt": case "track_salt_chrome":
                case "track_tide_click": case "track_glass_rain": case "track_prism_choir":
                    _pressShape = 5; break; // falling splinters
                case "track_exchange_acid": case "track_voltage_alley": case "track_redline_siren":
                case "track_yellow_siren": case "track_siren_sub": case "track_skywire":
                case "track_sky_cable": case "track_cold_cathode":
                    _pressShape = 6; break; // sagging wire
                case "track_amber_bloom": case "track_afterglow_key": case "track_lounge_key":
                case "track_velvet_room": case "track_velvet_hush": case "track_city_choir":
                case "track_festival_anthem": case "track_nave_pad": case "track_choir_dust":
                    _pressShape = 7; break; // petals in side light
                case "track_dusk_pad": case "track_smoke_column": case "track_afterhours":
                case "track_roof_hum": case "track_wind_hat": case "track_mutabor_pulse":
                case "track_crown_loop": _pressShape = 8; break; // low hanging vapour
                default: _pressShape = (int)(h % 9u); break; // future local pressings also get a usable scene cue
            }
        }

        // Tiny two-projector line pieces. They live at the sides, behind the cast and the reward body,
        // never over the central sign or HUD. No screen flashes; reduced flashing freezes both fixtures.
        private void DrawPressingEvent(string id, float phase)
        {
            CuePressing(id);
            if (_pressLevel == 0 || !_mixLive || _mixFault || string.IsNullOrEmpty(id)) return;
            bool still = GameSettings.ReducedFlashing || _theme == ClubTheme.TheStaticThrone;
            float clock = still ? 0.6f : phase + _pressBar * 4f;
            float baseT = Mathf.Repeat(clock * (0.25f + ((_pressPrint >> 8) & 1u) * 0.125f), 1f);
            int spread = (int)(_pressPrint >> 19 & 3u);
            int count = 3 + (int)(_pressPrint >> 12 & 1u);
            Color32 color = Color.Lerp(_pal.AccentA, _pal.AccentB, (_pressPrint & 7u)/10f);
            color.a = (byte)(29 + _pressLevel * (still ? 3 : 5));
            Color32 dim = color; dim.a = (byte)(color.a * .44f);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 100 : 378, y = 81 + (int)(_pressPrint >> 22 & 3u);
                int dir = side == 0 ? 1 : -1;
                float t = Mathf.Repeat(baseT + (side == 1 ? .35f : 0f), 1f);
                // With bass cut the shaft is physically shorter, melody/perc trims soften independent strokes.
                int throwY = 3 + Mathf.RoundToInt(4f * _pressBass);
                for (int j = 0; j < count; j++)
                {
                    float q = Mathf.Repeat(t + j/(float)count, 1f);
                    int off = Mathf.RoundToInt(q * (23 + spread*2));
                    int v = Mathf.RoundToInt(Mathf.Sin(q * 2f * Mathf.PI) * throwY);
                    int dx = x + (j-1)*(6+spread)*dir;
                    Color32 ink = (j == 0 || j == count-1) ? color : dim;
                    switch (_pressShape)
                    {
                        case 0:
                            int gate = x + dir*(off-13);
                            Stroke(gate-5*dir, y-5, gate, y, ink);
                            Stroke(gate, y, gate-5*dir, y+5, ink); break;
                        case 1:
                            int shaft = y+6-v;
                            Stroke(dx, y+12, dx, shaft, dim);
                            BlendRect(dx-2, shaft-3, 5, 3, ink); break;
                        case 2:
                            Stroke(dx-3, y-7, dx-3+off/5, y+6, ink);
                            BlendRect(dx-3+off/5, y+7, 5, 1, dim); break;
                        case 3:
                            int r=3+off/2, band = Mathf.Max(2,r/2);
                            Stroke(x-r,y-band,x-band,y-r,ink); Stroke(x-band,y-r,x+band,y-r,dim);
                            Stroke(x+band,y-r,x+r,y-band,ink);
                            Stroke(x+r,y+band,x+band,y+r,dim); Stroke(x-band,y+r,x-r,y+band,ink); break;
                        case 4:
                            Stroke(dx-5,y-7,dx+5,y+7,ink);
                            Stroke(dx-5+v/2,y+7,dx+6+v/2,y-7,dim); break;
                        case 5:
                            int rain = y+13-off;
                            Stroke(dx-3,rain+3,dx+2,rain-2,ink); BlendRect(dx+3,rain-4,2,1,dim); break;
                        case 6:
                            Stroke(dx-5,y+v,dx,y+v/2,ink); Stroke(dx,y+v/2,dx+5,y+v/3,ink);
                            BlendRect(dx-4,y+v-1,2,2,dim); break;
                        case 7:
                            int tilt = 3+off/4;
                            Stroke(x,y,x+(j-2)*tilt,y+8+v,ink); Stroke(x+(j-2)*tilt,y+8+v,x+(j-2)*5,y+2,dim); break;
                        default:
                            Stroke(dx-6,y+v/2,dx-2,y+v,dim);
                            Stroke(dx-2,y+v,dx+4,y+v,ink); Stroke(dx+4,y+v,dx+7,y+v/2,dim); break;
                    }
                }
                // Visible, non-repeating 2-row punch-card. Printing is constant during a crossover;
                // brighter row follows the player's MUSIC/PERC trims, not the elapsed-time glow.
                for (int bit=0; bit<16; bit++)
                {
                    int channels = (int)(_pressPrint >> (bit+side*16) & 1u);
                    if (channels == 0) continue;
                    Color32 dot = color; dot.a = (byte)(color.a*(bit<8?_pressMusic:_pressPerc));
                    BlendRect(x-12+(bit%8)*3, y-14-(bit/8)*3, 2, 1, dot);
                }
            }
        }

        private void Stroke(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx=Mathf.Abs(x1-x0), dy=-Mathf.Abs(y1-y0);
            int sx=x0<x1?1:-1, sy=y0<y1?1:-1, error=dx+dy;
            for (;;)
            {
                BlendRect(x0,y0,1,1,c);
                if (x0==x1 && y0==y1) return;
                int twice=error*2;
                if(twice>=dy){error+=dy; x0+=sx;}
                if(twice<=dx){error+=dx; y0+=sy;}
            }
        }

        private void ReactPressingDance(ref int x, ref int foot, int person, ref DanceMove move, ref float phase)
        {
            if (_pressLevel == 0 || _pressureDance == null || string.IsNullOrEmpty(_pressTitle)) return;
            if (GameSettings.ReducedFlashing || _theme == ClubTheme.TheStaticThrone) return;
            // Two or three neighbours answer first, others keep breathing/stepping at their own rate.
            int side = x < Width/2 ? -1 : 1;
            // Weight transfer toward the loudspeaker carrying the cue. A shut off-air line cannot cause a lean.
            if (_hasProgramMix) x += Mathf.RoundToInt(_pressBalance * (side*_pressBalance > 0f ? 3f : 1f));
            // The pulse comes from the audio-clock phase. Different controls change the front line's feet,
            // shoulder timing and reach without manufacturing cheer or points.
            foot += Mathf.RoundToInt(_pressBass * (1f - Mathf.Cos(phase*Mathf.PI*2f)) * .85f);
            phase += _pressPerc * (person % 2 == 0 ? .08f : -.06f);
            int cohort = (person + (int)(_pressPrint & 3u)) % 5;
            if (_eventStrength > .35f) return;
            if (cohort == 4)
            {
                // A quiet pocket stays with the record; a drop can still lift them with everybody else.
                move=DanceMove.Nod; phase=phase*.5f+person*.09f; return;
            }
            if (cohort > 2) return;
            int shape = _pressShape;
            float personal = ((person * 5 + (int)(_pressPrint >> 16 & 7u)) % 9) * .042f;
            phase += personal + (cohort == 1 ? .125f : 0f);
            if (_pressBass > .23f && cohort != 2 && (shape == 1 || shape == 4 || shape == 7))
            {
                move = DanceMove.Jack;
                foot += Mathf.RoundToInt(Mathf.Sin(phase*Mathf.PI*2f)*1.3f);
            }
            else if (_pressPerc > .22f && (shape == 0 || shape == 2 || shape == 5 || cohort == 0))
            {
                move = DanceMove.HeelToe;
                x += Mathf.RoundToInt(Mathf.Sin(phase*Mathf.PI)*1.8f);
            }
            else if (_pressMusic > .20f)
            {
                move = DanceMove.Signal;
                if (cohort == 2) phase += .5f;
            }
        }
    }
}
