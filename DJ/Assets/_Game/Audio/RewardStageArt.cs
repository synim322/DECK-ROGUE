using System.Collections.Generic;
using DeckRogue.Core.Audio;
using UnityEngine;

namespace DeckRogue.Audio
{
    internal static class RewardStageArt
    {
        // Rows run from the top of the prop to its feet. The two moving inks
        // alternate on the bass beat, e.g. the crucible stream and fan blades.
        private static readonly Dictionary<RewardBody.Kind, string[]> Scenes = new Dictionary<RewardBody.Kind, string[]>
        {
            { RewardBody.Kind.TeslaCoil, new[]
                {
                    "...+++++.....",
                    "..+*****+....",
                    "...+++++..1..",
                    ".....#...12..",
                    "...ccccc..2..",
                    "....ccc...12.",
                    "...ccccc...1.",
                    "....ccc......",
                    "...ccccc.....",
                    "..#######....",
                    "..c##++##....",
                    ".#########..."
                }
            },
            { RewardBody.Kind.Metronome, new[]
                {
                    "......+......",
                    ".....+#+.....",
                    ".....###..1..",
                    "....c###.1...",
                    "....c###1....",
                    "...c2##1##...",
                    "...c#2+###...",
                    "..c###2####..",
                    "..c###*####..",
                    ".cc#########.",
                    ".c###+++####.",
                    ".###########."
                }
            },
            { RewardBody.Kind.Crucible, new[]
                {
                    "..##.....##..",
                    "..cc.....cc..",
                    "...c+++++c...",
                    "..#*******+..",
                    "...#######++.",
                    "....#####..1.",
                    ".....###...2.",
                    "...........1.",
                    ".........22..",
                    "........c++c.",
                    ".......######"
                }
            },
            { RewardBody.Kind.KeyholeDoor, new[]
                {
                    "....+++++....",
                    "...+ccccc+...",
                    "..+c#####c+..",
                    "..cc#####cc..",
                    "..cc##*##cc..",
                    "..cc##+##cc..",
                    "..cc#####cc..",
                    "..cc####+cc..",
                    "..cc#####cc..",
                    "..cc#####cc..",
                    ".ccccccccccc.",
                    "...11++22....",
                    "..11++++22..."
                }
            },
            { RewardBody.Kind.PivotMirror, new[]
                {
                    "......+++....",
                    "....++cc#+...",
                    "..++cc1#c+...",
                    "..+cc1#2c+...",
                    "..+c1#2cc+...",
                    "..+c#2cc++...",
                    "..+c#c++.....",
                    "...+++.......",
                    "....##.......",
                    "...c##.......",
                    "..cccccc....."
                }
            },
            { RewardBody.Kind.Dish, new[]
                {
                    ".........2.2.",
                    ".......1..2..",
                    ".....1..1....",
                    "..c......*...",
                    "..cc....+#...",
                    "..ccc..+.....",
                    "...cccc...c..",
                    "....cccccc...",
                    ".....###.....",
                    ".....#c#.....",
                    "....#c###....",
                    "...#######..."
                }
            },
            { RewardBody.Kind.UprightPiano, new[]
                {
                    "..++++++++...",
                    "..c######c...",
                    "..c#++++#c...",
                    "..c######c...",
                    "..c######c...",
                    ".c*1*2*1*2*..",
                    ".cccccccccc..",
                    "..#c#####c...",
                    "..#c.....c...",
                    ".###....###.."
                }
            },
            { RewardBody.Kind.HiHat, new[]
                {
                    ".......*.....",
                    ".......c.....",
                    "....11.c.11..",
                    "...++++*++++.",
                    "..ccccc*ccccc",
                    "...22..c..22.",
                    ".......c.....",
                    ".......c.....",
                    ".......c.....",
                    "......c#c....",
                    "....cc.#.cc.."
                }
            },
            { RewardBody.Kind.SubCabinet, new[]
                {
                    "..ccccccccc..",
                    "..c#######c..",
                    "..c#1+*+2#c..",
                    "..c#2+++1#c..",
                    "..c#######c..",
                    "..c#1ccc2#c..",
                    "..c1c###c2c..",
                    "..c+c#*#c+c..",
                    "..c2c###c1c..",
                    "..c#2ccc1#c..",
                    "..ccccccccc..",
                    "...##...##..."
                }
            },
            { RewardBody.Kind.PaddleWheel, new[]
                {
                    "....ccccc....",
                    "..cc1.#.2cc..",
                    ".cc.1.#.2.cc.",
                    ".c..21#12..c.",
                    ".c###c*c###c.",
                    ".c..12#21..c.",
                    ".cc.2.#.1.cc.",
                    "..cc2.#.1cc..",
                    "....ccccc....",
                    "..##..#..##..",
                    ".ccccc#ccccc."
                }
            },
            { RewardBody.Kind.Speedboat, new[]
                {
                    ".......*.....",
                    ".......c.....",
                    ".....ccccc...",
                    "....c##cc#c..",
                    "..ccccccccccc",
                    "..#+++++++##.",
                    "...########..",
                    "..1111..222..",
                    ".222..1111..."
                }
            },
            { RewardBody.Kind.PipeOrgan, new[]
                {
                    "......c......",
                    "....c.c.c....",
                    "..c.c.c.c.c..",
                    "..c.c.c.c.c..",
                    "..c+c+c+c+c..",
                    "..c#c#c#c#c..",
                    "..c#c#c#c#c..",
                    "..c#c#c#c#c..",
                    ".cc1*2*1*2cc.",
                    "..#########..",
                    "..##.....##.."
                }
            },
            { RewardBody.Kind.Till, new[]
                {
                    "....+***+....",
                    "....+1#2+....",
                    "....+++++....",
                    "......#......",
                    "....cccccc...",
                    "...c*1*2*#c..",
                    "..c*2*1*##c..",
                    ".ccccccccccc.",
                    ".c##++++###c.",
                    ".c#########c.",
                    ".ccccccccccc."
                }
            },
            { RewardBody.Kind.VentFan, new[]
                {
                    "...ccccccc...",
                    "..c#######c..",
                    ".c##11#22##c.",
                    ".c#111#222#c.",
                    ".c##22*11##c.",
                    ".c#222#111#c.",
                    ".c##22#11##c.",
                    "..c#######c..",
                    "...ccccccc...",
                    "...##...##...",
                    "..#########.."
                }
            },
            { RewardBody.Kind.Retort, new[]
                {
                    ".....ccc.....",
                    ".....c#c.....",
                    ".....c2c.....",
                    ".....c1c.....",
                    "....c#2#c....",
                    "...c#1#2#c...",
                    "..c##2#1##c..",
                    ".c#+++++++#c.",
                    ".c+++++++++c.",
                    "..ccccccccc..",
                    "...##...##..."
                }
            },
            { RewardBody.Kind.TapeEcho, new[]
                {
                    "..ccccccccc..",
                    ".c#########c.",
                    ".c#1*2#2*1#c.",
                    ".c#2+1#1+2#c.",
                    ".c##c###c##c.",
                    ".c###ccc###c.",
                    ".c#########c.",
                    ".c#**##+++#c.",
                    "..ccccccccc..",
                    "..##.....##.."
                }
            },
            { RewardBody.Kind.PrintingPress, new[]
                {
                    "....*****....",
                    "....*1#2*....",
                    "....*2#1*....",
                    "..ccccccccc..",
                    "..c#######c..",
                    "..c#+++++#c..",
                    "..ccc***ccc..",
                    "....*1#2*....",
                    "....*2#1*....",
                    "...*****.....",
                    "..#####......"
                }
            },
            { RewardBody.Kind.CableCar, new[]
                {
                    "11ccccccc2222",
                    ".....#.......",
                    ".....cc......",
                    "....c##c.....",
                    "..ccccccccc..",
                    "..c**c**c*c..",
                    "..c##c##c#c..",
                    "..c+++++++c..",
                    "..c#######c..",
                    "...ccccccc..."
                }
            },
            { RewardBody.Kind.Coronation, new[]
                {
                    "..*...*...*..",
                    "..+..+++..+..",
                    "..++.+#+.++..",
                    "..+#++#++#+..",
                    "..+##1*2##+..",
                    "..+++++++++..",
                    "....1...2....",
                    "...2.....1...",
                    "..ccccccccc..",
                    "...c#####c...",
                    "...c#####c...",
                    "..ccccccccc.."
                }
            },
            { RewardBody.Kind.ParadeFloat, new[]
                {
                    "..c.......c..",
                    "..c11..22.c..",
                    "..c111222.c..",
                    "..c.12*21.c..",
                    "..c..2+1..c..",
                    "..c...+...c..",
                    "..c..+++..c..",
                    ".ccccccccccc.",
                    ".c+*+*+*+*+c.",
                    ".###########.",
                    "..c*c...c*c.."
                }
            }
        };

        private static readonly Color32 Shadow = new Color32(38, 31, 62, 255);
        private static readonly Color32 Chrome = new Color32(94, 178, 253, 255);
        private static readonly Color32 Copper = new Color32(253, 168, 118, 255);
        private static readonly Color32 Glint = new Color32(255, 238, 199, 255);

        public static void Stamp(Color32[] pixels, int width, int floor, RewardBody.Kind kind, int beat, bool animate)
        {
            if (!Scenes.TryGetValue(kind, out string[] rows))
                return;

            const int scale = 3;
            int left = (width - 13 * scale) / 2;
            bool alternate = animate && (beat & 1) != 0;
            for (int row = 0; row < rows.Length; row++)
            {
                string line = rows[row];
                int bottom = floor + (rows.Length - 1 - row) * scale;
                for (int column = 0; column < line.Length; column++)
                {
                    Color32 ink;
                    switch (line[column])
                    {
                        case '#': ink = Shadow; break;
                        case 'c': ink = Chrome; break;
                        case '+': ink = Copper; break;
                        case '*': ink = Glint; break;
                        case '1': if (alternate) continue; ink = Copper; break;
                        case '2': if (!alternate) continue; ink = Copper; break;
                        default: continue;
                    }
                    int x = left + column * scale;
                    for (int dy = 0; dy < scale; dy++)
                        for (int dx = 0; dx < scale; dx++)
                            pixels[(bottom + dy) * width + x + dx] = ink;
                }
            }
        }
    }
}
