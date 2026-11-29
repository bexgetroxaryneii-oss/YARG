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
        private GuitarNote _openNote;
        private int _starPowerPulse;
        private GameManager _gameManager;
        private FiveFretGuitarPlayer _player;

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

        private TapSurface _surface;
        private bool _reportedSearch;
        private YARG.Gameplay.Visuals.HighwayCameraRendering _highways;

        /// <summary>
        /// Test fingers (editor preview): pointer id to screen position, added to the real
        /// touches. Lets several fingers be tried without a multi-touch screen.
        /// </summary>
        public static readonly Dictionary<int, Vector2> Injected = new();

        /// <summary>Editor preview: log the projected highway once.</summary>
        public static bool LogGeometry;

#if UNITY_EDITOR
        // ---- Touch test bot (editor preview) ----
        // Plays through the touch lanes like two thumbs: a chord is held as its lowest fret plus
        // one higher fret (the chord shortcut), rocking the upper finger between the chord's
        // higher frets on repeated chords. Shows that the shortcut and the re-taps hit.

        public static bool TestBotOn;
        public static string TestBotStatus = "not running";
        private int _botNoteIndex = -1;
        private int _botRock;

        private void DriveTestBot(GuitarNote next, double untilNext, int noteIndex)
        {
            const double LEAD = 0.015;
            if (next == null)
            {
                Injected.Clear();
                return;
            }

            if (noteIndex != _botNoteIndex && untilNext <= LEAD)
            {
                _botNoteIndex = noteIndex;
                int need = FretMask(next);
                if (need == 0)
                {
                    // Open / let-go: lift everything, then a fresh tap.
                    Injected.Clear();
                    Injected[4000 + noteIndex] = LaneCenter(2);
                }
                else
                {
                    var lanes = new List<int>();
                    for (int lane = 0; lane < 5; lane++)
                    {
                        if ((need & (1 << lane)) != 0)
                        {
                            lanes.Add(lane);
                        }
                    }

                    int lowest = lanes[0];
                    // Lowest fret: the same finger while it stays the lowest.
                    foreach (int id in new List<int>(Injected.Keys))
                    {
                        if (id != 3000 + lowest && !(id >= 3100 && id < 4000))
                        {
                            Injected.Remove(id);
                        }
                    }
                    Injected[3000 + lowest] = LaneCenter(lowest);

                    // Upper finger: triples and up rock (slide) between the chord's higher frets;
                    // a double note's single upper fret is lifted and tapped again instead.
                    foreach (int id in new List<int>(Injected.Keys))
                    {
                        if (id >= 3100 && id < 4000)
                        {
                            Injected.Remove(id);
                        }
                    }
                    if (lanes.Count > 2)
                    {
                        int upper = lanes[1 + _botRock++ % (lanes.Count - 1)];
                        Injected[3100] = LaneCenter(upper);
                    }
                    else if (lanes.Count == 2)
                    {
                        Injected[3200 + noteIndex % 500] = LaneCenter(lanes[1]);
                    }
                }
            }

            var stats = _player.Engine.BaseStats;
            TestBotStatus = $"hit {stats.NotesHit} of {noteIndex} passed (total {stats.TotalNotes}), combo {stats.Combo}";
        }

        // Touch markers (editor preview): a circle where each finger is, in its lane's colour.
        private static readonly Color[] LANE_COLORS =
        {
            new(0.2f, 0.9f, 0.3f), new(1f, 0.25f, 0.25f), new(1f, 0.9f, 0.2f),
            new(0.25f, 0.55f, 1f), new(1f, 0.6f, 0.15f),
        };
        private readonly List<UnityEngine.UI.Image> _markers = new();

        private void ShowTouchMarkers()
        {
            var parent = _surface.transform.parent as RectTransform;
            int used = 0;
            foreach (var (id, position) in _surface.Pointers)
            {
                if (used == _markers.Count)
                {
                    var go = new GameObject("Touch Marker", typeof(RectTransform));
                    var rect = (RectTransform) go.transform;
                    rect.SetParent(parent, false);
                    rect.sizeDelta = new Vector2(110f, 110f);
                    var image = YARG.Menu.IosTouchStyle.AddRoundedImage(go, Color.white);
                    image.raycastTarget = false;
                    var ring = YARG.Menu.IosTouchStyle.AddRoundedImage(
                        new GameObject("Core", typeof(RectTransform)), Color.white);
                    ring.rectTransform.SetParent(rect, false);
                    ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    ring.rectTransform.sizeDelta = new Vector2(46f, 46f);
                    ring.raycastTarget = false;
                    _markers.Add(image);
                }

                var marker = _markers[used++];
                marker.gameObject.SetActive(true);
                marker.transform.SetAsLastSibling();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, position, null, out var local);
                var markerRect = marker.rectTransform;
                markerRect.anchorMin = markerRect.anchorMax = new Vector2(0.5f, 0.5f);
                markerRect.anchoredPosition = local;
                int lane = _touchLanes.TryGetValue(id, out int l) ? l : -1;
                var color = lane >= 0 ? LANE_COLORS[lane] : Color.white;
                marker.color = new Color(color.r, color.g, color.b, 0.45f);
            }

            for (int i = used; i < _markers.Count; i++)
            {
                _markers[i].gameObject.SetActive(false);
            }
        }

        private Vector2 LaneCenter(int lane)
        {
            if (_highways == null)
            {
                _highways = FindAnyObjectByType<YARG.Gameplay.Visuals.HighwayCameraRendering>();
            }
            var camera = _player.TrackCamera;
            float halfWidth = TrackPlayer.TRACK_WIDTH / 2f;
            float x = -halfWidth + (lane + 0.5f) * TrackPlayer.TRACK_WIDTH / _frets.Length;
            var world = _player.transform.position + new Vector3(x, 0f, TrackPlayer.STRIKE_LINE_POS + 0.3f);
            if (_highways != null && _highways.TryWorldToScreen(camera, world, out var screen))
            {
                return screen;
            }
            return camera.WorldToScreenPoint(world);
        }
#endif

        /// <summary>
        /// The touch area: a full-screen invisible UI element behind the overlay's buttons
        /// (so the pause button and the PADS pill still take their own taps). Touches come
        /// through the UI event system, one pointer per finger.
        /// </summary>
        public void SetSurface(RectTransform parent)
        {
            var go = new GameObject("Tap Surface", typeof(RectTransform));
            var rect = (RectTransform) go.transform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<UnityEngine.UI.Image>();
            image.color = Color.clear;
            _surface = go.AddComponent<TapSurface>();
            go.SetActive(false);
        }

        /// <summary>Where each finger on the tap surface is (pointer id to screen position).</summary>
        private sealed class TapSurface : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
            UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IDragHandler,
            UnityEngine.EventSystems.IBeginDragHandler
        {
            private readonly Dictionary<int, Vector2> _pointers = new();
            private readonly List<(int, Vector2)> _snapshot = new();

            public List<(int, Vector2)> Pointers
            {
                get
                {
                    _snapshot.Clear();
                    foreach (var pair in _pointers)
                    {
                        _snapshot.Add((pair.Key, pair.Value));
                    }
                    foreach (var pair in Injected)
                    {
                        _snapshot.Add((pair.Key, pair.Value));
                    }
                    return _snapshot;
                }
            }

            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => _pointers[e.pointerId] = e.position;
            public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) => _pointers[e.pointerId] = e.position;
            public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => _pointers[e.pointerId] = e.position;
            public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => _pointers.Remove(e.pointerId);
            private void OnDisable() => _pointers.Clear();
        }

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
            _surface.gameObject.SetActive(true);
#if UNITY_EDITOR
            if (TestBotOn)
            {
                DriveTestBot(next, untilNext, engine.NoteIndex);
            }
#endif
            foreach (var (id, position) in _surface.Pointers)
            {
                _seenTouches.Add(id);

                if (!_touchLanes.TryGetValue(id, out int lane))
                {
                    lane = LaneAt(position);
                    _touchLanes[id] = lane;
                    YARG.Core.Logging.YargLogger.LogInfo($"[Touch] down at {position} -> lane {lane}");
                    if (lane < 0)
                    {
                        OnTouchOffHighway(engine);
                    }
                    else
                    {
                        newLaneTouch = true;
                        YARG.Helpers.Haptics.Play();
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

#if UNITY_EDITOR
            ShowTouchMarkers();
#endif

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
            // A new finger on a lane (even one already held, a quick re-tap) also counts.
            bool fingersChanged = heldMask != _lastHeld || newLaneTouch;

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
                    _openNote = next;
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

            // A held open sustain: any finger resting on the lanes keeps it going (the engine
            // drops an open sustain as soon as a fret is pressed), until it ends or the next
            // note comes into reach.
            if (_openNote != null)
            {
                bool sustaining = _openNote.WasHit && _openNote.IsSustain &&
                    _gameManager.InputTime < _openNote.TimeEnd && heldMask != 0;
                bool nextComing = next != null && next != _openNote && need != 0 && untilNext <= RETAP_LEAD;
                if (sustaining && !nextComing)
                {
                    output = 0;
                }
                else if (!_openPulse)
                {
                    _openNote = null;
                }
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
                _reportedSearch = false;
            }
            if (_gameManager == null || !_gameManager.IsSongStarted)
            {
                return false;
            }
            if (_player == null)
            {
                var players = FindObjectsByType<FiveFretGuitarPlayer>(FindObjectsSortMode.None);
                _player = players.FirstOrDefault(p => IsTouchPlayer(p.Player));
                if (!_reportedSearch)
                {
                    _reportedSearch = true;
                    YARG.Core.Logging.YargLogger.LogInfo(_player != null
                        ? $"[Touch] Tap mode for {_player.Player.Profile.Name}"
                        : "[Touch] No touch-only guitar player: " + string.Join("; ", players.Select(p =>
                            $"{p.Player.Profile.Name} bot={p.Player.Profile.IsBot} controllers=" +
                            string.Join(",", p.Player.DeviceInfo.Controllers.Select(d => $"{d.displayName}(native={d.native})")))));
                }
            }
            return _player != null;
        }

        private static int FretMask(GuitarNote note)
        {
            // NoteMask: bits 0-4 are green to orange, bit 6 is open.
            int mask = 0;
            foreach (var n in note.AllNotes)
            {
                mask |= n.NoteMask;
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
            if (_surface != null)
            {
                _surface.gameObject.SetActive(false);
            }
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
                YARG.Helpers.Haptics.Play(YARG.Helpers.Haptics.Kind.Strong);
            }
            else
            {
                YARG.Helpers.Haptics.Play();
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

            if (_highways == null)
            {
                _highways = FindAnyObjectByType<YARG.Gameplay.Visuals.HighwayCameraRendering>();
            }
            Vector2 Project(float x, float z)
            {
                var world = origin + new Vector3(x, 0f, z);
                return _highways != null && _highways.TryWorldToScreen(camera, world, out var screen)
                    ? screen
                    : (Vector2) camera.WorldToScreenPoint(world);
            }
            var strikeLeft = Project(-halfWidth, strikeZ);
            var strikeRight = Project(halfWidth, strikeZ);
            var topLeft = Project(-halfWidth, topZ);
            var topRight = Project(halfWidth, topZ);

            if (LogGeometry)
            {
                LogGeometry = false;
                YARG.Core.Logging.YargLogger.LogInfo($"[Touch] highway strike {strikeLeft}..{strikeRight} top {topLeft}..{topRight} " +
                    $"screen {Screen.width}x{Screen.height} cam {camera.pixelRect} target {(camera.targetTexture ? camera.targetTexture.width + "x" + camera.targetTexture.height : "screen")}");
            }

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
