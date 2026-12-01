using DeckRogue.Core.Meta;
using DeckRogue.Core.Save;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeckRogue.Client
{
    /// <summary>
    /// Runs the day-street lesson on the hub canvas. The sheet can rebuild; this stays.
    /// </summary>
    public sealed class HubCoachHost : MonoBehaviour
    {
        private static HubCoachHost _live;

        private HubCoach _coach;
        private HubCoachOverlay _ui;
        private bool _ack;
        private bool _booth;
        private bool _closed;

        public static void Sync(Transform canvas, SaveGameDocument doc)
        {
            if (canvas == null || doc == null)
                return;

            if (doc.Settings != null && doc.Settings.HubCoachCompleted)
            {
                HubCoachHost done = canvas.GetComponent<HubCoachHost>();
                if (done != null)
                    Destroy(done);
                return;
            }

            if (canvas.GetComponent<HubCoachHost>() == null)
                canvas.gameObject.AddComponent<HubCoachHost>();
        }

        public static void NotifyBooth()
        {
            if (_live != null)
                _live.PushBooth();
        }

        private void Awake()
        {
            _live = this;
            _coach = new HubCoach();
            _ui = new HubCoachOverlay(transform, () => _ack = true);
        }

        private void OnDestroy()
        {
            if (_live == this)
                _live = null;
            if (_ui != null)
                _ui.Dismiss();
        }

        private void Update()
        {
            TickCoach();
        }

        private void PushBooth()
        {
            _booth = true;
            TickCoach();
        }

        private void TickCoach()
        {
            if (_closed || _coach == null || _ui == null)
                return;

            Transform sheet = transform.Find("Sheet");
            bool alley = transform.Find("AlleyWalk") != null;
            HubCard card;
            bool hasCard = _coach.TryGetCard(out card);
            RectTransform anchor = hasCard ? FindAnchor(sheet, card.Spotlight) : null;

            GameSaveService save = GameSaveService.Ensure();
            SaveGameDocument doc = save.Document;
            var signals = new HubSignals();
            signals.InShop = DayHubOverlay.ShopOpen;
            signals.InAlley = alley;
            signals.SpotlightVisible = anchor != null && anchor.gameObject.activeInHierarchy;
            signals.Moved = Moved(sheet);
            signals.WalkAvailable = doc == null || !doc.WalkUsedThisDay;
            signals.BoothEntered = _booth;
            signals.Acknowledged = _ack;

            _coach.Observe(signals);
            _ack = false;
            _booth = false;

            if (_coach.IsFinished)
            {
                Finish(_coach.WasShown);
                return;
            }

            if (alley || !_coach.TryGetCard(out card))
            {
                _ui.Hide();
                return;
            }

            anchor = FindAnchor(sheet, card.Spotlight);
            if (anchor == null || !anchor.gameObject.activeInHierarchy)
            {
                _ui.Hide();
                return;
            }

            _ui.Present(card, anchor);
            _ui.Tick(Time.unscaledDeltaTime);
        }

        private void Finish(bool persist)
        {
            if (_closed)
                return;
            _closed = true;
            if (_ui != null)
                _ui.Hide();
            if (persist)
            {
                GameSaveService save = GameSaveService.Ensure();
                save.MarkHubCoachCompleted();
            }

            Destroy(this);
        }

        private static bool Moved(Transform sheet)
        {
            if (Held(sheet, "Left") || Held(sheet, "Right") || Held(sheet, "Up") || Held(sheet, "Down"))
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return false;

            return keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed
                || keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed
                || keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed
                || keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        }

        private static bool Held(Transform sheet, string name)
        {
            Transform pad = FindDeep(sheet, name);
            if (pad == null)
                return false;
            DayHubOverlay.PadHold hold = pad.GetComponent<DayHubOverlay.PadHold>();
            return hold != null && hold.Held;
        }

        private static RectTransform FindAnchor(Transform sheet, HubSpotlight spotlight)
        {
            Transform found = FindDeep(sheet, AnchorName(spotlight));
            if (found == null)
                return null;
            return found as RectTransform;
        }

        private static string AnchorName(HubSpotlight spotlight)
        {
            switch (spotlight)
            {
                case HubSpotlight.Pads:
                    return "CoachPads";
                case HubSpotlight.Gear:
                    return "Left";
                case HubSpotlight.Decks:
                    return "CoachDecks";
                case HubSpotlight.Street:
                    return "ToStreet";
                case HubSpotlight.Dog:
                    return "Right";
                case HubSpotlight.Booth:
                    return "ToBooth";
                default:
                    return "";
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name))
                return null;
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
