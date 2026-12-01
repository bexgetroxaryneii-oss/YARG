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
        private const float LANE_TOP = 1f;
        /// <summary>Portrait: the whole highway too (only above it is star power).</summary>
        private const float LANE_TOP_PORTRAIT = 1f;

        private readonly VirtualButton[] _frets = new VirtualButton[5];
        private VirtualButton _starPower;
        private readonly Dictionary<int, int> _touchLanes = new(); // touch id -> lane (-1 = off the highway)
        private readonly HashSet<int> _seenTouches = new();
        private int _lastHeld;
        private int _lastOutput;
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

        // ---- Touch markers: a soft glow under each finger, in its lane's colour ----

        private static readonly Color[] LANE_COLORS =
        {
            new(0.3f, 1f, 0.4f), new(1f, 0.35f, 0.35f), new(1f, 0.92f, 0.3f),
            new(0.35f, 0.65f, 1f), new(1f, 0.65f, 0.25f),
        };
        private const float MARKER_SIZE = 150f;
        private const float MARKER_ALPHA = 0.32f;
        private const float MARKER_FADE = 0.22f;

        private sealed class Marker
        {
            public UnityEngine.UI.Image Image;
            public float Born;
            public float Released = -1f;
            public Color Color;
            /// <summary>When a star power swipe made this marker gold (-1: never).</summary>
            public float Gold = -1f;
        }

        private readonly Dictionary<int, Marker> _markers = new();
        private readonly List<int> _finished = new();
        private static Sprite _glow;

        /// <summary>A soft round glow: bright in the middle, fading out to the edge.</summary>
        private static Sprite Glow
        {
            get
            {
                if (_glow != null)
                {
                    return _glow;
                }
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a); // Smooth falloff.
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte) (a * 255));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                _glow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _glow;
            }
        }

        private void UpdateMarkers()
        {
            bool show = SettingsManager.Settings.TouchMarkers.Value;
            var parent = _surface.transform.parent as RectTransform;
            float now = Time.unscaledTime;

            // Fingers down: create or move their markers.
            foreach (var gone in _goldAt.Where(p => now - p.Value > GOLD_TIME + 1f).Select(p => p.Key).ToList())
            {
                _goldAt.Remove(gone);
            }
            {
                foreach (var (id, position) in _surface.Pointers)
                {
                    // Markers only when the setting is on, but a star power swipe always glows.
                    if (!show && !_goldAt.ContainsKey(id))
                    {
                        continue;
                    }
                    if (!_markers.TryGetValue(id, out var marker) || marker.Released >= 0f)
                    {
                        if (marker != null)
                        {
                            Destroy(marker.Image.gameObject);
                        }
                        var go = new GameObject("Touch Marker", typeof(RectTransform));
                        var image = go.AddComponent<UnityEngine.UI.Image>();
                        image.sprite = Glow;
                        image.raycastTarget = false;
                        image.rectTransform.SetParent(parent, false);
                        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        marker = new Marker { Image = image, Born = now };
                        _markers[id] = marker;
                    }

                    int lane = _touchLanes.TryGetValue(id, out int l) ? l : -1;
                    marker.Color = lane >= 0 ? LANE_COLORS[lane] : Color.white;
                    if (_goldAt.TryGetValue(id, out float goldAt))
                    {
                        marker.Gold = goldAt;
                    }
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, position, null, out var local);
                    marker.Image.rectTransform.anchoredPosition = local;
                }
            }

            // Markers of lifted fingers fade out.
            _finished.Clear();
            foreach (var (id, marker) in _markers)
            {
                bool down = false;
                {
                    foreach (var (pid, _) in _surface.Pointers)
                    {
                        if (pid == id)
                        {
                            down = true;
                            break;
                        }
                    }
                }
                if (!down && marker.Released < 0f)
                {
                    marker.Released = now;
                }

                float pop = Mathf.Clamp01((now - marker.Born) / 0.08f);
                float alpha = MARKER_ALPHA;
                float scale = Mathf.Lerp(0.7f, 1f, pop);
                if (marker.Released >= 0f)
                {
                    float t = Mathf.Clamp01((now - marker.Released) / MARKER_FADE);
                    alpha *= 1f - t;
                    scale *= 1f + 0.35f * t;
                    if (t >= 1f)
                    {
                        _finished.Add(id);
                    }
                }

                var color = marker.Color;
                if (marker.Gold >= 0f)
                {
                    // Star power swipe: a big gold flare that settles back to the normal colour.
                    float gold = Mathf.Clamp01(1f - (now - marker.Gold) / GOLD_TIME);
                    color = Color.Lerp(color, GOLD, gold);
                    alpha = Mathf.Lerp(alpha, 0.85f * (marker.Released >= 0f ? alpha / MARKER_ALPHA : 1f), gold);
                    scale *= 1f + 0.9f * gold;
                }
                marker.Image.color = new Color(color.r, color.g, color.b, alpha);
                marker.Image.rectTransform.sizeDelta = Vector2.one * MARKER_SIZE * scale;
                marker.Image.transform.SetAsLastSibling();
            }
            foreach (int id in _finished)
            {
                Destroy(_markers[id].Image.gameObject);
                _markers.Remove(id);
            }
        }

        /// <summary>Editor preview: log the projected highway once.</summary>
        public static bool LogGeometry;

#if UNITY_EDITOR
        // ---- Touch test bot (editor preview) ----
        // Plays like a person with forgiving taps: one fresh tap per note, on the note's lowest
        // lane (or the middle for open notes), the finger left down until the next tap.

        public static bool TestBotOn;
        public static bool TestBotSweep;
        public static bool TestBotSloppy;
        public static bool TestBotChords;
        /// <summary>0 = off, 1 = hold green, 2 = hold all five lanes.</summary>
        public static int TestBotHold;
        public static bool TestBotHuman;
        public static bool TestBotSwipe;
        public static bool TestBotLazy;
        private bool _botSkipped;
        public static int BotSwipes;
        private int _botSwipeFrames;
        private GuitarNote _botSwipedNote;
        private readonly Dictionary<int, int> _humanFingers = new();
        private int _botNextId = 9000;
        private readonly Dictionary<int, int> _botHeldIds = new();
        private int _botTapId = -1;
        private double _botPrevTime = double.MinValue;
        private uint _botPrevTick;
        private int _botMask = -1;
        public static int SustainDrops;
        private int _botLane = -1;
        public static string TestBotStatus = "not running";
        private int _botNoteIndex = -1;

        private void DriveTestBot(GuitarNote next, double untilNext, int noteIndex)
        {
            // Human-ish timing: each note is tapped somewhere from 100 ms early to 70 ms late.
            double LEAD = 0.015;
            if (TestBotSloppy && next != null)
            {
                // A person's taps stay in order: the timing error is at most ~40% of the gap to
                // the neighbouring notes (and never more than 100 ms early / 70 ms late).
                var notesNow = _player.NoteTrack.Notes;
                double gapBefore = noteIndex > 0 ? next.Time - notesNow[noteIndex - 1].Time : 1.0;
                double gapAfter = noteIndex + 1 < notesNow.Count ? notesNow[noteIndex + 1].Time - next.Time : 1.0;
                double r = (noteIndex * 2654435761u % 1000u) / 1000.0;
                LEAD = r < 0.6
                    ? System.Math.Min(0.10, 0.4 * gapBefore) * (r / 0.6)            // early
                    : -System.Math.Min(0.07, 0.4 * gapAfter) * ((r - 0.6) / 0.4);  // late
            }
            if (next == null)
            {
                Injected.Clear();
                return;
            }

            if (noteIndex != _botNoteIndex && untilNext <= LEAD)
            {
                _botNoteIndex = noteIndex;
                int need = FretMask(next);
                int lane = need == 0 ? 2 : 0;
                while (need != 0 && (need & (1 << lane)) == 0)
                {
                    lane++;
                }
                if (TestBotHuman)
                {
                    // Like a person: a finger stays down while the next note still uses its lane,
                    // fingers come up from lanes it doesn't, new lanes get new fingers; when no
                    // new finger goes down (same lanes again) one is lifted and tapped again,
                    // unless the run is fast enough to play itself.
                    foreach (var f in _humanFingers.Where(p => !Injected.ContainsKey(p.Value)).Select(p => p.Key).ToList())
                    {
                        _humanFingers.Remove(f);
                    }
                    uint resolution = _gameManager.Chart?.Resolution ?? 480;
                    bool fast = next.Time - _botPrevTime <= AUTO_STRUM_GAP &&
                        next.Tick - _botPrevTick <= resolution * AUTO_STRUM_MAX_BEATS;
                    foreach (var f in _humanFingers.Keys.ToList())
                    {
                        if ((need & (1 << f)) == 0)
                        {
                            Injected.Remove(_humanFingers[f]);
                            _humanFingers.Remove(f);
                        }
                    }
                    bool added = false;
                    for (int f = 0; f < _frets.Length; f++)
                    {
                        if ((need & (1 << f)) != 0 && !_humanFingers.ContainsKey(f))
                        {
                            _humanFingers[f] = _botNextId++;
                            Injected[_humanFingers[f]] = LaneCenter(f);
                            added = true;
                        }
                    }
                    // Lazy: lets a long note held into the same lanes play the next one by itself,
                    // tapping only every other note of such a run.
                    var before = noteIndex > 0 ? _player.NoteTrack.Notes[noteIndex - 1] : null;
                    bool chained = before != null && before.IsSustain && before.TimeEnd >= next.Time - 0.12 &&
                        FretMask(before) == need;
                    // (Skips exactly when the rule allows it: the note before was tapped.)
                    bool skip = TestBotLazy && chained && _lastHitIndex == noteIndex - 1 && !_lastHitWasAuto;
                    if (!added && !fast && !skip && _humanFingers.Count > 0)
                    {
                        int f = _humanFingers.Keys.Min();
                        Injected.Remove(_humanFingers[f]);
                        _humanFingers[f] = _botNextId++;
                        Injected[_humanFingers[f]] = LaneCenter(f);
                    }
                    _botPrevTime = next.Time;
                    _botPrevTick = next.Tick;
                }
                else if (TestBotHold != 0)
                {
                    // Fingers rest on the held lanes (all five, or just green) and stay down.
                    // A note starting a run, or one off the held lanes, gets a fresh tap.
                    int holdMask = TestBotHold == 2 ? 0b11111 : 0b00001;
                    foreach (var f in _botHeldIds.Where(p => !Injected.ContainsKey(p.Value)).Select(p => p.Key).ToList())
                    {
                        _botHeldIds.Remove(f);
                    }
                    for (int f = 0; f < _frets.Length; f++)
                    {
                        if ((holdMask & (1 << f)) != 0 && !_botHeldIds.ContainsKey(f))
                        {
                            _botHeldIds[f] = 7000 + f;
                            Injected[7000 + f] = LaneCenter(f);
                        }
                    }
                    uint resolution = _gameManager.Chart?.Resolution ?? 480;
                    bool runStart = next.Time - _botPrevTime > AUTO_STRUM_GAP ||
                        next.Tick - _botPrevTick > resolution * AUTO_STRUM_MAX_BEATS;
                    bool offHeld = (need & ~holdMask) != 0;
                    if (runStart || offHeld)
                    {
                        int tapLane = lane;
                        if (offHeld)
                        {
                            tapLane = 0;
                            while ((need & ~holdMask & (1 << tapLane)) == 0)
                            {
                                tapLane++;
                            }
                        }
                        if (_botHeldIds.TryGetValue(tapLane, out int oldId))
                        {
                            // Lift the resting finger and put it down again.
                            Injected.Remove(oldId);
                            int newId = 7100 + noteIndex % 800;
                            _botHeldIds[tapLane] = newId;
                            Injected[newId] = LaneCenter(tapLane);
                        }
                        else
                        {
                            Injected.Remove(_botTapId);
                            _botTapId = 8000 + noteIndex % 800;
                            Injected[_botTapId] = LaneCenter(tapLane);
                        }
                    }
                    _botPrevTime = next.Time;
                    _botPrevTick = next.Tick;
                }
                else if (TestBotChords)
                {
                    // A finger on every fret of the note; a repeated chord is just held (auto
                    // strum), anything else is lifted and tapped fresh.
                    if (!(IsChord(need) && need == _botMask))
                    {
                        Injected.Clear();
                        for (int f = 0; f < _frets.Length; f++)
                        {
                            if ((need & (1 << f)) != 0)
                            {
                                Injected[6000 + (noteIndex % 100) * 10 + f] = LaneCenter(f);
                            }
                        }
                        if (need == 0)
                        {
                            Injected[6999] = LaneCenter(2);
                        }
                    }
                    _botMask = need;
                }
                else if (TestBotSweep)
                {
                    // One finger that never lifts, swept to (near) each note's lane; a repeat
                    // of the same lane goes to the next lane over, like a real sweep.
                    if (lane == _botLane)
                    {
                        lane = lane < _frets.Length - 1 ? lane + 1 : lane - 1;
                    }
                    _botLane = lane;
                    Injected[4999] = LaneCenter(lane);
                }
                else
                {
                    Injected.Clear();
                    Injected[5000 + noteIndex % 1000] = LaneCenter(lane);
                }
            }

            // Swipe test: while holding a long note, slide the fingers up (star power) without
            // lifting them.
            if (TestBotSwipe && TestBotHuman && _humanFingers.Count > 0)
            {
                var notes = _player.NoteTrack.Notes;
                int hitIndex = noteIndex - 1;
                var held = hitIndex >= 0 && hitIndex < notes.Count ? notes[hitIndex] : null;
                if (held != null && held.IsSustain && held.WasHit && _gameManager.InputTime > held.Time + 0.1 &&
                    _gameManager.InputTime < held.TimeEnd - 0.1 && _player.Engine.CanStarPowerActivate &&
                    !_player.Engine.BaseStats.IsStarPowerActive && _botSwipeFrames == 0 && _botSwipedNote != held)
                {
                    _botSwipedNote = held;
                    _botSwipeFrames = 10;
                }
                if (_botSwipeFrames > 0)
                {
                    _botSwipeFrames--;
                    float step = (Screen.dpi > 0f ? Screen.dpi : 400f) * 0.07f;
                    foreach (int fid in _humanFingers.Values)
                    {
                        if (Injected.TryGetValue(fid, out var at))
                        {
                            Injected[fid] = at + new Vector2(0f, step);
                        }
                    }
                    if (_botSwipeFrames == 0)
                    {
                        BotSwipes++;
                    }
                }
            }

            var stats = _player.Engine.BaseStats;
            TestBotStatus = $"hit {stats.NotesHit} of {noteIndex} passed (total {stats.TotalNotes}), combo {stats.Combo}, sustain drops {SustainDrops}, swipes {BotSwipes}, star power {(stats.IsStarPowerActive ? "on" : "off")}";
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
            int newLanes = 0;
            bool slid = false;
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
                    // Above the highway: star power if it can go off, otherwise a tap on the
                    // nearest lane (beside the highway already counts as the nearest lane).
                    if (lane < 0 && !OnTouchOffHighway(engine))
                    {
                        lane = LaneAt(position, anywhere: true);
                    }
                    _touchLanes[id] = lane;
                    _touchDownY[id] = position.y;
                    if (lane >= 0)
                    {
                        newLaneTouch = true;
                        newLanes |= 1 << lane;
                        YARG.Helpers.Haptics.Play();
                    }
                }
                else if (lane >= 0)
                {
                    // Sliding across lanes moves the finger's fret (hammer-ons, pull-offs).
                    // Only sideways movement counts: the lanes are read at the height the finger
                    // went down, so moving up or down the (narrowing) highway, as in a swipe up
                    // for star power, keeps the finger on its lane.
                    var level = new Vector2(position.x, _touchDownY.TryGetValue(id, out float downY) ? downY : position.y);
                    int now = LaneAt(level);
                    // A finger resting on a lane edge wobbles: it has to move a little way into
                    // the next lane before that counts as a sweep.
                    if (now >= 0 && now != lane)
                    {
                        float margin = (Screen.dpi > 0f ? Screen.dpi : 400f) * SWEEP_MARGIN_INCHES;
                        var back = level + new Vector2(now > lane ? -margin : margin, 0f);
                        if (LaneAt(back) != now)
                        {
                            now = lane;
                        }
                    }
                    if (now >= 0)
                    {
                        if (now != lane)
                        {
                            slid = true; // Sweeping into another lane plays like a tap.
                        }
                        lane = now;
                        _touchLanes[id] = lane;
                    }
                }

                if (lane >= 0 && SwipedUp(id, position) && OnTouchOffHighway(engine))
                {
                    // Swipe up: star power. The finger keeps holding its fret (a long note
                    // being held carries on) and glows gold for a moment.
                    _goldAt[id] = Time.unscaledTime;
                }

                if (lane >= 0)
                {
                    heldMask |= 1 << lane;
                }
            }

            UpdateMarkers();

            foreach (int id in _swipeAnchors.Keys.Where(id => !_seenTouches.Contains(id)).ToList())
            {
                _swipeAnchors.Remove(id);
                _swiped.Remove(id);
                _goldAt.Remove(id); // Touch ids are reused; the marker keeps its own flare.
                _touchDownY.Remove(id);
            }
            foreach (int id in _touchLanes.Keys.Where(id => !_seenTouches.Contains(id)).ToList())
            {
                _touchLanes.Remove(id);
            }

            int need = next != null ? FretMask(next) : 0;
            int output = ForgivingOutput(next, need, untilNext, heldMask, newLaneTouch, newLanes, slid, engine.NoteIndex);

            // Open notes are hit by letting go of everything: a fresh tap on the lanes
            // presses for a frame and then lets go for as long as the open note is next.
            if (next != null && need == 0 && untilNext <= OPEN_REACH)
            {
                if (newLaneTouch)
                {
                    _openPulse = true;
                    _openNote = next;
                    _pendingTaps.Clear(); // The tap is used by the open note.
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

        // ---- Forgiving taps (touch players) ----
        // Accuracy is not the point: any tap on the highway plays the next note, whatever its
        // frets (chords included), and holding a finger strums through fast repeats of the
        // note just played.

        /// <summary>How early a tap may come and still play the next note (at once).</summary>
        private const double TAP_REACH = 0.11;
        /// <summary>An earlier tap than TAP_REACH still counts, on the beat, if the finger stays down.</summary>
        private const double EARLY_HOLD_REACH = 0.4;
        /// <summary>How long a tap may wait to be used (the let-go frame).</summary>
        private const float TAP_HOLD_OVER = 0.08f;
        /// <summary>Holding plays repeats of the last note when they follow within this gap.</summary>
        private const double AUTO_STRUM_GAP = 0.42;

        /// <summary>Taps waiting for a note, oldest first (fast runs can have several).</summary>
        private readonly Queue<float> _pendingTaps = new();
        private int _lastHitMask;
        private double _lastHitTime = double.MinValue;
        private int _lastHitIndex = -1;
        private uint _lastHitTick;
        /// <summary>When the last hit note ends (its long note), and whether it played by itself.</summary>
        private double _lastHitEnd = double.MinValue;
        private bool _lastHitWasAuto;
        /// <summary>A long note held to within this of the next note chains into it.</summary>
        private const double SUSTAIN_CHAIN_GAP = 0.12;
        private float _lastTapTime = float.MinValue;
        /// <summary>The lanes of the fingers that made the last tap.</summary>
        private int _lastTapLanes;
        /// <summary>The note an early tap was meant for (it plays on the beat if still held).</summary>
        private double _earlyTapNote = double.NaN;
        /// <summary>Touches this close together count as one tap.</summary>
        private const float TAP_MERGE = 0.05f;
        /// <summary>How far into a new lane a sliding finger must go to count (about 2 mm).</summary>
        private const float SWEEP_MARGIN_INCHES = 0.08f;

        private void ResetTaps()
        {
            _pendingTaps.Clear();
            _lastHitMask = 0;
            _lastHitTime = double.MinValue;
            _lastHitIndex = -1;
            _lastHitTick = 0;
            _lastHitEnd = double.MinValue;
            _lastHitWasAuto = false;
            _lastTapTime = float.MinValue;
            _earlyTapNote = double.NaN;
            _openPulse = false;
            _openNote = null;
        }

        private int ForgivingOutput(GuitarNote next, int need, double untilNext, int held, bool newTap, int newLanes, bool slid,
            int noteIndex)
        {
            float now = Time.unscaledTime;
            if (noteIndex < _lastHitIndex)
            {
                ResetTaps(); // Restarted or rewound.
            }
            // A note the game counted without a press from here (a held tap the engine took by
            // itself): remember it as the last hit, played by itself.
            int previous = noteIndex - 1;
            var trackNotes = _player.NoteTrack.Notes;
            if (previous > _lastHitIndex && previous < trackNotes.Count && trackNotes[previous].WasHit)
            {
                var played = trackNotes[previous];
                _lastHitIndex = previous;
                _lastHitMask = FretMask(played);
                _lastHitTime = played.Time;
                _lastHitTick = played.Tick;
                _lastHitEnd = played.IsSustain ? played.TimeEnd : played.Time;
                _lastHitWasAuto = true;
            }

            // A tap (or a sweep into another lane) plays the next note right then, if that note
            // is close enough; a tap long before any note does nothing. Nothing is saved up to
            // play later, so notes only sound when a finger moves.
            // Fingers landing together on a chord are one tap: a finger coming down just after a
            // tap, on a lane of the chord just played (or while that tap still waits), joins it.
            // On another lane it is the next note's tap (fast runs have notes ~70 ms apart).
            // A lane that the last tap's fingers were already on is a re-tap (a fast repeat), not
            // another finger of the same chord.
            bool joinsChord = now - _lastTapTime <= TAP_MERGE && (newLanes & _lastTapLanes) == 0 &&
                (_pendingTaps.Count > 0 || (newLanes & ~_lastHitMask) == 0);
            bool tap = (newTap && !joinsChord) || (slid && !newTap);
            if (newTap)
            {
                _lastTapLanes = joinsChord ? _lastTapLanes | newLanes : newLanes;
            }
            if (tap)
            {
                _lastTapTime = now;
                if (next != null && untilNext <= TAP_REACH && _pendingTaps.Count == 0)
                {
                    _pendingTaps.Enqueue(now);
                }
                else if (next != null && untilNext > TAP_REACH && untilNext <= EARLY_HOLD_REACH)
                {
                    // Too early to play now; if the fingers stay on the note's lanes it plays on
                    // the beat (hold yellow, put blue down a bit early for the yellow-blue).
                    _earlyTapNote = next.Time;
                }
            }
            // A tap waits at most a couple of frames (for the let-go frame below).
            while (_pendingTaps.Count > 0 && now - _pendingTaps.Peek() > TAP_HOLD_OVER)
            {
                _pendingTaps.Dequeue();
            }

            // Open notes have their own handling (letting go of everything).
            if (next == null || need == 0)
            {
                // Something has to be down for the let-go to count: yellow if nothing was hit yet.
                return held != 0 ? (_lastHitMask != 0 ? _lastHitMask : 1 << 2) : 0;
            }

            bool tapWaiting = _pendingTaps.Count > 0;
            // Hold to strum: in a fast run (a note within AUTO_STRUM_GAP of the last hit), a note
            // whose lanes all have a finger resting on them plays by itself on the beat, never
            // early. Hold green and red and a green-red trill plays itself; hold green, tap red,
            // and every other note is the held one. A run starts with a real tap.
            bool covered = (need & ~held) == 0;
            bool earlyTapHeld = held != 0 && covered && untilNext <= 0.0 &&
                System.Math.Abs(next.Time - _earlyTapNote) < 1e-6;
            // Repeated long notes: when the last note (tapped, not played by itself) was a long
            // one held right up to this one, on the same lanes, this one plays itself on the beat.
            // Tap one, hold into the next: every other note of a run of repeated long chords.
            bool sustainChain = held != 0 && covered && untilNext <= 0.0 && need == _lastHitMask &&
                !_lastHitWasAuto && next.Time > _lastHitTime && _lastHitEnd >= next.Time - SUSTAIN_CHAIN_GAP;
            bool autoStrum = earlyTapHeld || sustainChain || held != 0 && covered && untilNext <= 0.0 && IsFastRun(next);

            if (noteIndex != _lastHitIndex && (tapWaiting || autoStrum))
            {
                if (_lastOutput == need)
                {
                    // The same frets are already down: let go for a frame so the press counts.
                    return 0;
                }
                _lastHitWasAuto = !tapWaiting;
                if (tapWaiting)
                {
                    _pendingTaps.Dequeue();
                }
                _lastHitEnd = next.IsSustain ? next.TimeEnd : next.Time;
                _lastHitMask = need;
                _lastHitTime = next.Time;
                _lastHitTick = next.Tick;
                _lastHitIndex = noteIndex;
                return need;
            }

            // Between notes, a held finger keeps the last note's frets down (sustains).
            return held != 0 ? _lastHitMask : 0;
        }

        private static bool IsChord(int mask) => (mask & (mask - 1)) != 0;

        /// <summary>Hold to strum in runs of 8th notes or faster; quarter notes and slower are tapped.</summary>
        private const double AUTO_STRUM_MAX_BEATS = 0.55; // 8th notes (0.5 beat) and faster play themselves; quarter notes are tapped

        /// <summary>
        /// Whether the next note follows the last hit one closely enough to play itself under
        /// resting fingers: an 8th note apart or closer, and under AUTO_STRUM_GAP.
        /// </summary>
        private bool IsFastRun(GuitarNote next)
        {
            if (next.Time <= _lastHitTime || next.Time - _lastHitTime > AUTO_STRUM_GAP || next.Tick <= _lastHitTick)
            {
                return false;
            }
            uint resolution = _gameManager.Chart?.Resolution ?? 480;
            return next.Tick - _lastHitTick <= resolution * AUTO_STRUM_MAX_BEATS;
        }

        private float _nextSearch;

        private bool FindPlayer()
        {
            if (!Enabled)
            {
                return false;
            }
            if (_gameManager == null)
            {
                // Searching the scene is slow: not every frame in the menus.
                if (Time.unscaledTime < _nextSearch)
                {
                    return false;
                }
                _nextSearch = Time.unscaledTime + 0.5f;
                _gameManager = FindAnyObjectByType<GameManager>();
                _player = null;
                _reportedSearch = false;
                ResetTaps();
            }
            if (_gameManager == null || !_gameManager.IsSongStarted)
            {
                return false;
            }
            if (_player == null)
            {
                if (Time.unscaledTime < _nextSearch)
                {
                    return false;
                }
                _nextSearch = Time.unscaledTime + 0.5f;
                ResetTaps();
                var players = FindObjectsByType<FiveFretGuitarPlayer>(FindObjectsSortMode.None);
                _player = players.FirstOrDefault(p => IsTouchPlayer(p.Player));
#if UNITY_EDITOR
                if (_player != null)
                {
                    // Preview: report sustains that end early (dropped while they should hold).
                    _player.Engine.OnNoteMissed += (index, note) =>
                    {
                        YARG.Core.Logging.YargLogger.LogInfo(
                            $"[Touch] missed: #{index} note {note.Time:F3} mask {FretMask(note)} input {_gameManager.InputTime:F3}, " +
                            $"output {_lastOutput} held {_lastHeld} lastHit {_lastHitMask}@{_lastHitTime:F3} #{_lastHitIndex}");
                    };
                    _player.Engine.OnSustainEnd += (note, time, finished) =>
                    {
                        if (time < note.TimeEnd - 0.05)
                        {
                            SustainDrops++;
                            YARG.Core.Logging.YargLogger.LogInfo(
                                $"[Touch] sustain dropped: note {note.Time:F3}-{note.TimeEnd:F3} mask {FretMask(note)} at {time:F3}, " +
                                $"output {_lastOutput} held {_lastHeld} lastHit {_lastHitMask}@{_lastHitTime:F3}");
                        }
                    };
                }
#endif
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
            _pendingTaps.Clear();
            foreach (var marker in _markers.Values)
            {
                if (marker.Image != null)
                {
                    Destroy(marker.Image.gameObject);
                }
            }
            _markers.Clear();
        }

        // ---- Star power ----

        /// <summary>How far up a finger must flick to set off star power (about 1 cm).</summary>
        private const float SWIPE_INCHES = 0.4f;
        /// <summary>...within this long.</summary>
        private const float SWIPE_TIME = 0.3f;
        /// <summary>How long a star power swipe's finger glows gold.</summary>
        private const float GOLD_TIME = 0.6f;
        private static readonly Color GOLD = new(1f, 0.78f, 0.2f);

        private readonly Dictionary<int, (Vector2 Position, float Time)> _swipeAnchors = new();
        private readonly HashSet<int> _swiped = new();
        private readonly Dictionary<int, float> _goldAt = new();
        /// <summary>Screen height each finger went down at (lanes are read there when sliding).</summary>
        private readonly Dictionary<int, float> _touchDownY = new();

        /// <summary>A quick, mostly upward flick of a finger (each finger counts once).</summary>
        private bool SwipedUp(int id, Vector2 position)
        {
            float now = Time.unscaledTime;
            if (_swiped.Contains(id))
            {
                return false;
            }
            if (!_swipeAnchors.TryGetValue(id, out var anchor) || now - anchor.Time > SWIPE_TIME)
            {
                _swipeAnchors[id] = (position, now);
                return false;
            }
            var moved = position - anchor.Position;
            float distance = (Screen.dpi > 0f ? Screen.dpi : 400f) * SWIPE_INCHES;
            if (moved.y > distance && moved.y > 2f * Mathf.Abs(moved.x))
            {
                _swiped.Add(id);
                return true;
            }
            return false;
        }

        /// <summary>A tap above the highway: sets off star power if it can (true).</summary>
        private bool OnTouchOffHighway(YARG.Core.Engine.BaseEngine engine)
        {
            if (engine.CanStarPowerActivate && !engine.BaseStats.IsStarPowerActive)
            {
                _starPowerPulse = 2; // Pressed for a couple of frames.
                YARG.Helpers.Haptics.Play(YARG.Helpers.Haptics.Kind.Strong);
                return true;
            }
            return false;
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
        /// <summary>
        /// The lane under a screen position. Beside the highway counts as the nearest lane
        /// (big thumbs); above it is -1 (star power), unless <paramref name="anywhere"/>.
        /// </summary>
        private int LaneAt(Vector2 position, bool anywhere = false)
        {
            var camera = _player.TrackCamera;
            if (camera == null)
            {
                return -1;
            }

            var origin = _player.transform.position;
            float halfWidth = TrackPlayer.TRACK_WIDTH / 2f;
            float strikeZ = TrackPlayer.STRIKE_LINE_POS;
            float topZ = Mathf.Lerp(strikeZ, _player.ZeroFadePosition, Screen.height > Screen.width ? LANE_TOP_PORTRAIT : LANE_TOP);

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

            if (position.y > topLeft.y && !anywhere)
            {
                return -1; // Above the lanes.
            }

            // Below the strike line the lanes keep the strike line's width (thumb room).
            float t = position.y >= strikeLeft.y
                ? Mathf.InverseLerp(strikeLeft.y, topLeft.y, position.y)
                : 0f;
            float left = Mathf.Lerp(strikeLeft.x, topLeft.x, t);
            float right = Mathf.Lerp(strikeRight.x, topRight.x, t);
            // Beside the highway: the nearest lane (clamped below).
            position.x = Mathf.Clamp(position.x, left, right - 0.5f);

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
