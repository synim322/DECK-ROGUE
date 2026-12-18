using System.Globalization;
using DeckRogue.Core;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// Thirty-second three-lane walk on the afternoon hub. The DJ and the dog each hold a lane.
    /// Coins land only when the run clears. A crash pays nothing.
    /// </summary>
    public static class AlleyWalkOverlay
    {
        private const float FieldLeft = 0.18f;
        private const float FieldRight = 0.82f;
        private const float FieldBottom = 0.20f;
        private const float FieldTop = 0.78f;
        private const float LaneGap = 0.012f;
        private const float HazardNear = 0.24f;
        private const float HazardFar = 0.74f;
        private const float HazardHalf = 0.032f;
        private const float InkPx = 2f;
        private const int HazardSlots = 32;

        private const float DjFoot = 0.205f;
        private const float DjHead = 0.33f;
        private const float DogFoot = 0.30f;
        private const float DogHead = 0.59f;

        public static void Open(Transform parent, System.Action done = null)
        {
            if (parent == null || parent.Find("AlleyWalk") != null)
                return;

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            var profile = new MetaProfile(save.Document);
            if (!profile.WalkAvailable)
                return;

            int level = profile.WalkLevel;
            bool leash = profile.Owns(DeckCatalog.SpareLeashId);
            int seed = save.Document.HubDay * 17 + 3;
            var run = new WalkRun(level, seed, leash);

            var alleyObject = new GameObject("AlleyWalk");
            alleyObject.transform.SetParent(parent, false);
            Stretch(alleyObject.AddComponent<RectTransform>());
            alleyObject.transform.SetAsLastSibling();

            AlleyTicker ticker = alleyObject.AddComponent<AlleyTicker>();

            Image edge = ShellUi.FullBleed(alleyObject.transform, "Edge", DayLightPalette.Ink);
            Image day = ShellUi.Panel(edge.transform, "Day", DayLightPalette.Sky, Vector2.zero, Vector2.one, true);
            day.rectTransform.offsetMin = new Vector2(InkPx, InkPx);
            day.rectTransform.offsetMax = new Vector2(-InkPx, -InkPx);
            Transform face = day.transform;

            ShellUi.Panel(face, "TopBar", DayLightPalette.Plate, new Vector2(0f, 0.80f), Vector2.one, false);
            ShellUi.Panel(face, "BottomBar", DayLightPalette.Plate, Vector2.zero, new Vector2(1f, 0.18f), false);

            var street = ShellUi.Scenery(face, "DayAlley", Color.white);
            street.rectTransform.anchorMin = new Vector2(0f, FieldBottom);
            street.rectTransform.anchorMax = new Vector2(1f, FieldTop);
            int laneCount = WalkRun.LaneCount;
            for (int i = 0; i < laneCount; i++)
            {
                float x0;
                float x1;
                LaneSpan(i, out x0, out x1);
                ShellUi.Panel(
                    face,
                    "Lane" + i.ToString(CultureInfo.InvariantCulture),
                    new Color(0.10f, 0.09f, 0.18f, 0.58f),
                    new Vector2(x0, FieldBottom),
                    new Vector2(x1, FieldTop));
            }



            Image hazardRoot = ShellUi.Panel(face, "Hazards", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
            string markWords = Locale.Pick("DJ", "ДИ") + Locale.Pick("DOG", "ПЁС");
            ShellUi.RequestGlyphs(ShellUi.ResolveFont(), markWords, 20, FontStyle.Normal);
            var slots = new HazardSlot[HazardSlots];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = BuildHazard(hazardRoot.transform, i);

            Image[] leashBeads = BuildLeash(face);
            RectTransform dj = BuildDj(face);
            RectTransform dog = BuildDog(face);

            Text clock = ShellUi.Label(
                face,
                "Clock",
                "0:30",
                56,
                TextAnchor.MiddleCenter,
                DayLightPalette.Paper,
                new Vector2(0.32f, 0.895f),
                new Vector2(0.68f, 0.985f));
            ShellUi.UseWeight(clock, FontStyle.Bold);

            Image trackInk = ShellUi.Panel(
                face,
                "Track",
                DayLightPalette.Ink,
                new Vector2(0.32f, 0.825f),
                new Vector2(0.68f, 0.88f));
            Image track = ShellUi.Panel(trackInk.transform, "Paper", DayLightPalette.Paper, Vector2.zero, Vector2.one);
            track.rectTransform.offsetMin = new Vector2(InkPx, InkPx);
            track.rectTransform.offsetMax = new Vector2(-InkPx, -InkPx);
            Image fill = ShellUi.Panel(track.transform, "Fill", DayLightPalette.BoothGlow, Vector2.zero, new Vector2(0f, 1f));
            ShellUi.Panel(face, "FlagPole", DayLightPalette.Ink, new Vector2(0.668f, 0.845f), new Vector2(0.674f, 0.90f), false);
            ShellUi.Panel(face, "Flag", DayLightPalette.Sun, new Vector2(0.674f, 0.872f), new Vector2(0.70f, 0.90f), false);

            Text route = ShellUi.Label(
                face,
                "Route",
                Locale.Pick("Day route ", "Маршрут ") + level.ToString(CultureInfo.InvariantCulture),
                26,
                TextAnchor.MiddleLeft,
                DayLightPalette.Paper,
                new Vector2(0.03f, 0.895f),
                new Vector2(0.30f, 0.985f));
            route.rectTransform.offsetMin = new Vector2(10f, 0f);

            Image resultInk = ShellUi.Panel(
                face,
                "Result",
                DayLightPalette.BoothGlow,
                new Vector2(0.22f, 0.66f),
                new Vector2(0.78f, 0.77f));
            Image resultCard = ShellUi.Panel(resultInk.transform, "Card", DayLightPalette.Plate, Vector2.zero, Vector2.one);
            resultCard.rectTransform.offsetMin = new Vector2(InkPx, InkPx);
            resultCard.rectTransform.offsetMax = new Vector2(-InkPx, -InkPx);
            Text result = ShellUi.Label(
                resultCard.transform,
                "Caption",
                "",
                28,
                TextAnchor.MiddleCenter,
                DayLightPalette.Paper,
                Vector2.zero,
                Vector2.one);
            ShellUi.UseWeight(result, FontStyle.Bold);
            resultInk.gameObject.SetActive(false);

            Button djLeft = NudgeButton(face, "DjLeft", Locale.Pick("DJ left", "ДИ влево"), 0, () => ticker.NudgeDj(-1));
            Button djRight = NudgeButton(face, "DjRight", Locale.Pick("DJ right", "ДИ вправо"), 1, () => ticker.NudgeDj(1));
            Button dogLeft = NudgeButton(face, "DogLeft", Locale.Pick("Dog left", "Пёс влево"), 2, () => ticker.NudgeDog(-1));
            Button dogRight = NudgeButton(face, "DogRight", Locale.Pick("Dog right", "Пёс вправо"), 3, () => ticker.NudgeDog(1));

            ShellUi.Panel(face, "LeaveRim", DayLightPalette.BoothGlow, new Vector2(0.78f, 0.885f), new Vector2(0.97f, 0.975f), false);
            Button leave = ShellUi.Button(
                face,
                "Leave",
                Locale.Pick("Leave", "Уйти"),
                22,
                new Vector2(0.786f, 0.893f),
                new Vector2(0.964f, 0.967f),
                DayLightPalette.Plate,
                DayLightPalette.Paper,
                () => ticker.LeaveEarly());
            FreezeNavigation(leave);

            Button back = ShellUi.Button(
                face,
                "Back",
                Locale.Pick("Back", "Назад"),
                22,
                new Vector2(0.78f, 0.885f),
                new Vector2(0.97f, 0.975f),
                DayLightPalette.BoothGlow,
                DayLightPalette.Ink,
                () => ticker.Back());
            FreezeNavigation(back);
            back.gameObject.SetActive(false);

            ticker.Bind(
                run,
                clock,
                fill.rectTransform,
                result,
                resultInk.gameObject,
                dj,
                dog,
                leave,
                back,
                djLeft,
                djRight,
                dogLeft,
                dogRight,
                slots,
                leashBeads,
                done);

            EventSystem events = EventSystem.current;
            if (events != null)
                events.SetSelectedGameObject(null);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void LaneSpan(int lane, out float x0, out float x1)
        {
            int count = WalkRun.LaneCount;
            if (count < 1)
                count = 1;
            if (lane < 0)
                lane = 0;
            if (lane >= count)
                lane = count - 1;

            float width = (FieldRight - FieldLeft - LaneGap * (count - 1)) / count;
            x0 = FieldLeft + lane * (width + LaneGap);
            x1 = x0 + width;
        }

        private static void ControlSlot(int index, out Vector2 min, out Vector2 max)
        {
            const float y0 = 0.02f;
            const float y1 = 0.16f;
            const float margin = 0.02f;
            const float gap = 0.012f;
            float width = (1f - margin * 2f - gap * 3f) / 4f;
            float x = margin + index * (width + gap);
            min = new Vector2(x, y0);
            max = new Vector2(x + width, y1);
        }

        private static Button NudgeButton(
            Transform parent,
            string name,
            string caption,
            int slot,
            UnityEngine.Events.UnityAction onClick)
        {
            Vector2 min;
            Vector2 max;
            ControlSlot(slot, out min, out max);
            ShellUi.Panel(parent, name + "Rim", DayLightPalette.BoothGlow, min, max, false);
            var innerMin = new Vector2(min.x + 0.004f, min.y + 0.008f);
            var innerMax = new Vector2(max.x - 0.004f, max.y - 0.008f);
            Button button = ShellUi.Button(
                parent,
                name,
                caption,
                22,
                innerMin,
                innerMax,
                DayLightPalette.Plate,
                DayLightPalette.Paper,
                onClick);
            FreezeNavigation(button);
            ShellUi.UseWeight(button.GetComponentInChildren<Text>(), FontStyle.Bold);
            return button;
        }

        private static void FreezeNavigation(Selectable selectable)
        {
            if (selectable == null)
                return;
            Navigation navigation = selectable.navigation;
            navigation.mode = Navigation.Mode.None;
            selectable.navigation = navigation;
        }

        private static void PaintPeachStreet(Transform face)
        {
            // Side walls of the three lanes. The lane math stays in the center.
            ShellUi.Panel(face, "WinL", DayLightPalette.Glass, new Vector2(0.03f, 0.62f), new Vector2(0.15f, 0.74f), false);
            ShellUi.Panel(face, "WinLShine", DayLightPalette.GlassShine, new Vector2(0.04f, 0.68f), new Vector2(0.07f, 0.72f), false);
            ShellUi.Panel(face, "Board", DayLightPalette.Wood, new Vector2(0.035f, 0.48f), new Vector2(0.145f, 0.60f), false);
            ShellUi.Panel(face, "BoardNote", DayLightPalette.Paper, new Vector2(0.05f, 0.52f), new Vector2(0.13f, 0.57f), false);
            ShellUi.Panel(face, "Door", DayLightPalette.WoodDark, new Vector2(0.05f, 0.28f), new Vector2(0.13f, 0.46f), false);
            ShellUi.Panel(face, "BushL", DayLightPalette.Leaf, new Vector2(0.01f, 0.74f), new Vector2(0.16f, 0.79f), false);
            ShellUi.Panel(face, "Canopy", DayLightPalette.LeafDark, new Vector2(0.00f, 0.70f), new Vector2(0.08f, 0.78f), false);

            ShellUi.Panel(face, "Ac", DayLightPalette.Plate, new Vector2(0.85f, 0.64f), new Vector2(0.97f, 0.74f), false);
            ShellUi.Panel(face, "AcSlat", DayLightPalette.Shadow, new Vector2(0.86f, 0.66f), new Vector2(0.96f, 0.675f), false);
            ShellUi.Panel(face, "WinR", DayLightPalette.Glass, new Vector2(0.85f, 0.50f), new Vector2(0.97f, 0.62f), false);
            ShellUi.Panel(face, "TagA", DayLightPalette.Awning, new Vector2(0.86f, 0.42f), new Vector2(0.90f, 0.46f), false);
            ShellUi.Panel(face, "TagB", DayLightPalette.BoothGlow, new Vector2(0.91f, 0.40f), new Vector2(0.95f, 0.44f), false);
            ShellUi.Panel(face, "Crate", DayLightPalette.Wood, new Vector2(0.86f, 0.22f), new Vector2(0.95f, 0.32f), false);
            ShellUi.Panel(face, "CrateBand", DayLightPalette.WoodDark, new Vector2(0.86f, 0.26f), new Vector2(0.95f, 0.275f), false);
            ShellUi.Panel(face, "Puddle", DayLightPalette.Puddle, new Vector2(0.84f, 0.205f), new Vector2(0.98f, 0.25f), false);
            ShellUi.Panel(face, "BushR", DayLightPalette.Leaf, new Vector2(0.84f, 0.74f), new Vector2(0.99f, 0.79f), false);

            // Paw on the dark top bar. The route words stay the locale string.
            ShellUi.Panel(face, "Paw", DayLightPalette.Samoyed, new Vector2(0.012f, 0.90f), new Vector2(0.028f, 0.95f), false);
            ShellUi.Panel(face, "PawToe", DayLightPalette.SamoyedShade, new Vector2(0.016f, 0.935f), new Vector2(0.024f, 0.955f), false);
        }

        private static Image[] BuildLeash(Transform face)
        {
            var beads = new Image[6];
            for (int i = 0; i < beads.Length; i++)
                beads[i] = ShellUi.Panel(face, "Leash" + i.ToString(CultureInfo.InvariantCulture), DayLightPalette.Ink, Vector2.zero, Vector2.zero, false);
            return beads;
        }

        private static RectTransform BuildDj(Transform parent)
        {
            Image root = ShellUi.Panel(
                parent,
                "Dj",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.40f, DjFoot),
                new Vector2(0.52f, DjHead));
            Transform dj = root.transform;

            // 24 by 14 cells, square on the 1920×1080 walk. Right shoe is lifted.
            DjCell(dj, "Hair", DayLightPalette.Hair, 7, 13, 17, 14);
            DjCell(dj, "HairL", DayLightPalette.Hair, 4, 12, 7, 13);
            DjCell(dj, "HairR", DayLightPalette.Hair, 17, 12, 20, 13);
            DjCell(dj, "BurnL", DayLightPalette.Hair, 8, 11, 9, 12);
            DjCell(dj, "BurnR", DayLightPalette.Hair, 15, 11, 16, 12);
            DjCell(dj, "Band", DayLightPalette.Ink, 7, 12, 17, 13);
            DjCell(dj, "CupL", DayLightPalette.Ink, 4, 10, 6, 12);
            DjCell(dj, "CupLowL", DayLightPalette.Ink, 4, 9, 8, 10);
            DjCell(dj, "GlowL", DayLightPalette.BoothGlow, 6, 10, 8, 12);
            DjCell(dj, "CupR", DayLightPalette.Ink, 18, 10, 20, 12);
            DjCell(dj, "CupLowR", DayLightPalette.Ink, 16, 9, 20, 10);
            DjCell(dj, "GlowR", DayLightPalette.BoothGlow, 16, 10, 18, 12);
            DjCell(dj, "RimL", DayLightPalette.Ink, 2, 9, 4, 12);
            DjCell(dj, "RimR", DayLightPalette.Ink, 20, 9, 22, 12);
            DjCell(dj, "Fore", DayLightPalette.Skin, 9, 11, 15, 12);
            DjCell(dj, "CheekL", DayLightPalette.Skin, 8, 10, 9, 11);
            DjCell(dj, "EyeL", DayLightPalette.Ink, 9, 10, 11, 11);
            DjCell(dj, "Bridge", DayLightPalette.Skin, 11, 10, 13, 11);
            DjCell(dj, "EyeR", DayLightPalette.Ink, 13, 10, 15, 11);
            DjCell(dj, "CheekR", DayLightPalette.Skin, 15, 10, 16, 11);
            DjCell(dj, "ChinL", DayLightPalette.Skin, 8, 9, 11, 10);
            DjCell(dj, "Mouth", DayLightPalette.Ink, 11, 9, 13, 10);
            DjCell(dj, "ChinR", DayLightPalette.Skin, 13, 9, 16, 10);
            DjCell(dj, "SeamL", DayLightPalette.Ink, 4, 6, 5, 9);
            DjCell(dj, "SeamR", DayLightPalette.Ink, 19, 6, 20, 9);
            DjCell(dj, "ShoulderL", DayLightPalette.Dj, 5, 8, 9, 9);
            DjCell(dj, "CollarL", DayLightPalette.JacketTrim, 9, 8, 10, 9);
            DjCell(dj, "Neck", DayLightPalette.Skin, 10, 8, 14, 9);
            DjCell(dj, "CollarR", DayLightPalette.JacketTrim, 14, 8, 15, 9);
            DjCell(dj, "ShoulderR", DayLightPalette.Dj, 15, 8, 19, 9);
            DjCell(dj, "CuffL", DayLightPalette.JacketTrim, 5, 7, 7, 8);
            DjCell(dj, "ChestL", DayLightPalette.Dj, 7, 7, 11, 8);
            DjCell(dj, "Zip", DayLightPalette.JacketTrim, 11, 6, 13, 8);
            DjCell(dj, "ChestR", DayLightPalette.Dj, 13, 7, 17, 8);
            DjCell(dj, "CuffR", DayLightPalette.JacketTrim, 17, 7, 19, 8);
            DjCell(dj, "HandL", DayLightPalette.Skin, 5, 6, 8, 7);
            DjCell(dj, "JacketL", DayLightPalette.Dj, 8, 6, 11, 7);
            DjCell(dj, "JacketR", DayLightPalette.Dj, 13, 6, 16, 7);
            DjCell(dj, "HandR", DayLightPalette.Skin, 16, 6, 19, 7);
            DjCell(dj, "HipL", DayLightPalette.Ink, 2, 5, 3, 6);
            DjCell(dj, "HipR", DayLightPalette.Ink, 21, 5, 22, 6);
            DjCell(dj, "Hem", DayLightPalette.Ink, 8, 5, 16, 6);
            DjCell(dj, "LegL", DayLightPalette.Ink, 3, 1, 4, 6);
            DjCell(dj, "LegInL", DayLightPalette.Ink, 8, 1, 9, 5);
            DjCell(dj, "PantL", DayLightPalette.Dj, 4, 3, 8, 6);
            DjCell(dj, "LegInR", DayLightPalette.Ink, 15, 2, 16, 5);
            DjCell(dj, "LegR", DayLightPalette.Ink, 20, 2, 21, 6);
            DjCell(dj, "PantR", DayLightPalette.Dj, 16, 4, 20, 6);
            DjCell(dj, "ShoeL", DayLightPalette.Shoe, 4, 2, 8, 3);
            DjCell(dj, "SoleL", DayLightPalette.Copper, 4, 1, 8, 2);
            DjCell(dj, "WeltL", DayLightPalette.Ink, 3, 0, 9, 1);
            DjCell(dj, "ShoeR", DayLightPalette.Shoe, 16, 3, 20, 4);
            DjCell(dj, "SoleR", DayLightPalette.Copper, 16, 2, 20, 3);
            DjCell(dj, "WeltR", DayLightPalette.Ink, 15, 1, 21, 2);
            return root.rectTransform;
        }

        private static void DjCell(Transform dj, string name, Color color, int x0, int y0, int x1, int y1)
        {
            Fur(dj, name, color, x0 / 24f, y0 / 14f, x1 / 24f, y1 / 14f);
        }

        private static RectTransform BuildDog(Transform parent)
        {
            Image root = ShellUi.Panel(
                parent,
                "Dog",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.40f, DogFoot),
                new Vector2(0.52f, DogHead));
            Transform dog = root.transform;

            // 24 by 30 cells, mirrored. Ears grow from the skull.
            Fur(dog, "s0", DayLightPalette.SamoyedRim, 6f / 24f, 28f / 30f, 8f / 24f, 29f / 30f);
            Fur(dog, "s1", DayLightPalette.SamoyedRim, 16f / 24f, 28f / 30f, 18f / 24f, 29f / 30f);
            Fur(dog, "s2", DayLightPalette.SamoyedRim, 5f / 24f, 26f / 30f, 6f / 24f, 28f / 30f);
            Fur(dog, "s3", DayLightPalette.SamoyedRim, 8f / 24f, 26f / 30f, 9f / 24f, 28f / 30f);
            Fur(dog, "s4", DayLightPalette.SamoyedRim, 15f / 24f, 26f / 30f, 16f / 24f, 28f / 30f);
            Fur(dog, "s5", DayLightPalette.SamoyedRim, 18f / 24f, 26f / 30f, 19f / 24f, 28f / 30f);
            Fur(dog, "s6", DayLightPalette.SamoyedRim, 4f / 24f, 23f / 30f, 5f / 24f, 26f / 30f);
            Fur(dog, "s7", DayLightPalette.SamoyedRim, 9f / 24f, 22f / 30f, 10f / 24f, 26f / 30f);
            Fur(dog, "s8", DayLightPalette.SamoyedRim, 14f / 24f, 22f / 30f, 15f / 24f, 26f / 30f);
            Fur(dog, "s9", DayLightPalette.SamoyedRim, 19f / 24f, 23f / 30f, 20f / 24f, 26f / 30f);
            Fur(dog, "s10", DayLightPalette.SamoyedRim, 3f / 24f, 22f / 30f, 4f / 24f, 23f / 30f);
            Fur(dog, "s11", DayLightPalette.SamoyedRim, 11f / 24f, 22f / 30f, 13f / 24f, 23f / 30f);
            Fur(dog, "s12", DayLightPalette.SamoyedRim, 20f / 24f, 22f / 30f, 21f / 24f, 23f / 30f);
            Fur(dog, "s13", DayLightPalette.SamoyedRim, 2f / 24f, 15f / 30f, 3f / 24f, 22f / 30f);
            Fur(dog, "s14", DayLightPalette.SamoyedRim, 10f / 24f, 21f / 30f, 11f / 24f, 22f / 30f);
            Fur(dog, "s15", DayLightPalette.SamoyedRim, 13f / 24f, 21f / 30f, 14f / 24f, 22f / 30f);
            Fur(dog, "s16", DayLightPalette.SamoyedRim, 21f / 24f, 15f / 30f, 22f / 24f, 22f / 30f);
            Fur(dog, "s17", DayLightPalette.SamoyedRim, 3f / 24f, 8f / 30f, 4f / 24f, 15f / 30f);
            Fur(dog, "s18", DayLightPalette.SamoyedRim, 20f / 24f, 8f / 30f, 21f / 24f, 15f / 30f);
            Fur(dog, "s19", DayLightPalette.SamoyedRim, 11f / 24f, 8f / 30f, 13f / 24f, 9f / 30f);
            Fur(dog, "s20", DayLightPalette.SamoyedRim, 4f / 24f, 7f / 30f, 5f / 24f, 8f / 30f);
            Fur(dog, "s21", DayLightPalette.SamoyedRim, 19f / 24f, 7f / 30f, 20f / 24f, 8f / 30f);
            Fur(dog, "s22", DayLightPalette.SamoyedRim, 5f / 24f, 5f / 30f, 6f / 24f, 7f / 30f);
            Fur(dog, "s23", DayLightPalette.SamoyedRim, 18f / 24f, 5f / 30f, 19f / 24f, 7f / 30f);
            Fur(dog, "s24", DayLightPalette.SamoyedRim, 6f / 24f, 3f / 30f, 7f / 24f, 5f / 30f);
            Fur(dog, "s25", DayLightPalette.SamoyedRim, 17f / 24f, 3f / 30f, 18f / 24f, 5f / 30f);
            Fur(dog, "s26", DayLightPalette.SamoyedRim, 11f / 24f, 3f / 30f, 13f / 24f, 4f / 30f);
            Fur(dog, "s27", DayLightPalette.SamoyedRim, 5f / 24f, 0f / 30f, 6f / 24f, 3f / 30f);
            Fur(dog, "s28", DayLightPalette.SamoyedRim, 10f / 24f, 0f / 30f, 11f / 24f, 3f / 30f);
            Fur(dog, "s29", DayLightPalette.SamoyedRim, 13f / 24f, 0f / 30f, 14f / 24f, 3f / 30f);
            Fur(dog, "s30", DayLightPalette.SamoyedRim, 18f / 24f, 0f / 30f, 19f / 24f, 3f / 30f);
            Fur(dog, "s31", DayLightPalette.SamoyedRim, 6f / 24f, 0f / 30f, 10f / 24f, 1f / 30f);
            Fur(dog, "s32", DayLightPalette.SamoyedRim, 14f / 24f, 0f / 30f, 18f / 24f, 1f / 30f);
            Fur(dog, "s33", DayLightPalette.Samoyed, 6f / 24f, 27f / 30f, 8f / 24f, 28f / 30f);
            Fur(dog, "s34", DayLightPalette.Samoyed, 16f / 24f, 27f / 30f, 18f / 24f, 28f / 30f);
            Fur(dog, "s35", DayLightPalette.Samoyed, 8f / 24f, 16f / 30f, 9f / 24f, 26f / 30f);
            Fur(dog, "s36", DayLightPalette.Samoyed, 15f / 24f, 16f / 30f, 16f / 24f, 26f / 30f);
            Fur(dog, "s37", DayLightPalette.Samoyed, 5f / 24f, 7f / 30f, 6f / 24f, 25f / 30f);
            Fur(dog, "s38", DayLightPalette.Samoyed, 18f / 24f, 7f / 30f, 19f / 24f, 25f / 30f);
            Fur(dog, "s39", DayLightPalette.Samoyed, 6f / 24f, 16f / 30f, 8f / 24f, 24f / 30f);
            Fur(dog, "s40", DayLightPalette.Samoyed, 16f / 24f, 16f / 30f, 18f / 24f, 24f / 30f);
            Fur(dog, "s41", DayLightPalette.Samoyed, 4f / 24f, 8f / 30f, 5f / 24f, 23f / 30f);
            Fur(dog, "s42", DayLightPalette.Samoyed, 19f / 24f, 8f / 30f, 20f / 24f, 23f / 30f);
            Fur(dog, "s43", DayLightPalette.Samoyed, 3f / 24f, 15f / 30f, 4f / 24f, 22f / 30f);
            Fur(dog, "s44", DayLightPalette.Samoyed, 9f / 24f, 16f / 30f, 10f / 24f, 22f / 30f);
            Fur(dog, "s45", DayLightPalette.Samoyed, 11f / 24f, 14f / 30f, 13f / 24f, 22f / 30f);
            Fur(dog, "s46", DayLightPalette.Samoyed, 14f / 24f, 16f / 30f, 15f / 24f, 22f / 30f);
            Fur(dog, "s47", DayLightPalette.Samoyed, 20f / 24f, 15f / 30f, 21f / 24f, 22f / 30f);
            Fur(dog, "s48", DayLightPalette.Samoyed, 10f / 24f, 12f / 30f, 11f / 24f, 21f / 30f);
            Fur(dog, "s49", DayLightPalette.Samoyed, 13f / 24f, 12f / 30f, 14f / 24f, 21f / 30f);
            Fur(dog, "s50", DayLightPalette.Samoyed, 6f / 24f, 5f / 30f, 7f / 24f, 16f / 30f);
            Fur(dog, "s51", DayLightPalette.Samoyed, 17f / 24f, 5f / 30f, 18f / 24f, 16f / 30f);
            Fur(dog, "s52", DayLightPalette.Samoyed, 7f / 24f, 13f / 30f, 10f / 24f, 15f / 30f);
            Fur(dog, "s53", DayLightPalette.Samoyed, 14f / 24f, 13f / 30f, 17f / 24f, 15f / 30f);
            Fur(dog, "s54", DayLightPalette.Samoyed, 7f / 24f, 10f / 30f, 8f / 24f, 13f / 30f);
            Fur(dog, "s55", DayLightPalette.Samoyed, 11f / 24f, 12f / 30f, 13f / 24f, 13f / 30f);
            Fur(dog, "s56", DayLightPalette.Samoyed, 16f / 24f, 10f / 30f, 17f / 24f, 13f / 30f);
            Fur(dog, "s57", DayLightPalette.Samoyed, 8f / 24f, 10f / 30f, 10f / 24f, 12f / 30f);
            Fur(dog, "s58", DayLightPalette.Samoyed, 14f / 24f, 10f / 30f, 16f / 24f, 12f / 30f);
            Fur(dog, "s59", DayLightPalette.Samoyed, 10f / 24f, 10f / 30f, 14f / 24f, 11f / 30f);
            Fur(dog, "s60", DayLightPalette.Samoyed, 7f / 24f, 3f / 30f, 11f / 24f, 9f / 30f);
            Fur(dog, "s61", DayLightPalette.Samoyed, 13f / 24f, 3f / 30f, 17f / 24f, 9f / 30f);
            Fur(dog, "s62", DayLightPalette.Samoyed, 11f / 24f, 4f / 30f, 13f / 24f, 5f / 30f);
            Fur(dog, "s63", DayLightPalette.Samoyed, 6f / 24f, 1f / 30f, 10f / 24f, 3f / 30f);
            Fur(dog, "s64", DayLightPalette.Samoyed, 14f / 24f, 1f / 30f, 18f / 24f, 3f / 30f);
            Fur(dog, "s65", DayLightPalette.SamoyedInnerEar, 6f / 24f, 24f / 30f, 8f / 24f, 27f / 30f);
            Fur(dog, "s66", DayLightPalette.SamoyedInnerEar, 16f / 24f, 24f / 30f, 18f / 24f, 27f / 30f);
            Fur(dog, "s67", DayLightPalette.SamoyedInnerEar, 5f / 24f, 25f / 30f, 6f / 24f, 26f / 30f);
            Fur(dog, "s68", DayLightPalette.SamoyedInnerEar, 18f / 24f, 25f / 30f, 19f / 24f, 26f / 30f);
            Fur(dog, "s69", DayLightPalette.SamoyedNose, 11f / 24f, 13f / 30f, 13f / 24f, 14f / 30f);
            Fur(dog, "s70", DayLightPalette.Ink, 7f / 24f, 15f / 30f, 9f / 24f, 16f / 30f);
            Fur(dog, "s71", DayLightPalette.Ink, 15f / 24f, 15f / 30f, 17f / 24f, 16f / 30f);
            Fur(dog, "s72", DayLightPalette.Ink, 8f / 24f, 12f / 30f, 10f / 24f, 13f / 30f);
            Fur(dog, "s73", DayLightPalette.Ink, 14f / 24f, 12f / 30f, 16f / 24f, 13f / 30f);
            Fur(dog, "s74", DayLightPalette.Ink, 10f / 24f, 11f / 30f, 14f / 24f, 12f / 30f);
            Fur(dog, "s75", DayLightPalette.Paper, 9f / 24f, 15f / 30f, 10f / 24f, 16f / 30f);
            Fur(dog, "s76", DayLightPalette.Paper, 14f / 24f, 15f / 30f, 15f / 24f, 16f / 30f);
            Fur(dog, "s77", DayLightPalette.Copper, 7f / 24f, 9f / 30f, 17f / 24f, 10f / 30f);
            Fur(dog, "s78", DayLightPalette.Paper, 11f / 24f, 5f / 30f, 13f / 24f, 8f / 30f);
            return root.rectTransform;
        }

        private static void Fur(Transform dog, string name, Color color, float x0, float y0, float x1, float y1)
        {
            Part(dog, name, color, new Vector2(x0, y0), new Vector2(x1, y1), false);
        }

        private static void Part(Transform parent, string name, Color color, Vector2 min, Vector2 max, bool outline)
        {
            if (!outline)
            {
                ShellUi.Panel(parent, name, color, min, max);
                return;
            }

            Image ink = ShellUi.Panel(parent, name, DayLightPalette.Ink, min, max);
            Image fill = ShellUi.Panel(ink.transform, "Fill", color, Vector2.zero, Vector2.one);
            fill.rectTransform.offsetMin = new Vector2(InkPx, InkPx);
            fill.rectTransform.offsetMax = new Vector2(-InkPx, -InkPx);
        }

        private static HazardSlot BuildHazard(Transform parent, int index)
        {
            Image ink = ShellUi.Panel(
                parent,
                "Hazard" + index.ToString(CultureInfo.InvariantCulture),
                DayLightPalette.Ink,
                Vector2.zero,
                Vector2.zero);
            Image fill = ShellUi.Panel(ink.transform, "Fill", DayLightPalette.HazardDj, Vector2.zero, Vector2.one);
            fill.rectTransform.offsetMin = new Vector2(InkPx, InkPx);
            fill.rectTransform.offsetMax = new Vector2(-InkPx, -InkPx);
            Text mark = ShellUi.Label(
                fill.transform,
                "Mark",
                "",
                20,
                TextAnchor.MiddleCenter,
                DayLightPalette.Ink,
                Vector2.zero,
                Vector2.one);
            mark.horizontalOverflow = HorizontalWrapMode.Overflow;
            mark.verticalOverflow = VerticalWrapMode.Truncate;
            ink.gameObject.SetActive(false);

            HazardSlot slot;
            slot.Root = ink.gameObject;
            slot.Rect = ink.rectTransform;
            slot.Fill = fill;
            slot.Mark = mark;
            return slot;
        }

        private struct HazardSlot
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Fill;
            public Text Mark;
        }

        /// <summary>Unscaled tick, one nudge per press, then the walk sim.</summary>
        private sealed class AlleyTicker : MonoBehaviour
        {
            private WalkRun _run;
            private bool _bound;
            private bool _settled;
            private bool _left;
            private bool _closed;
            private System.Action _done;
            private Text _clock;
            private RectTransform _fill;
            private Text _result;
            private GameObject _resultCard;
            private RectTransform _dj;
            private RectTransform _dog;
            private Button _leave;
            private Button _back;
            private Button _djLeft;
            private Button _djRight;
            private Button _dogLeft;
            private Button _dogRight;
            private HazardSlot[] _slots;
            private Image[] _leash;
            private readonly WalkHazard[] _hazards = new WalkHazard[HazardSlots];

            public void Bind(
                WalkRun run,
                Text clock,
                RectTransform fill,
                Text result,
                GameObject resultCard,
                RectTransform dj,
                RectTransform dog,
                Button leave,
                Button back,
                Button djLeft,
                Button djRight,
                Button dogLeft,
                Button dogRight,
                HazardSlot[] slots,
                Image[] leash,
                System.Action done)
            {
                _run = run;
                _done = done;
                _clock = clock;
                _fill = fill;
                _result = result;
                _resultCard = resultCard;
                _dj = dj;
                _dog = dog;
                _leave = leave;
                _back = back;
                _djLeft = djLeft;
                _djRight = djRight;
                _dogLeft = dogLeft;
                _dogRight = dogRight;
                _slots = slots;
                _leash = leash;
                _bound = true;
                if (_run != null && !_run.Running)
                    Finish();
                Paint();
            }

            public void NudgeDj(int delta)
            {
                if (_settled || _left || _run == null || !_run.Running)
                    return;
                _run.NudgeDj(delta);
            }

            public void NudgeDog(int delta)
            {
                if (_settled || _left || _run == null || !_run.Running)
                    return;
                _run.NudgeDog(delta);
            }

            public void LeaveEarly()
            {
                if (_settled)
                    return;
                _left = true;

                GameSaveService save = GameSaveService.Ensure();
                if (save.Document != null)
                    new MetaProfile(save.Document).AbandonWalk();
                ExitAlley();
            }

            public void Back()
            {
                if (!_settled)
                    return;
                ExitAlley();
            }

            private void ExitAlley()
            {
                if (_closed)
                    return;
                _closed = true;
                if (_done == null)
                {
                    DayHubOverlay.ReturnFromAlley();
                    return;
                }

                System.Action done = _done;
                _done = null;
                gameObject.SetActive(false);
                Destroy(gameObject);
                done();
            }

            private void Update()
            {
                if (!_bound || _run == null)
                    return;

                if (!_settled && !_left && _run.Running)
                {
                    ReadKeys();
                    _run.Tick(Time.unscaledDeltaTime);
                    if (!_run.Running)
                        Finish();
                }

                Paint();
            }

            private void ReadKeys()
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard == null || _run == null)
                    return;

                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                    _run.NudgeDj(-1);
                if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                    _run.NudgeDj(1);
                if (keyboard.jKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame)
                    _run.NudgeDog(-1);
                if (keyboard.lKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)
                    _run.NudgeDog(1);
            }

            private void Finish()
            {
                if (_run != null && _run.Crashed)
                    Fail();
                else if (_run != null && _run.Cleared)
                    Clear();
            }

            private void Fail()
            {
                if (_settled)
                    return;
                _settled = true;

                GameSaveService save = GameSaveService.Ensure();
                if (save.Document != null && new MetaProfile(save.Document).TryFailWalk())
                    save.Flush(SaveFlushTrigger.MetaWalletChanged);

                ShowEnd(Locale.Pick("The leash caught.", "Поводок зацепился."), DayLightPalette.Paper);
            }

            private void Clear()
            {
                if (_settled)
                    return;
                _settled = true;

                int coins = 0;
                GameSaveService save = GameSaveService.Ensure();
                if (save.Document != null && new MetaProfile(save.Document).TryCompleteWalk(out coins))
                    save.Flush(SaveFlushTrigger.MetaWalletChanged);

                ShowEnd(
                    Locale.Pick("change ", "мелочь ") + coins.ToString(CultureInfo.InvariantCulture),
                    DayLightPalette.Coin);
            }

            private void ShowEnd(string line, Color color)
            {
                if (_leave != null)
                    _leave.gameObject.SetActive(false);
                if (_back != null)
                    _back.gameObject.SetActive(true);
                if (_djLeft != null)
                    _djLeft.interactable = false;
                if (_djRight != null)
                    _djRight.interactable = false;
                if (_dogLeft != null)
                    _dogLeft.interactable = false;
                if (_dogRight != null)
                    _dogRight.interactable = false;

                if (_result != null)
                {
                    _result.color = color;
                    ShellUi.RequestGlyphs(_result.font, line, _result.fontSize, _result.fontStyle);
                    _result.text = line;
                }

                if (_resultCard != null)
                    _resultCard.SetActive(true);
            }

            private void Paint()
            {
                if (_run == null)
                    return;

                if (_clock != null)
                    _clock.text = FormatClock();

                if (_fill != null)
                {
                    float duration = WalkRun.DurationSeconds;
                    float portion = 0f;
                    if (duration > 0f)
                        portion = _run.Elapsed / duration;
                    if (portion < 0f)
                        portion = 0f;
                    if (portion > 1f)
                        portion = 1f;
                    _fill.anchorMin = Vector2.zero;
                    _fill.anchorMax = new Vector2(portion, 1f);
                    _fill.offsetMin = Vector2.zero;
                    _fill.offsetMax = Vector2.zero;
                }

                PlaceBody(_dj, _run.DjLane, DjFoot, DjHead);
                PlaceBody(_dog, _run.DogLane, DogFoot, DogHead);
                PaintLeash();
                PaintHazards();
            }

            private void PlaceBody(RectTransform body, int lane, float y0, float y1)
            {
                if (body == null)
                    return;

                float x0;
                float x1;
                LaneSpan(lane, out x0, out x1);
                float inset = (x1 - x0) * 0.18f;
                body.anchorMin = new Vector2(x0 + inset, y0);
                body.anchorMax = new Vector2(x1 - inset, y1);
                body.offsetMin = Vector2.zero;
                body.offsetMax = Vector2.zero;
            }

            private void PaintLeash()
            {
                if (_leash == null || _dj == null || _dog == null)
                    return;

                float x0 = (_dj.anchorMin.x + _dj.anchorMax.x) * 0.5f;
                float y0 = Mathf.Lerp(_dj.anchorMin.y, _dj.anchorMax.y, 0.55f);
                float x1 = Mathf.Lerp(_dog.anchorMin.x, _dog.anchorMax.x, 0.35f);
                float y1 = Mathf.Lerp(_dog.anchorMin.y, _dog.anchorMax.y, 0.62f);
                int count = _leash.Length;
                for (int i = 0; i < count; i++)
                {
                    Image bead = _leash[i];
                    if (bead == null)
                        continue;
                    float t = (i + 0.5f) / count;
                    float x = Mathf.Lerp(x0, x1, t);
                    float y = Mathf.Lerp(y0, y1, t);
                    RectTransform rect = bead.rectTransform;
                    rect.anchorMin = new Vector2(x - 0.004f, y - 0.004f);
                    rect.anchorMax = new Vector2(x + 0.004f, y + 0.006f);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }
            }

            private void PaintHazards()
            {
                if (_slots == null || _run == null)
                    return;

                int count = _run.CopyHazards(_hazards);
                if (count < 0)
                    count = 0;
                if (count > _hazards.Length)
                    count = _hazards.Length;

                for (int i = 0; i < count; i++)
                    PaintHazard(i, _hazards[i]);
                for (int i = count; i < _slots.Length; i++)
                    HideHazard(i);
            }

            private void PaintHazard(int index, WalkHazard hazard)
            {
                if (_slots == null || index < 0 || index >= _slots.Length)
                    return;

                HazardSlot slot = _slots[index];
                if (slot.Root == null || slot.Rect == null)
                    return;

                float distance = hazard.Distance;
                if (distance < 0f)
                    distance = 0f;
                if (distance > 1f)
                    distance = 1f;

                float x0;
                float x1;
                LaneSpan(hazard.Lane, out x0, out x1);
                float pad = (x1 - x0) * 0.10f;
                float y = Mathf.Lerp(HazardNear, HazardFar, distance);
                slot.Rect.anchorMin = new Vector2(x0 + pad, y - HazardHalf);
                slot.Rect.anchorMax = new Vector2(x1 - pad, y + HazardHalf);
                slot.Rect.offsetMin = Vector2.zero;
                slot.Rect.offsetMax = Vector2.zero;

                bool dj = hazard.Actor == WalkActor.Dj;
                if (slot.Fill != null)
                    slot.Fill.color = dj ? DayLightPalette.HazardDj : DayLightPalette.HazardDog;
                FitMark(slot.Mark, dj ? Locale.Pick("DJ", "ДИ") : Locale.Pick("DOG", "ПЁС"));
                if (!slot.Root.activeSelf)
                    slot.Root.SetActive(true);
            }

            private static void FitMark(Text mark, string word)
            {
                if (mark == null)
                    return;

                bool fits = true;
                float width = mark.rectTransform.rect.width;
                float height = mark.rectTransform.rect.height;
                if (width > 1f && height > 1f)
                {
                    float need = ShellUi.MeasureWidth(mark.font, mark.fontSize, mark.fontStyle, word);
                    if (need > width - 4f || height + 0.5f < mark.fontSize)
                        fits = false;
                }

                mark.text = fits ? word : "";
            }

            private void HideHazard(int index)
            {
                if (_slots == null || index < 0 || index >= _slots.Length)
                    return;
                GameObject root = _slots[index].Root;
                if (root != null && root.activeSelf)
                    root.SetActive(false);
            }

            private string FormatClock()
            {
                float duration = WalkRun.DurationSeconds;
                float remain = duration - (_run != null ? _run.Elapsed : 0f);
                if (remain < 0f)
                    remain = 0f;

                int seconds = Mathf.CeilToInt(remain);
                int cap = Mathf.CeilToInt(duration);
                if (cap < 1)
                    cap = 30;
                if (seconds < 0)
                    seconds = 0;
                if (seconds > cap)
                    seconds = cap;

                int mins = seconds / 60;
                int secs = seconds % 60;
                return mins.ToString(CultureInfo.InvariantCulture)
                    + ":"
                    + secs.ToString("00", CultureInfo.InvariantCulture);
            }
        }
    }
}
