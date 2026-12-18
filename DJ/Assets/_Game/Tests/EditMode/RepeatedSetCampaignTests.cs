using System;
using System.Collections.Generic;
using System.Linq;
using DeckRogue.Core.Audio;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Run;
using DeckRogue.Core.Scoring;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class RepeatedSetCampaignTests
    {
        // Independent, all-starter replay at 8 snapshots/second. No score injections,
        // room-specific decisions, economy grants, saved checkpoints or end-time jumps.
        // This repeatedly cleared every room at 98 Hype before the later-floor requests.
        [TestCase(3)]
        [TestCase(12)]
        [TestCase(71)]
        public void BlindFourRecordMix_CannotCarryAWholeNight(int seed)
        {
            int wins = Play(seed, false);
            Assert.GreaterOrEqual(wins, 1, "A competent opening on the starter rig should remain teachable");
            Assert.Less(wins, 12, "One unchanging, venue-blind sequence on four starter records won the whole campaign");
        }

        [TestCase(3)]
        [TestCase(12)]
        [TestCase(71)]
        public void ReadingCurrentRoom_WithAStarterRig_CanCompleteAllTwelveStops(int seed)
        {
            Assert.AreEqual(12, Play(seed, true), "Visible requests need a feasible response without buying a control");
        }

        private static int Play(int seed, bool listen)
        {
            var run = new Act1RunDirector(seed);
            run.BindHands(DeckKit.For(DeckCatalog.StarterId));
            var library = TrackLibrary.CreateAct1Playable();
            string[] starters = RunCrate.MvpIds();
            int[] dropSlots = {2, 6, 0, 4, 8};
            int wins = 0;
            while (wins < 12)
            {
                var room = run.CurrentClub;
                string[] records = listen ? ArrangeByTaste(run.Crate.ToArray(), room.Id, library) : starters;
                double previousFader = 0d;
                run.BeginClub();
                // The replay models quiet-deck crate swaps, as the bar-queued cycle button permits.
                for (int step = 0; step <= room.DurationBars * 16; step++)
                {
                    if (run.Readout.Phase != RunPhase.Performing) break;
                    double t = step / 8d;
                    // Each quiet record is ready before the next four-and-a-bit-second sweep.
                    // Centre the hand-off so the destination becomes dominant on the phrase.
                    int next = (int)Math.Floor((t + 3.4d) / 16d);
                    double f = 0d;
                    string a = records[0], b = records[1];
                    if (next != 0)
                    {
                        double q = Math.Max(0d, Math.Min(1d, (t - (next * 16d - 3.4d)) / 4.4d));
                        bool incomingB = next % 2 == 1;
                        f = incomingB ? q : 1d - q;
                        a = records[(incomingB ? next - 1 : next) % records.Length];
                        b = records[(incomingB ? next : next - 1) % records.Length];
                    }
                    // Consult only the *current public call* and the crate available on this floor.
                    // Space: leave tops playing with both lows cut. Weave / Hold: sustain a clean blend.
                    bool answering = listen && run.FloorCall.Active;
                    var ask = run.FloorCall.Current;
                    if (answering && (ask == FloorRequests.Ask.Weave || ask == FloorRequests.Ask.Hold)) f = .5d;
                    if (listen) f = previousFader + Math.Max(-.055d, Math.Min(.055d, f - previousFader));
                    previousFader = f;
                    double gainA = Math.Cos(f * Math.PI / 2d), gainB = Math.Sin(f * Math.PI / 2d);
                    bool leadA = gainA > gainB;
                    double slot = listen ? dropSlots[(int)(t / 16d) % dropSlots.Length] : 4d;
                    bool cut = answering ? ask == FloorRequests.Ask.Space : t % 16d >= slot && t % 16d < slot + 4d;
                    bool fits = RoomDemand.GenreFits(room.Id, library.Get(leadA ? a : b).Genre);
                    run.Tick(new MixSnapshot(t, false, true, true, gainA, gainB,
                        cut || !leadA ? 0d : gainA, cut || leadA ? 0d : gainB, a, b, fits));
                }
                var result = run.Readout;
                Assert.AreNotEqual(SetOutcome.InProgress, result.Outcome, "Room failed to resolve normally");
                if (result.Outcome != SetOutcome.Win) break;
                wins++;
                if (wins == 12) break;
                run.Continue();
                if (run.Readout.Phase == RunPhase.Reward)
                {
                    // Both players accept the same offered card; only the responsive player may play it.
                    run.ChooseTrack(run.Readout.OfferedTrack0);
                    run.AdvanceFromReward();
                }
            }
            return wins;
        }

        // Interleave favored available records with alternatives; no future room or reward lookup.
        private static string[] ArrangeByTaste(string[] crate, string room, TrackLibrary library)
        {
            var favored = crate.Where(r => RoomDemand.GenreFits(room, library.Get(r).Genre)).ToList();
            if (favored.Count == 0) return crate;
            var other = crate.Where(r => !favored.Contains(r)).ToList();
            var set = new List<string>(crate.Length);
            for (int i = 0; i < Math.Max(favored.Count, other.Count); i++)
            {
                if (i < favored.Count) set.Add(favored[i]);
                if (i < other.Count) set.Add(other[i]);
            }
            return set.ToArray();
        }
    }
}
