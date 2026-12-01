using DeckRogue.Core.Audio;
using NUnit.Framework;

namespace DeckRogue.Core.Tests
{
    public sealed class RewardBodyTests
    {
        [Test]
        public void Kind_ValuesStayStable()
        {
            Assert.AreEqual(0, (int)RewardBody.Kind.None);
            Assert.AreEqual(1, (int)RewardBody.Kind.Giraffe);
            Assert.AreEqual(2, (int)RewardBody.Kind.GlassSheet);
            Assert.AreEqual(3, (int)RewardBody.Kind.SmokeColumn);
            Assert.AreEqual(4, (int)RewardBody.Kind.Chair);
            Assert.AreEqual(5, (int)RewardBody.Kind.WeldingMask);
            Assert.AreEqual(6, (int)RewardBody.Kind.IceCourier);
            Assert.AreEqual(7, (int)RewardBody.Kind.EmptyCoat);
        }

        [Test]
        public void ForTrack_MapsSevenBodies_LaterSpecialsStayNone()
        {
            Assert.AreEqual("track_redline_siren", TrackAura.RedlineSirenId);
            Assert.AreEqual(RewardBody.Kind.Giraffe, RewardBody.ForTrack(TrackAura.RedlineSirenId));
            Assert.AreEqual(RewardBody.Kind.Giraffe, RewardBody.ForTrack("track_redline_siren"));
            Assert.AreEqual(RewardBody.Kind.GlassSheet, RewardBody.ForTrack(TrackAura.GlassRainId));
            Assert.AreEqual(RewardBody.Kind.SmokeColumn, RewardBody.ForTrack(TrackAura.VoidStaticId));
            Assert.AreEqual(RewardBody.Kind.Chair, RewardBody.ForTrack(TrackAura.AmberBloomId));
            Assert.AreEqual("track_velvet_hush", TrackAura.VelvetHushId);
            Assert.AreEqual(RewardBody.Kind.WeldingMask, RewardBody.ForTrack(TrackAura.VelvetHushId));
            Assert.AreEqual(RewardBody.Kind.WeldingMask, RewardBody.ForTrack("track_velvet_hush"));
            Assert.AreEqual("track_hardline_yellow", TrackAura.HardlineYellowId);
            Assert.AreEqual(RewardBody.Kind.IceCourier, RewardBody.ForTrack(TrackAura.HardlineYellowId));
            Assert.AreEqual(RewardBody.Kind.IceCourier, RewardBody.ForTrack("track_hardline_yellow"));
            Assert.AreEqual("track_salt_chrome", TrackAura.SaltChromeId);
            Assert.AreEqual(RewardBody.Kind.EmptyCoat, RewardBody.ForTrack(TrackAura.SaltChromeId));
            Assert.AreEqual(RewardBody.Kind.EmptyCoat, RewardBody.ForTrack("track_salt_chrome"));

            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(null));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(""));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack("track_neon_pulse"));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack("TRACK_REDLINE_SIREN"));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack("TRACK_VELVET_HUSH"));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack("TRACK_HARDLINE_YELLOW"));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack("TRACK_SALT_CHROME"));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(TrackAura.PrismChoirId));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(TrackAura.NightLedgerId));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(TrackAura.SkywireId));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(TrackAura.StaticCrownId));
            Assert.AreEqual(RewardBody.Kind.None, RewardBody.ForTrack(TrackAura.FestivalAnthemId));
        }
    }
}
