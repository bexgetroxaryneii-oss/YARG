#if UNITY_IOS || YARG_TOUCH_OVERLAY || YARG_MOBILE_UI
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using YARG.Core.Chart;
using YARG.Gameplay;
using YARG.Gameplay.Player;
using YARG.Player;
using YARG.Settings;

namespace YARG.Input.Touch
{
    /// <summary>
    /// YARG iOS port: tap mode for five-fret guitar on a touch screen.
    /// <list type="bullet">
    /// <item>Invisible lanes over the lower half of the highway, one per fret. A finger on a
    /// lane holds that fret; sliding across lanes hammers on and pulls off.</item>
    /// <item>No strumming: a touch player's notes are all taps (YARG's "All Taps") with the
    /// lenient Casual timing (see <see cref="IsTouchPlayer"/>).</item>
    /// <item>Holding a lane also counts for the next note on that fret: the fret is let go
    /// for one frame just before the note, so fast repeated notes can be held instead of
    /// tapped.</item>
    /// <item>A touch anywhere off the highway activates star power; it can also go off by
    /// itself when the bar is full (Settings).</item>
    /// </list>
    /// The lanes drive the same virtual gamepad as the on-screen pads, so the profile bound to
    /// it ("Default Gamepad as 5F Guitar") plays.
    /// </summary>
    public sealed class TouchTapLanes : MonoBehaviour
    {
        private static readonly string[] FRET_PATHS =
        {
            "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast", "<Gamepad>/buttonNorth",
            "<Gamepad>/buttonWest", "<Gamepad>/leftShoulder",
        };
        private const string STAR_POWER_PATH = "<Gamepad>/select";

        /// <summary>How far ahead of a note a held fret is let go and pressed again.</summary>
        private const double RETAP_LEAD = 0.05;
        /// <summary>How early a tap may come for an open note.</summary>
        private const double OPEN_REACH = 0.12;
        /// <summary>Upper edge of the touch lanes, as a fraction of the highway from the strike line.</summary>
        private const float LANE_TOP = 0.5f;

        private readonly VirtualButton[] _frets = new VirtualButton[5];
        private VirtualButton _starPower;
        private readonly Dictionary<int, int> _touchLanes = new(); // touch id -> lane (-1 = off the highway)
        private readonly HashSet<int> _seenTouches = new();
        private int _retapNoteIndex = -1;
        private int _lastHeld;
        private int _lastOutput;
        private int _autoRepeats;
        private bool _openPulse;
        private int _starPowerPulse;
        private GameManager _gameManager;
        private FiveFretGuitarPlayer _player;
        private RectTransform[] _blockers = System.Array.Empty<RectTransform>();

        public static bool Enabled =>
            SettingsManager.SettingContainer.IsInitialized && SettingsManager.Settings.TouchTapMode.Value;

        /// <summary>
        /// A player who plays only with the touch screen: not a bot, and every controller is an
        /// on-screen one (not a native device). Anyone with a real guitar, gamepad or keyboard
        /// bound keeps the normal rules, so the easier touch rules cannot be used with one.
        /// </summary>
        public static bool IsTouchPlayer(YargPlayer player)
        {
            if (!Enabled || player == null || player.Profile.IsBot)
            {
                return false;
            }
            var controllers = player.DeviceInfo.Controllers;
            return controllers.Count > 0 && controllers.All(d => d is Gamepad && !d.native);
        }

        /// <summary>UI the lanes must not take touches from (the pause button, the PADS pill).</summary>
        public void SetBlockers(params RectTransform[] blockers) => _blockers = blockers;

        private void Awake()
        {
            for (int i = 0; i < _frets.Length; i++)
            {
                _frets[i] = VirtualButton.Create(transform, $"Tap Fret {i + 1}", FRET_PATHS[i]);
            }
            _starPower = VirtualButton.Create(transform, "Tap Star Power", STAR_POWER_PATH);
        }

        private void Update()
        {
            if (!FindPlayer() || _gameManager.Paused)
            {
                ReleaseAll();
                return;
            }

            var engine = _player.Engine;
            var notes = _player.NoteTrack.Notes;
            var next = engine.NoteIndex < notes.Count ? notes[engine.NoteIndex] : null;
            double untilNext = next != null ? next.Time - _gameManager.InputTime : double.MaxValue;

            // Fingers: which lane each is on now, and any new touch.
            int heldMask = 0;
            bool newLaneTouch = false;
            _seenTouches.Clear();
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed)
                    {
                        continue;
                    }

                    int id = touch.touchId.ReadValue();
                    var position = touch.position.ReadValue();
                    _seenTouches.Add(id);

                    if (!_touchLanes.TryGetValue(id, out int lane))
                    {
                        if (IsBlocked(position))
                        {
                            _touchLanes[id] = -2; // On UI: ignored until lifted.
                            continue;
                        }

                        lane = LaneAt(position);
                        _touchLanes[id] = lane;
                        if (lane < 0)
                        {
                            OnTouchOffHighway(engine);
                        }
                        else
                        {
                            newLaneTouch = true;
                        }
                    }
                    else if (lane >= 0)
                    {
                        // Sliding across lanes moves the finger's fret (hammer-ons, pull-offs).
                        int now = LaneAt(position);
                        if (now >= 0)
                        {
                            lane = now;
                            _touchLanes[id] = lane;
                        }
                    }

                    if (lane >= 0)
                    {
                        heldMask |= 1 << lane;
                    }
                }
            }

            foreach (int id in _touchLanes.Keys.Where(id => !_seenTouches.Contains(id)).ToList())
            {
                _touchLanes.Remove(id);
            }

            // What the fingers mean for the next note (chord shortcut), then the taps:
            //  - a change in what the fingers hold, while it plays the next note, is a hit
            //    (the frets are let go for one frame if the output would not change);
            //  - holding also counts for one repeat of the same note or chord.
            bool inReach = next != null && untilNext <= RETAP_LEAD;
            int need = next != null ? FretMask(next) : 0;
            int output = next != null ? Effective(heldMask, next) : heldMask;
            bool plays = need != 0 && (output & need) == need;
            bool fingersChanged = heldMask != _lastHeld;

            if (fingersChanged)
            {
                _autoRepeats = 1;
                if (plays && output == _lastOutput)
                {
                    output &= ~need;
                    _retapNoteIndex = engine.NoteIndex;
                }
            }
            else if (inReach && plays && engine.NoteIndex != _retapNoteIndex && output == _lastOutput &&
                _autoRepeats > 0)
            {
                output &= ~need;
                _autoRepeats--;
                _retapNoteIndex = engine.NoteIndex;
            }

            // Open notes are hit by letting go of everything: a fresh tap on the lanes
            // presses for a frame and then lets go for as long as the open note is next.
            if (next != null && need == 0 && untilNext <= OPEN_REACH)
            {
                if (newLaneTouch)
                {
                    _openPulse = true;
                }
                else if (_openPulse)
                {
                    output = 0;
                }
            }
            else
            {
                _openPulse = false;
            }

            _lastHeld = heldMask;
            _lastOutput = output;
            Apply(output);
            UpdateStarPower(engine);
        }

        private bool FindPlayer()
        {
            if (_gameManager == null)
            {
                _gameManager = FindAnyObjectByType<GameManager>();
                _player = null;
            }
            if (_gameManager == null || !_gameManager.IsSongStarted)
            {
                return false;
            }
            if (_player == null)
            {
                _player = FindObjectsByType<FiveFretGuitarPlayer>(FindObjectsSortMode.None)
                    .FirstOrDefault(p => IsTouchPlayer(p.Player));
            }
            return _player != null;
        }

        private static int FretMask(GuitarNote note)
        {
            // NoteMask: bit 0 is open, bits 1-5 green to orange.
            int mask = 0;
            foreach (var n in note.AllNotes)
            {
                mask |= n.NoteMask >> 1;
            }
            return mask & 0b11111;
        }

        /// <summary>
        /// Chord shortcut: holding a chord's lowest fret and any of its higher frets plays the
        /// whole chord (so 3 to 5 note chords are played with two fingers, rocking the upper
        /// one between the chord's frets).
        /// </summary>
        private static int Effective(int held, GuitarNote note)
        {
            int need = FretMask(note);
            if (need == 0 || (need & (need - 1)) == 0)
            {
                return held; // Open or single note.
            }

            int lowest = need & -need;
            int upper = need & ~lowest;
            return (held & lowest) != 0 && (held & upper) != 0 ? need : held;
        }

        private int Pressed()
        {
            int mask = 0;
            for (int i = 0; i < _frets.Length; i++)
            {
                if (_frets[i].IsDown)
                {
                    mask |= 1 << i;
                }
            }
            return mask;
        }

        private void Apply(int mask)
        {
            for (int i = 0; i < _frets.Length; i++)
            {
                _frets[i].Set((mask & (1 << i)) != 0);
            }
        }

        private void ReleaseAll()
        {
            Apply(0);
            _starPower.Set(false);
            _touchLanes.Clear();
        }

        // ---- Star power ----

        private void OnTouchOffHighway(YARG.Core.Engine.BaseEngine engine)
        {
            if (engine.CanStarPowerActivate && !engine.BaseStats.IsStarPowerActive)
            {
                _starPowerPulse = 2; // Pressed for a couple of frames.
            }
        }

        private void UpdateStarPower(YARG.Core.Engine.BaseEngine engine)
        {
            if (SettingsManager.Settings.TouchAutoStarPower.Value && !engine.BaseStats.IsStarPowerActive &&
                engine.GetStarPowerBarAmount() >= 0.999 && _starPowerPulse == 0)
            {
                _starPowerPulse = 2;
            }

            _starPower.Set(_starPowerPulse > 0);
            if (_starPowerPulse > 0)
            {
                _starPowerPulse--;
            }
        }

        // ---- Where the lanes are ----

        private bool IsBlocked(Vector2 position)
        {
            foreach (var blocker in _blockers)
            {
                if (blocker != null && blocker.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(blocker, position, null))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The fret lane under a screen point, or -1 off the highway. The highway is projected
        /// from the track camera: lanes run from the bottom of the screen up to
        /// <see cref="LANE_TOP"/> of the way from the strike line to the far end.
        /// </summary>
        private int LaneAt(Vector2 position)
        {
            var camera = _player.TrackCamera;
            if (camera == null)
            {
                return -1;
            }

            var origin = _player.transform.position;
            float halfWidth = TrackPlayer.TRACK_WIDTH / 2f;
            float strikeZ = TrackPlayer.STRIKE_LINE_POS;
            float topZ = Mathf.Lerp(strikeZ, _player.ZeroFadePosition, LANE_TOP);

            Vector2 Project(float x, float z) => camera.WorldToScreenPoint(origin + new Vector3(x, 0f, z));
            var strikeLeft = Project(-halfWidth, strikeZ);
            var strikeRight = Project(halfWidth, strikeZ);
            var topLeft = Project(-halfWidth, topZ);
            var topRight = Project(halfWidth, topZ);

            if (position.y > topLeft.y)
            {
                return -1; // Above the lanes.
            }

            // Below the strike line the lanes keep the strike line's width (thumb room).
            float t = position.y >= strikeLeft.y
                ? Mathf.InverseLerp(strikeLeft.y, topLeft.y, position.y)
                : 0f;
            float left = Mathf.Lerp(strikeLeft.x, topLeft.x, t);
            float right = Mathf.Lerp(strikeRight.x, topRight.x, t);
            if (position.x < left || position.x > right)
            {
                return -1;
            }

            int lane = Mathf.FloorToInt((position.x - left) / (right - left) * _frets.Length);
            return Mathf.Clamp(lane, 0, _frets.Length - 1);
        }

        /// <summary>An invisible on-screen control: one gamepad button driven from code.</summary>
        private sealed class VirtualButton : OnScreenControl
        {
            [InputControl(layout = "Button")]
            [SerializeField]
            private string _controlPath;

            public bool IsDown { get; private set; }

            protected override string controlPathInternal
            {
                get => _controlPath;
                set => _controlPath = value;
            }

            public static VirtualButton Create(Transform parent, string name, string path)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.SetActive(false);
                var button = go.AddComponent<VirtualButton>();
                button.controlPath = path;
                go.SetActive(true);
                return button;
            }

            public void Set(bool down)
            {
                if (down != IsDown)
                {
                    IsDown = down;
                    SendValueToControl(down ? 1f : 0f);
                }
            }
        }
    }
}
#endif
