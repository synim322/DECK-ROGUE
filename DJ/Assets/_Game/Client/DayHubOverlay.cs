using System.Globalization;
using DeckRogue.Core;
using DeckRogue.Core.Meta;
using DeckRogue.Core.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckRogue.Client
{
    /// <summary>
    /// Afternoon street over the night menu. Walk to the shop, the booth door, or the alley.
    /// Same <see cref="SaveGameDocument"/> as the booth. No second scene.
    /// </summary>
    public static class DayHubOverlay
    {
        public const string CanvasName = "DayHubCanvas";

        private static bool _shop;
        private static GameObject _dayCanvas;
        private static Transform _betweenRoot;
        private static System.Action _betweenDone;

        internal static bool ShopOpen
        {
            get { return _shop; }
        }

        private const float SpawnX = 0.50f;
        private const float SpawnY = 0.42f;

        private static float _figX = SpawnX;
        private static float _figY = SpawnY;

        /// <summary>Result or final-night button sets this; the next menu mount opens the basement and clears it.</summary>
        public static bool EnterOnNextMenu;

        /// <summary>
        /// One-shot line under the cash register. The next basement sheet shows it once, then clears it.
        /// </summary>
        public static string ArrivalLine;

        public static void Mount()
        {
            _dayCanvas = GameObject.Find(CanvasName);
            if (_dayCanvas != null) return;

            ShellUi.EnsureEventSystem();
            Canvas canvas = ShellUi.CreateCanvas(CanvasName, 60);
            _dayCanvas = canvas.gameObject;
            RebuildSheet(canvas.transform);
        }

        public static void Close()
        {
            _shop = false;
            ParkAtCenter();
            DropCanvas();
        }

        /// <summary>
        /// Street after the booth. Drops a leftover sheet, reads the save again, and stands the DJ in the middle.
        /// </summary>
        public static void ReopenAtCenter()
        {
            _shop = false;
            ParkAtCenter();
            DropCanvas();
            Mount();
        }

        private static void ParkAtCenter()
        {
            _figX = SpawnX;
            _figY = SpawnY;
        }

        private static void DropCanvas()
        {
            GameObject canvas = GameObject.Find(CanvasName);
            if (canvas == null)
                return;
            canvas.name = CanvasName + "_old";
            _dayCanvas = null;
            canvas.SetActive(false);
            Object.Destroy(canvas);
        }

        /// <summary>
        /// A figure left on a door would walk through it on the first frame.
        /// Shop leave (0.24) and alley return (0.74) stay put.
        /// </summary>
        private static void KeepOffTheDoors()
        {
            bool booth = _figY >= 0.62f && _figX >= 0.38f && _figX <= 0.62f;
            bool shopMouth = _figX < 0.20f;
            bool alleyMouth = _figX > 0.80f;
            if (booth || shopMouth || alleyMouth)
                ParkAtCenter();
        }

        public static void ReturnFromAlley()
        {
            _shop = false;
            if (_figX > 0.80f)
                _figX = 0.74f;

            GameObject canvas = GameObject.Find(CanvasName);
            if (canvas == null)
            {
                Mount();
                return;
            }

            Transform alley = canvas.transform.Find("AlleyWalk");
            if (alley != null)
            {
                alley.gameObject.SetActive(false);
                Object.Destroy(alley.gameObject);
            }

            RebuildSheet(canvas.transform);
        }

        public static bool IsShowing => (_dayCanvas != null && _dayCanvas.activeInHierarchy)
            || (_betweenRoot != null && _betweenRoot.gameObject.activeInHierarchy);

        /// <summary>
        /// Shop sheet on the booth, with no street behind it.
        /// Returns false when the sheet cannot be shown; the caller continues the chain.
        /// An existing BetweenShop returns true and keeps its own leave button.
        /// </summary>
        public static bool PresentShop(Transform parent, System.Action onDone)
        {
            if (parent == null)
                return false;
            if (parent.Find("BetweenShop") != null)
                return true;

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return false;

            _betweenDone = onDone;
            var shopObject = new GameObject("BetweenShop");
            shopObject.transform.SetParent(parent, false);
            Stretch(shopObject.AddComponent<RectTransform>());
            shopObject.transform.SetAsLastSibling();
            _betweenRoot = shopObject.transform;
            BuildShop(_betweenRoot, save.Document, true);
            return true;
        }

        /// <summary>Drops a booth shop without opening the street or running its leave callback.</summary>
        public static void DismissBetween()
        {
            _betweenDone = null;
            if (_betweenRoot == null)
                return;
            Object.Destroy(_betweenRoot.gameObject);
            _betweenRoot = null;
        }

        private static void RefreshBetweenShop()
        {
            Transform parent = _betweenRoot != null ? _betweenRoot.parent : null;
            System.Action done = _betweenDone;
            if (_betweenRoot != null)
            {
                GameObject old = _betweenRoot.gameObject;
                _betweenRoot = null;
                old.SetActive(false);
                Object.Destroy(old);
            }

            PresentShop(parent, done);
        }

        private static void CloseBetweenShop()
        {
            System.Action done = _betweenDone;
            _betweenDone = null;
            if (_betweenRoot != null)
            {
                GameObject shop = _betweenRoot.gameObject;
                _betweenRoot = null;
                shop.SetActive(false);
                Object.Destroy(shop);
            }

            if (done != null)
                done();
        }

        private static void Rebuild()
        {
            GameObject canvas = GameObject.Find(CanvasName);
            if (canvas == null)
            {
                Mount();
                return;
            }

            RebuildSheet(canvas.transform);
        }

        private static void RebuildSheet(Transform canvas)
        {
            Transform old = canvas.Find("Sheet");
            if (old != null)
            {
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }

            var sheetObject = new GameObject("Sheet");
            sheetObject.transform.SetParent(canvas, false);
            Stretch(sheetObject.AddComponent<RectTransform>());

            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            if (_shop)
                BuildShop(sheetObject.transform, save.Document);
            else
                BuildStreet(sheetObject.transform, save.Document);

            HubCoachHost.Sync(canvas, save.Document);
        }

        private static void BuildStreet(Transform sheet, SaveGameDocument doc)
        {
            var profile = new MetaProfile(doc);
            Transform root = BuildFrame(sheet, "Day", DayLightPalette.Sky);
            HubStreetScenery.Paint(root);

            Text shopSign = ShellUi.Label(
                root,
                "ShopSign",
                Locale.Pick("Shop", "Магазин"),
                22,
                TextAnchor.MiddleCenter,
                DayLightPalette.Paper,
                new Vector2(0.04f, 0.78f),
                new Vector2(0.28f, 0.88f));
            ShellUi.UseWeight(shopSign, FontStyle.Bold);

            string night = doc.HasResumableCheckpoint && doc.PlayerSaved && doc.Checkpoint != null
                ? doc.Checkpoint.PlaceLine()
                : "";
            string booth = string.IsNullOrEmpty(night)
                ? Locale.Pick("Booth", "Пульт")
                : Locale.Pick("Booth", "Пульт") + "\n" + night;
            BuildDoor(
                root,
                "ToBooth",
                booth,
                new Vector2(0.40f, 0.62f),
                new Vector2(0.60f, 0.86f),
                GoToBooth,
                string.IsNullOrEmpty(night) ? 22 : 18);

            Text alleySign = ShellUi.Label(
                root,
                "AlleySign",
                Locale.Pick("Dog", "Собака"),
                20,
                TextAnchor.MiddleCenter,
                DayLightPalette.Paper,
                new Vector2(0.78f, 0.78f),
                new Vector2(0.96f, 0.86f));
            ShellUi.UseWeight(alleySign, FontStyle.Bold);
            HubCastArt.BuildWaitingDog(root);

            Image mouth = ShellUi.Panel(
                root,
                "Mouth",
                DayLightPalette.Plate,
                new Vector2(0.68f, 0.64f),
                new Vector2(0.98f, 0.74f),
                false);
            ShellUi.Label(
                mouth.transform,
                "Line",
                Locale.Pick("Already walked", "Уже гуляли"),
                18,
                TextAnchor.MiddleCenter,
                DayLightPalette.Paper,
                Vector2.zero,
                Vector2.one);
            mouth.gameObject.SetActive(false);

            RectTransform figure = HubCastArt.BuildPlayer(root);
            BuildChrome(root, doc, Locale.Pick("Street", "Улица"), true);

            ShellUi.Panel(root, "ToMenuRim", DayLightPalette.BoothGlow, new Vector2(0.02f, 0.02f), new Vector2(0.14f, 0.11f), false);
            Button menu = ShellUi.Button(
                root,
                "ToMenu",
                Locale.Pick("Menu", "В меню"),
                20,
                new Vector2(0.026f, 0.028f),
                new Vector2(0.134f, 0.102f),
                DayLightPalette.Plate,
                DayLightPalette.Paper,
                Close);
            menu.navigation = new Navigation { mode = Navigation.Mode.None };

            PadHold left = BuildMove(root, "Left", Locale.Pick("Left\nShop", "Лево\nМагазин"), -1f, 0f, new Vector2(0.18f, 0.02f), new Vector2(0.36f, 0.16f));
            PadHold right = BuildMove(root, "Right", Locale.Pick("Right\nDog", "Право\nСобака"), 1f, 0f, new Vector2(0.38f, 0.02f), new Vector2(0.56f, 0.16f));
            PadHold up = BuildMove(root, "Up", Locale.Pick("Up\nBooth", "Вверх\nПульт"), 0f, 1f, new Vector2(0.62f, 0.02f), new Vector2(0.80f, 0.16f));
            PadHold down = BuildMove(root, "Down", Locale.Pick("Down", "Вниз"), 0f, -1f, new Vector2(0.82f, 0.02f), new Vector2(0.98f, 0.16f));
            ShellUi.Panel(
                root,
                "CoachPads",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.18f, 0.02f),
                new Vector2(0.98f, 0.16f),
                false);

            KeepOffTheDoors();
            StreetWalker walker = sheet.gameObject.AddComponent<StreetWalker>();
            walker.Boot(figure, mouth.gameObject, _figX, _figY, profile.WalkAvailable, new[] { left, right, up, down });
        }

        private static void BuildShop(Transform sheet, SaveGameDocument doc, bool between = false)
        {
            var profile = new MetaProfile(doc);
            Transform root = BuildFrame(sheet, "Room", DayLightPalette.LeafDark);
            ShellUi.Scenery(root, "RecordShop", new Color(0.78f, 0.74f, 0.78f));
            BuildChrome(root, doc, Locale.Pick("Gear", "Железо"), false);

            BuildDeckCard(
                root, "CardStarter", DeckCatalog.DisplayName(DeckCatalog.StarterId),
                ShopDeckLine(DeckCatalog.StarterId), true, DeckCatalog.StarterPrice,
                new Vector2(0.03f, 0.66f), new Vector2(0.34f, 0.88f),
                profile, doc, DeckCatalog.StarterId);
            BuildDeckCard(
                root, "CardFilter", DeckCatalog.DisplayName(DeckCatalog.FilterId),
                ShopDeckLine(DeckCatalog.FilterId), true, DeckCatalog.FilterPrice,
                new Vector2(0.35f, 0.66f), new Vector2(0.66f, 0.88f),
                profile, doc, DeckCatalog.FilterId);
            BuildDeckCard(
                root, "CardStems", DeckCatalog.DisplayName(DeckCatalog.StemsId),
                ShopDeckLine(DeckCatalog.StemsId), true, DeckCatalog.StemsPrice,
                new Vector2(0.67f, 0.66f), new Vector2(0.97f, 0.88f),
                profile, doc, DeckCatalog.StemsId);
            BuildDeckCard(
                root, "CardLoop", DeckCatalog.DisplayName(DeckCatalog.LoopId),
                ShopDeckLine(DeckCatalog.LoopId), true, DeckCatalog.LoopPrice,
                new Vector2(0.03f, 0.42f), new Vector2(0.34f, 0.64f),
                profile, doc, DeckCatalog.LoopId);
            BuildDeckCard(
                root, "CardCue", DeckCatalog.DisplayName(DeckCatalog.CueId),
                ShopDeckLine(DeckCatalog.CueId), true, DeckCatalog.CuePrice,
                new Vector2(0.35f, 0.42f), new Vector2(0.66f, 0.64f),
                profile, doc, DeckCatalog.CueId);
            BuildDeckCard(
                root, "CardHardCut", DeckCatalog.DisplayName(DeckCatalog.HardCutId),
                ShopDeckLine(DeckCatalog.HardCutId), true, DeckCatalog.HardCutPrice,
                new Vector2(0.67f, 0.42f), new Vector2(0.97f, 0.64f),
                profile, doc, DeckCatalog.HardCutId);
            ShellUi.Panel(
                root,
                "CoachDecks",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0.03f, 0.42f),
                new Vector2(0.97f, 0.88f),
                false);

            BuildLeashRow(root, profile, doc);
            if (between)
            {
                BuildDoor(
                    root,
                    "Next",
                    Locale.Pick("Next", "Дальше"),
                    new Vector2(0.22f, 0.03f),
                    new Vector2(0.78f, 0.16f),
                    CloseBetweenShop,
                    26);
            }
            else
            {
                BuildDoor(
                    root,
                    "ToStreet",
                    Locale.Pick("To the street", "На улицу"),
                    new Vector2(0.22f, 0.03f),
                    new Vector2(0.78f, 0.16f),
                    LeaveShop,
                    26);
            }
        }

        private static Transform BuildFrame(Transform sheet, string fillName, Color fill)
        {
            Image edge = ShellUi.FullBleed(sheet, "Edge", DayLightPalette.Ink);
            Image face = ShellUi.Panel(edge.transform, fillName, fill, Vector2.zero, Vector2.one, true);
            Rect safe = Screen.safeArea;
            float width = Screen.width;
            float height = Screen.height;
            if (width < 1f)
                width = 1f;
            if (height < 1f)
                height = 1f;
            if (safe.width < 1f || safe.height < 1f)
            {
                face.rectTransform.anchorMin = Vector2.zero;
                face.rectTransform.anchorMax = Vector2.one;
            }
            else
            {
                face.rectTransform.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
                face.rectTransform.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
            }
            face.rectTransform.offsetMin = new Vector2(2f, 2f);
            face.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return face.transform;
        }

        private static void BuildChrome(Transform root, SaveGameDocument doc, string title, bool takeArrival)
        {
            bool hasArrival = takeArrival && !string.IsNullOrEmpty(ArrivalLine);
            string arrival = hasArrival ? ArrivalLine : "";
            if (hasArrival)
                ArrivalLine = "";

            string standing = Locale.Pick(
                "Three ways. Left: shop. Up: booth. Right: dog.",
                "Три хода. Налево — магазин. Вверх — пульт. Направо — собака.");
            string guide = hasArrival
                ? arrival
                : (takeArrival ? standing : "");
            bool hasGuide = guide.Length > 0;

            const float headerBottom = 0.905f;
            float titleRight = hasGuide ? 0.18f : 0.36f;
            ShellUi.Panel(
                root,
                "TitleChip",
                DayLightPalette.Plate,
                new Vector2(0.03f, headerBottom),
                new Vector2(titleRight, 0.985f),
                false);
            Text header = ShellUi.Label(
                root,
                "Header",
                title,
                30,
                TextAnchor.MiddleLeft,
                DayLightPalette.Paper,
                new Vector2(0.04f, headerBottom),
                new Vector2(titleRight - 0.01f, 0.98f));
            ShellUi.UseWeight(header, FontStyle.Bold);

            float coinLeft = hasGuide ? 0.80f : 0.74f;
            ShellUi.Panel(
                root,
                "CoinChip",
                DayLightPalette.Plate,
                new Vector2(coinLeft, headerBottom),
                new Vector2(0.98f, 0.985f),
                false);
            Disc(root, "CoinDisc", DayLightPalette.Coin, coinLeft + 0.028f, (headerBottom + 0.985f) * 0.5f, 14f);
            Text coins = ShellUi.Label(
                root,
                "Coins",
                doc.MetaCoins.ToString(CultureInfo.InvariantCulture),
                40,
                TextAnchor.MiddleRight,
                DayLightPalette.Coin,
                new Vector2(coinLeft + 0.054f, headerBottom),
                new Vector2(0.97f, 0.98f));
            ShellUi.UseWeight(coins, FontStyle.Bold);

            if (!hasGuide)
                return;

            ShellUi.Panel(
                root,
                "ArrivalWell",
                DayLightPalette.Plate,
                new Vector2(0.19f, headerBottom),
                new Vector2(0.79f, 0.985f),
                false);
            Text arrivalLabel = ShellUi.Label(
                root,
                "Arrival",
                guide,
                22,
                TextAnchor.MiddleLeft,
                DayLightPalette.Paper,
                new Vector2(0.20f, headerBottom),
                new Vector2(0.78f, 0.985f));
            ShellUi.UseWeight(arrivalLabel, FontStyle.Bold);
        }

        private static PadHold BuildMove(
            Transform parent,
            string name,
            string caption,
            float x,
            float y,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            ShellUi.Panel(parent, name + "Rim", DayLightPalette.BoothGlow, anchorMin, anchorMax, false);
            var innerMin = new Vector2(anchorMin.x + 0.004f, anchorMin.y + 0.008f);
            var innerMax = new Vector2(anchorMax.x - 0.004f, anchorMax.y - 0.008f);
            Button button = ShellUi.Button(
                parent,
                name,
                caption,
                24,
                innerMin,
                innerMax,
                DayLightPalette.Plate,
                DayLightPalette.Paper,
                Noop);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            PadHold hold = button.gameObject.AddComponent<PadHold>();
            hold.X = x;
            hold.Y = y;
            return hold;
        }

        private static void Noop()
        {
        }

        private static void BuildDeckCard(
            Transform parent,
            string name,
            string title,
            string blurb,
            bool showPrice,
            int price,
            Vector2 anchorMin,
            Vector2 anchorMax,
            MetaProfile profile,
            SaveGameDocument doc,
            string id)
        {
            bool onBooth = string.Equals(doc.EquippedDeckId, id, System.StringComparison.Ordinal);
            Color rim = onBooth ? DayLightPalette.BoothGlow : DayLightPalette.Ink;
            RectTransform face = Frame(parent, name, anchorMin, anchorMax, DayLightPalette.Plate, false, rim);
            bool bare = string.IsNullOrEmpty(blurb) && !showPrice;
            if (bare)
            {
                Text nameLabel = ShellUi.Label(
                    face,
                    "Name",
                    title,
                    32,
                    TextAnchor.MiddleCenter,
                    DayLightPalette.Paper,
                    new Vector2(0.06f, 0.40f),
                    new Vector2(0.94f, 0.82f));
                ShellUi.UseWeight(nameLabel, FontStyle.Bold);
            }
            else
            {
                Text nameLabel = ShellUi.Label(
                    face,
                    "Name",
                    title,
                    26,
                    TextAnchor.MiddleLeft,
                    DayLightPalette.Paper,
                    new Vector2(0.06f, 0.70f),
                    new Vector2(showPrice ? 0.72f : 0.94f, 0.97f));
                ShellUi.UseWeight(nameLabel, FontStyle.Bold);
                if (!string.IsNullOrEmpty(blurb))
                {
                    ShellUi.Label(
                        face,
                        "Blurb",
                        blurb,
                        18,
                        TextAnchor.MiddleLeft,
                        DayLightPalette.Paper,
                        new Vector2(0.06f, 0.30f),
                        new Vector2(0.94f, 0.69f));
                }

                if (showPrice)
                {
                    ShellUi.Label(
                        face,
                        "Price",
                        price.ToString(CultureInfo.InvariantCulture),
                        22,
                        TextAnchor.MiddleRight,
                        DayLightPalette.Coin,
                        new Vector2(0.74f, 0.70f),
                        new Vector2(0.94f, 0.97f));
                }
            }

            BuildDeckAction(face, profile, doc, id);
        }

        private static string ShopDeckLine(string id)
        {
            if (id == DeckCatalog.StarterId)
                return Locale.Pick("Dry crossfade · LOW · all installed controls stay", "Чистый фейдер · LOW · купленные ручки остаются");
            if (id == DeckCatalog.FilterId)
                return Locale.Pick("FILTER · softens the highs during a blend", "ФИЛЬТР · смягчает верх при сведении");
            if (id == DeckCatalog.StemsId)
                return Locale.Pick("PERC / MUSIC / LINE · blend drums A, melody B", "УДАР / МУЗЫКА / ЛИНИЯ · при сведении удар A, мелодия B");
            if (id == DeckCatalog.LoopId)
                return Locale.Pick("LOOP 1/2/4 bars · pulses the tops of a short loop during a blend", "ПЕТЛЯ 1/2/4 · пульсирует верхом короткой петли при сведении");
            if (id == DeckCatalog.CueId)
                return Locale.Pick("CUE on the quiet deck · headroom for two loud records", "КЬЮ тихой деки · запас громкости при сведении");
            return Locale.Pick("CUT chops the tops · tighter crossfader curve", "CUT режет верх · более резкая кривая фейдера");
        }

        private static void BuildDeckAction(Transform parent, MetaProfile profile, SaveGameDocument doc, string id)
        {
            var min = new Vector2(0.08f, 0.05f);
            var max = new Vector2(0.92f, 0.28f);
            bool owned = profile.Owns(id);
            bool equipped = string.Equals(doc.EquippedDeckId, id, System.StringComparison.Ordinal);
            if (owned && equipped)
            {
                ShellUi.Label(parent, "State", Locale.Pick("On the booth", "На пульте"), 22, TextAnchor.MiddleCenter, DayLightPalette.Paper, min, max);
                return;
            }

            if (owned)
            {
                ShellUi.Button(parent, "Equip", Locale.Pick("Select sound", "Выбрать звук"),
                    19, min, max, DayLightPalette.Plate, DayLightPalette.Paper, () => Wear(id));
                return;
            }

            if (!profile.HasPurchasePrerequisites(id))
            {
                ShellUi.Label(parent, "State", Locale.Pick("Install the other decks first", "Сначала собери остальные пульты"), 18, TextAnchor.MiddleCenter, DayLightPalette.Sun, min, max);
                return;
            }

            int price;
            if (!DeckCatalog.TryGetPrice(id, out price) || doc.MetaCoins < price)
            {
                ShellUi.Label(parent, "State", (id == profile.NextBoothLayer() ? Locale.Pick("Next · ", "Дальше · ") : "")
                    + Locale.Pick("Need ", "Ещё ") + System.Math.Max(0, price - doc.MetaCoins), 19, TextAnchor.MiddleCenter, DayLightPalette.Sun, min, max);
                return;
            }

            string buyId = id;
            ShellUi.Button(
                parent,
                "Buy",
                id == profile.NextBoothLayer() ? Locale.Pick("Next · Buy", "Дальше · Купить") : Locale.Pick("Buy", "Купить"),
                22,
                min,
                max,
                DayLightPalette.BoothGlow,
                DayLightPalette.Ink,
                () => Buy(buyId));
        }

        private static void BuildLeashRow(Transform parent, MetaProfile profile, SaveGameDocument doc)
        {
            RectTransform face = Frame(
                parent,
                "LeashRow",
                new Vector2(0.03f, 0.20f),
                new Vector2(0.97f, 0.40f),
                DayLightPalette.Plate,
                false);

            ShellUi.Label(
                face,
                "Name",
                Locale.Pick("Spare leash", "Запасной поводок"),
                24,
                TextAnchor.MiddleLeft,
                DayLightPalette.Paper,
                new Vector2(0.03f, 0.12f),
                new Vector2(0.36f, 0.88f));

            bool owned = profile.Owns(DeckCatalog.SpareLeashId);
            float y0 = owned ? 0.22f : 0.40f;
            float y1 = owned ? 0.78f : 0.60f;
            ShellUi.Panel(
                face,
                "Strip",
                DayLightPalette.BoothGlow,
                new Vector2(0.38f, y0),
                new Vector2(0.58f, y1));

            ShellUi.Label(
                face,
                "Price",
                DeckCatalog.SpareLeashPrice.ToString(CultureInfo.InvariantCulture),
                24,
                TextAnchor.MiddleCenter,
                DayLightPalette.Coin,
                new Vector2(0.60f, 0.12f),
                new Vector2(0.74f, 0.88f));

            var min = new Vector2(0.76f, 0.14f);
            var max = new Vector2(0.98f, 0.86f);
            if (owned)
            {
                ShellUi.Label(face, "State", Locale.Pick("Worn", "Надет"), 22, TextAnchor.MiddleCenter, DayLightPalette.Paper, min, max);
                return;
            }

            if (doc.MetaCoins < DeckCatalog.SpareLeashPrice)
            {
                ShellUi.Label(face, "State", Locale.Pick("Need ", "Ещё ") + (DeckCatalog.SpareLeashPrice - doc.MetaCoins), 19, TextAnchor.MiddleCenter, DayLightPalette.Sun, min, max);
                return;
            }

            ShellUi.Button(
                face,
                "Buy",
                Locale.Pick("Buy", "Купить"),
                22,
                min,
                max,
                DayLightPalette.BoothGlow,
                DayLightPalette.Ink,
                () => Buy(DeckCatalog.SpareLeashId));
        }

        private static void BuildDoor(
            Transform parent,
            string name,
            string caption,
            Vector2 anchorMin,
            Vector2 anchorMax,
            UnityEngine.Events.UnityAction onClick,
            int fontSize = 26)
        {
            RectTransform face = Frame(parent, name, anchorMin, anchorMax, DayLightPalette.Plate, false, DayLightPalette.BoothGlow);
            Button button = ShellUi.Button(
                face,
                "Hit",
                caption,
                fontSize,
                Vector2.zero,
                Vector2.one,
                DayLightPalette.Plate,
                DayLightPalette.Paper,
                onClick);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private static RectTransform Frame(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color fill,
            bool block)
        {
            return Frame(parent, name, anchorMin, anchorMax, fill, block, DayLightPalette.Ink);
        }

        private static RectTransform Frame(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color fill,
            bool block,
            Color border)
        {
            Image edge = ShellUi.Panel(parent, name, border, anchorMin, anchorMax, block);
            Image face = ShellUi.Panel(edge.transform, "Face", fill, Vector2.zero, Vector2.one, false);
            face.rectTransform.offsetMin = new Vector2(2f, 2f);
            face.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return face.rectTransform;
        }

        private static void Disc(Transform parent, string name, Color color, float cx, float cy, float radiusPx)
        {
            float rx = radiusPx / 1920f;
            float ry = radiusPx / 1080f;
            float[] span = { 0.42f, 0.72f, 0.92f, 1f, 0.92f, 0.72f, 0.42f };
            int rows = span.Length;
            for (int i = 0; i < rows; i++)
            {
                float y0 = cy - ry + (2f * ry) * i / rows;
                float y1 = cy - ry + (2f * ry) * (i + 1) / rows + 0.0006f;
                float rowRx = rx * span[i];
                ShellUi.Panel(parent, name + i, color, new Vector2(cx - rowRx, y0), new Vector2(cx + rowRx, y1), false);
            }
        }

        private static void Buy(string id)
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null)
                return;

            var profile = new MetaProfile(save.Document);
            if (!profile.TryPurchase(id))
                return;
            if (DeckCatalog.IsDeck(id))
                profile.TryEquip(id);
            save.Flush(SaveFlushTrigger.MetaWalletChanged);
            PaintShopOrStreet();
        }

        private static void Wear(string id)
        {
            GameSaveService save = GameSaveService.Ensure();
            if (save.Document == null || !new MetaProfile(save.Document).TryEquip(id)) return;
            save.Flush(SaveFlushTrigger.MetaWalletChanged);
            PaintShopOrStreet();
        }

        private static void PaintShopOrStreet()
        {
            if (_betweenRoot != null)
                RefreshBetweenShop();
            else
                Rebuild();
        }

        private static void GoToBooth()
        {
            HubCoachHost.NotifyBooth();
            _shop = false;
            ParkAtCenter();
            DropCanvas();
            GameSaveService save = GameSaveService.Ensure();
            if (save.HasResumableCheckpoint)
            {
                save.PendingResume = true;
                SceneManager.LoadScene(ShellScenes.AudioSpike);
                return;
            }

            save.PendingResume = false;
            SceneManager.LoadScene(ShellScenes.AudioSpike);
        }

        private static void OpenShop()
        {
            _shop = true;
            Rebuild();
        }

        private static void LeaveShop()
        {
            _shop = false;
            _figX = 0.24f;
            _figY = 0.46f;
            Rebuild();
        }

        private static void OpenAlley()
        {
            GameObject canvas = GameObject.Find(CanvasName);
            if (canvas == null)
                return;
            AlleyWalkOverlay.Open(canvas.transform);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Hold a direction. Finger down walks; finger up stops.</summary>
        internal sealed class PadHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            private int _pressed;

            public float X;
            public float Y;

            public bool Held
            {
                get { return _pressed > 0; }
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                _pressed++;
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (_pressed > 0)
                    _pressed--;
            }

            private void OnDisable()
            {
                _pressed = 0;
            }
        }

        /// <summary>Walks the DJ on the street. Anchor units, about 0.55 per second.</summary>
        private sealed class StreetWalker : MonoBehaviour
        {
            private const float Speed = 0.55f;
            private const float MinX = 0.08f;
            private const float MaxX = 0.92f;
            private const float MinY = 0.20f;
            private const float MaxY = 0.70f;

            private RectTransform _figure;
            private GameObject _mouth;
            private PadHold[] _holds;
            private float _x = 0.50f;
            private float _y = 0.42f;
            private bool _canWalk;
            private bool _booted;
            private bool _left;
            private bool _walked;

            public void Boot(RectTransform figure, GameObject mouth, float x, float y, bool canWalk, PadHold[] holds)
            {
                _figure = figure;
                _mouth = mouth;
                _x = x;
                _y = y;
                _canWalk = canWalk;
                _holds = holds;
                _booted = true;
                PlaceFigure();
            }

            private void Update()
            {
                if (!_booted || _left)
                    return;

                Transform canvas = transform.parent;
                if (canvas != null && canvas.Find("AlleyWalk") != null)
                    return;

                float dt = Time.unscaledDeltaTime;
                if (float.IsNaN(dt) || dt < 0f)
                    dt = 0f;

                float x = 0f;
                float y = 0f;
                if (_holds != null)
                {
                    for (int i = 0; i < _holds.Length; i++)
                    {
                        PadHold hold = _holds[i];
                        if (hold == null || !hold.Held)
                            continue;
                        x += hold.X;
                        y += hold.Y;
                    }
                }

                Keyboard keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                        x -= 1f;
                    if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                        x += 1f;
                    if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                        y += 1f;
                    if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                        y -= 1f;
                }

                float mag = Mathf.Sqrt(x * x + y * y);
                if (mag > 0.001f)
                {
                    if (mag > 1f)
                    {
                        x /= mag;
                        y /= mag;
                    }

                    _x += x * Speed * dt;
                    _y += y * Speed * dt;
                    _walked = true;
                }

                _x = Mathf.Clamp(_x, MinX, MaxX);
                _y = Mathf.Clamp(_y, MinY, MaxY);
                _figX = _x;
                _figY = _y;
                PlaceFigure();

                if (!_walked)
                    return;

                if (_x < 0.20f)
                {
                    _left = true;
                    enabled = false;
                    OpenShop();
                    return;
                }

                if (_x > 0.80f && _canWalk)
                {
                    OpenAlley();
                    Transform parent = transform.parent;
                    if (parent != null && parent.Find("AlleyWalk") != null)
                    {
                        _left = true;
                        enabled = false;
                    }

                    return;
                }

                bool showMouth = _x > 0.80f && !_canWalk;
                if (_mouth != null && _mouth.activeSelf != showMouth)
                    _mouth.SetActive(showMouth);
                if (showMouth && _mouth != null)
                    _mouth.transform.SetAsLastSibling();

                if (_y >= 0.62f && _x >= 0.38f && _x <= 0.62f)
                {
                    _left = true;
                    enabled = false;
                    GoToBooth();
                }
            }

            private void PlaceFigure()
            {
                if (_figure == null)
                    return;
                const float halfW = 0.022f;
                const float height = 0.12f;
                _figure.anchorMin = new Vector2(_x - halfW, _y);
                _figure.anchorMax = new Vector2(_x + halfW, _y + height);
                _figure.offsetMin = Vector2.zero;
                _figure.offsetMax = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Afternoon roles for the leftover hub glyph. Field names stay.
    /// Soot is the tan coat so the dog does not turn into an ink blot.
    /// </summary>
    internal static class DayHubPalette
    {
        public static readonly Color Day = Hex("8CDBFC");
        public static readonly Color Concrete = Hex("E8A878");
        public static readonly Color Soot = Hex("E8A86A");
        public static readonly Color Plate = Hex("2C2044");
        public static readonly Color Cream = Hex("F6F1E6");
        public static readonly Color Copper = Hex("F5C04A");

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                return color;
            return Color.magenta;
        }
    }

    /// <summary>Four tan rectangles. No eyes. Hub door and alley share this glyph.</summary>
    internal static class HubDog
    {
        public static RectTransform Build(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            Image root = ShellUi.Panel(parent, name, new Color(0f, 0f, 0f, 0f), anchorMin, anchorMax, false);
            ShellUi.Panel(root.transform, "Tail", DayHubPalette.Soot, new Vector2(0.00f, 0.34f), new Vector2(0.22f, 0.52f));
            Image body = ShellUi.Panel(root.transform, "Body", DayHubPalette.Soot, new Vector2(0.16f, 0.28f), new Vector2(0.70f, 0.62f));
            ShellUi.Panel(root.transform, "Head", DayHubPalette.Soot, new Vector2(0.62f, 0.46f), new Vector2(0.96f, 0.88f));
            ShellUi.Panel(root.transform, "Leg", DayHubPalette.Soot, new Vector2(0.34f, 0.02f), new Vector2(0.50f, 0.34f));
            return body.rectTransform;
        }
    }
}
