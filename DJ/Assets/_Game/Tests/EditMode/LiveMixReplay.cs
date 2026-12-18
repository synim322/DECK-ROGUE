using System;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;

namespace DeckRogue.Core.Tests
{
    // Drive the same sample input the Unity program submits, at 4 Hz in DSP time.
    // Slopes actually traverse the fader; records only load onto a quiet platter.
    // No production scoring notifications, free shop layers, or direct Hype grants.
    internal static class LiveMixReplay
    {
        public static void Set(Act1RunDirector run, double seconds, bool drop = true, bool lateDrop = true)
        {
            run.BeginClub();
            string[] crate = run.Crate.ToArray();
            var library = TrackLibrary.CreateAct1Playable();
            string club = run.CurrentClub.Id;
            int stop = run.Readout.ClubIndex;
            string taste = "";
            for (int i = 0; i < crate.Length; i++)
                if (library.TryGet(crate[i], out TrackDefinition t) && RoomDemand.GenreFits(club, t.Genre))
                { taste = crate[i]; break; }
            string Record(int p)
            {
                if (taste.Length > 0 && p % 3 == (stop % 3)) return taste;
                return crate[(p + stop) % crate.Length];
            }
            int section = 0;
            double sectionStart = 0d;
            int[] throneBars = { 9, 10, 8, 11 };
            for (int tick = 0; tick <= (int)(seconds * 4d); tick++)
            {
                double time = tick * 0.25d;
                double sectionSeconds = club == CampaignClubIds.TheStaticThrone ? 2 * throneBars[section % 4] : 16d;
                if (time >= sectionStart + sectionSeconds)
                {
                    sectionStart += sectionSeconds; section++;
                    sectionSeconds = club == CampaignClubIds.TheStaticThrone ? 2 * throneBars[section % 4] : 16d;
                }
                int phrase = section;
                double local = time - sectionStart;
                bool onB = (section & 1) != 0;
                string lead = Record(phrase);
                string wait = Record(phrase + 1);
                // Open the incoming line during the final 3 seconds. Leave one clean low throughout.
                double cross = local < sectionSeconds - 3d ? 0d : Math.Min(0.72d, (local - sectionSeconds + 3d) / 3d);
                double from = Math.Cos(cross * Math.PI * 0.5d), to = Math.Sin(cross * Math.PI * 0.5d);
                double ga = onB ? to : from, gb = onB ? from : to;
                bool rightLow = (cross >= 0.5d) != onB;
                // Phrase the next low return at different musical positions. At later doors,
                // read the CURRENT call and adapt the actual audible blend, not a notification.
                int releaseBar = 2 + ((phrase + stop) % 5);
                bool dropWindow = drop && (lateDrop || time < seconds * 0.5d)
                    && local >= 2d * releaseBar - 4d && local < 2d * releaseBar;
                if (run.FloorCall.Current == FloorRequests.Ask.Space)
                    dropWindow = true;
                else if (run.FloorCall.Active)
                {
                    ga = gb = Math.Sqrt(0.5d);
                    rightLow = onB;
                    dropWindow = false;
                }
                string trackA = onB ? wait : lead, trackB = onB ? lead : wait;
                string heard = gb >= ga ? trackB : trackA;
                bool fits = library.TryGet(heard, out TrackDefinition tr) && RoomDemand.GenreFits(club, tr.Genre);
                var mix = new MixSnapshot(time, false, ga > 0.0001d, gb > 0.0001d, ga, gb,
                    !dropWindow && !rightLow ? ga : 0d, !dropWindow && rightLow ? gb : 0d,
                    trackA, trackB, fits);
                run.Tick(mix);
            }
        }
    }
}
