using System;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Engine;
using YARG.Core.IO;
using YARG.Core.Song;
using YARG.Gameplay;
using YARG.Gameplay.HUD;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YARG.Helpers.Extensions;

namespace ClaudeStrife.FestivalSkin
{
internal static class Hud
{
	private sealed class Strike
	{
		public RectTransform Node;

		public CanvasGroup Group;

		public Image OdBloom;

		public Image OdRim;

		public Image OdBack;

		public Image OdFill;

		public Image OdTip;

		public Image Crown;

		public Image Glow;

		public Image Base;

		public Image ArcDim;

		public Image Arc;

		public Image Core;

		public Image CoreOd;

		public Image Sparks;

		public Image Ring;

		public Image RingOd;

		public Label Mult;

		public float SpShown;

		public float RingShown;

		public float MultPop;

		public float OdMix;

		public int LastMult = -1;
	}

	private sealed class Label
	{
		public TextMeshProUGUI Main;

		public TextMeshProUGUI Shadow;

		public float Drop = 0.045f;

		private string _text;

		public RectTransform Rect
		{
			get
			{
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Expected Obj, but got Unknown
				return (RectTransform)((TMP_Text)Main).transform;
			}
		}

		public void Set(string text)
		{
			if (!(text == _text))
			{
				_text = text;
				((TMP_Text)Main).text = text;
				if ((Object)(object)Shadow != (Object)null)
				{
					((TMP_Text)Shadow).text = text;
				}
			}
		}

		/// <summary>iOS port: shrink-to-fit on or off (off restores the fixed size).</summary>
		public void Fit(bool on, float size)
		{
			foreach (var text in new[] { Main, Shadow })
			{
				if ((Object)(object)text == (Object)null || text.enableAutoSizing == on)
				{
					continue;
				}
				text.enableAutoSizing = on;
				text.enableWordWrapping = false;
				text.fontSizeMax = size;
				text.fontSizeMin = size * 0.25f;
				text.fontSize = size;
			}
		}

		public void Move(Vector2 pos, Vector2 size)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Expected Obj, but got Unknown
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00af: Unknown result type (might be due to invalid IL or missing references)
			if (Rect.anchoredPosition != pos)
			{
				Rect.anchoredPosition = pos;
			}
			if (Rect.sizeDelta != size)
			{
				Rect.sizeDelta = size;
			}
			if ((Object)(object)Shadow != (Object)null)
			{
				RectTransform val = (RectTransform)((TMP_Text)Shadow).transform;
				Vector2 val2 = pos + new Vector2(0f, 0f - Mathf.Max(1.5f, ((TMP_Text)Main).fontSize * Drop));
				if (val.anchoredPosition != val2)
				{
					val.anchoredPosition = val2;
				}
				if (val.sizeDelta != size)
				{
					val.sizeDelta = size;
				}
			}
		}

		public void Box(float x, float y, float w, float h)
		{
			//IL_0004: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			Move(new Vector2(x, 0f - y), new Vector2(w, h));
		}

		public void Size(float size)
		{
			if (!(Mathf.Abs(((TMP_Text)Main).fontSize - size) < 0.01f))
			{
				((TMP_Text)Main).fontSize = size;
				if ((Object)(object)Shadow != (Object)null)
				{
					((TMP_Text)Shadow).fontSize = size;
				}
			}
		}

		public void Scale(float k)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			((Transform)Rect).localScale = new Vector3(k, k, 1f);
			if ((Object)(object)Shadow != (Object)null)
			{
				((TMP_Text)Shadow).transform.localScale = new Vector3(k, k, 1f);
			}
		}

		public void Spacing(float s)
		{
			((TMP_Text)Main).characterSpacing = s;
			if ((Object)(object)Shadow != (Object)null)
			{
				((TMP_Text)Shadow).characterSpacing = s;
			}
		}

		public void Colour(Color c)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			if (((Graphic)Main).color != c)
			{
				((Graphic)Main).color = c;
			}
		}

		public void ShadowColour(Color c)
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)Shadow != (Object)null && ((Graphic)Shadow).color != c)
			{
				((Graphic)Shadow).color = c;
			}
		}
	}

	private static GameManager _gm;

	private static HighwayCameraRendering _hcr;

	private static float _nextFind;

	private static float _nextHide;

	private static bool _broken;

	private static GameObject _root;

	private static Canvas _canvas;

	private static CanvasGroup _leftGroup;

	private static CanvasGroup _introGroup;

	private static RectTransform _left;

	private static RectTransform _centre;

	private static RectTransform _gStars;

	private static RectTransform _gOd;

	private static RectTransform _gScore;

	private static RectTransform _gPerf;

	private static int _arranged;

	private static Label _part;

	private static Label _title;

	private static Label _artist;

	private static Label _time;

	private static Label _scoreLabel;

	private static Label _score;

	private static Label _perfLabel;

	private static Label _introArtist;

	private static Label _introTitle;

	private const float LW = 580f;

	private const float LH = 500f;

	private const float LEAN = 0.22f;

	private const int OD_SEGS = 10;

	private const int PERF_SEGS = 24;

	private static RawImage _art;

	private static Image _barFill;

	private static Image _barGlow;

	private static Image _barKnob;

	private static Image _boltEdge;

	private static Image _bolt;

	private static Image _odLeftBloom;

	private static Image _scoreEdge;

	private static Image _backing;

	private static readonly Image[] DiffBar = new Image[4];

	private static readonly Image[] StarBack = new Image[5];

	private static readonly Image[] StarRing = new Image[5];

	private static readonly Image[] StarIcon = new Image[5];

	private static readonly Image[] StarGlow = new Image[5];

	private static readonly float[] StarPop = new float[5];

	private static readonly int[] StarState = new int[5] { -1, -1, -1, -1, -1 };

	private static readonly Image[] OdSeg = new Image[10];

	private static readonly Image[] PerfSeg = new Image[24];

	private static readonly List<Strike> Strikes = new List<Strike>();

	private const float BADGE_FRAME = 3.6923077f;

	private const float PANEL_BORDER = 72f;

	private const float PANEL_MARGIN = 20f;

	private static readonly Color Violet = new Color(0.62f, 0.44f, 1f, 1f);

	private static readonly Color Lavender = new Color(0.82f, 0.76f, 1f, 1f);

	private static readonly Color Cyan = new Color(0.28f, 0.88f, 1f, 1f);

	private static readonly Color Gold = new Color(1f, 0.78f, 0.24f, 1f);

	private static readonly Color Hot = new Color(1f, 0.94f, 0.7f, 1f);

	private static readonly Color Green = new Color(0.22f, 0.92f, 0.44f, 1f);

	private static readonly Color Amber = new Color(1f, 0.8f, 0.2f, 1f);

	private static readonly Color Red = new Color(1f, 0.3f, 0.28f, 1f);

	private static TMP_FontAsset _heavy;

	private static TMP_FontAsset _heavyItalic;

	private static TMP_FontAsset _labelFont;

	private static bool _heavyItalicIsReal;

	private static float _spShown;

	private static float _scoreShown;

	private static float _fracShown;

	private static float _perfShown = 1f;

	private static float _leftScale;

	private static float _leftBottom;

	private static float _vocalReserve = 270f;

	private static float _nextVocal;

	private static int _lastEarned = -1;

	private static int _lastSecond = -1;

	private static SongEntry _lastSong;

	private static bool _songSet;

	private static bool _wasBand;

	private static Task<YARGImage> _artTask;

	private static Texture2D _ownArt;

	private static readonly FieldInfo ComboMeterField = AccessTools.Field(typeof(TrackPlayer), "ComboMeter");

	private static readonly FieldInfo StarpowerBarField = AccessTools.Field(typeof(TrackPlayer), "StarpowerBar");

	private static readonly FieldInfo SunburstField = AccessTools.Field(typeof(TrackPlayer), "SunburstEffects");

	private static readonly FieldInfo[] TrackFields = new FieldInfo[3] { ComboMeterField, StarpowerBarField, SunburstField };

	private static readonly FieldInfo VocalImageField = AccessTools.Field(typeof(TrackViewManager), "_vocalImage");

	private static readonly Vector3[] Corners = new Vector3[4];

	private const float BAND_H = 436f;

	private static readonly Dictionary<Transform, Vector3> Hidden = new Dictionary<Transform, Vector3>();

	private static bool _trackTucked;

	public static void Tick()
	{
		if (_broken)
		{
			return;
		}
		try
		{
			TickInner();
		}
		catch (Exception ex)
		{
			_broken = true;
			Show(on: false);
			ShowYargHud();
			Debug.LogWarning((object)("[Festival Skin] HUD switched off: " + ex));
			try
			{
				Plugin.Log.LogWarning((object)("HUD switched off (YARG's own HUD is back): " + ex));
			}
			catch
			{
			}
		}
	}

	private static void TickInner()
	{
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_080e: Unknown result type (might be due to invalid IL or missing references)
		//IL_081d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0839: Unknown result type (might be due to invalid IL or missing references)
		//IL_0848: Unknown result type (might be due to invalid IL or missing references)
		//IL_0743: Unknown result type (might be due to invalid IL or missing references)
		//IL_074f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0777: Unknown result type (might be due to invalid IL or missing references)
		//IL_0783: Unknown result type (might be due to invalid IL or missing references)
		//IL_0799: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0531: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0901: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_090f: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_09bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d91: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d9d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d8a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0da2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c32: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ddf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0de4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0de8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c2b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cb7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ccd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cc6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ec1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cd2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cdc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ce3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0efa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ef3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d11: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f87: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fab: Unknown result type (might be due to invalid IL or missing references)
		//IL_1054: Unknown result type (might be due to invalid IL or missing references)
		//IL_1059: Unknown result type (might be due to invalid IL or missing references)
		//IL_104d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1046: Unknown result type (might be due to invalid IL or missing references)
		//IL_1096: Unknown result type (might be due to invalid IL or missing references)
		//IL_109b: Unknown result type (might be due to invalid IL or missing references)
		//IL_109f: Unknown result type (might be due to invalid IL or missing references)
		//IL_1179: Unknown result type (might be due to invalid IL or missing references)
		//IL_1185: Unknown result type (might be due to invalid IL or missing references)
		//IL_11b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_11c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_1271: Unknown result type (might be due to invalid IL or missing references)
		//IL_127d: Unknown result type (might be due to invalid IL or missing references)
		if (!Plugin.Enabled.Value || !Plugin.HudOn.Value)
		{
			Show(on: false);
			ShowYargHud();
			return;
		}
		if ((Object)(object)_gm == (Object)null)
		{
			Show(on: false);
			ShowYargHud();
			if (Time.unscaledTime < _nextFind)
			{
				return;
			}
			_nextFind = Time.unscaledTime + 1f;
			_gm = Object.FindAnyObjectByType<GameManager>();
			_hcr = Object.FindAnyObjectByType<HighwayCameraRendering>();
			if ((Object)(object)_gm == (Object)null)
			{
				return;
			}
			_songSet = false;
			_scoreShown = 0f;
			foreach (Strike strike2 in Strikes)
			{
				strike2.LastMult = -1;
				strike2.SpShown = (strike2.RingShown = (strike2.MultPop = (strike2.OdMix = 0f)));
			}
			_lastEarned = -1;
			_lastSecond = -1;
			_perfShown = 1f;
			_leftScale = 0f;
		}
		if ((Object)(object)_hcr == (Object)null && Time.unscaledTime >= _nextFind)
		{
			_nextFind = Time.unscaledTime + 1f;
			_hcr = Object.FindAnyObjectByType<HighwayCameraRendering>();
		}
		IReadOnlyList<BasePlayer> players = _gm.Players;
		if (players == null || players.Count == 0)
		{
			Show(on: false);
			return;
		}
		BasePlayer val = players[0];
		if ((Object)(object)val == (Object)null || val.BaseEngine == null)
		{
			Show(on: false);
			return;
		}
		double songTime;
		double songLength;
		try
		{
			if (_gm.Paused)
			{
				Show(on: false);
				return;
			}
			songTime = _gm.SongTime;
			songLength = _gm.SongLength;
		}
		catch
		{
			Show(on: false);
			return;
		}
		Build();
		Show(on: true);
		float num = Mathf.Min(0.1f, Time.unscaledDeltaTime);
		BaseStats baseStats = val.BaseStats;
		bool isStarPowerActive = baseStats.IsStarPowerActive;
		float num2 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
		BasePlayer obj2 = ((val is TrackPlayer) ? val : null);
		Vector2? val2 = null;
		Vector2? val3 = null;
		Vector2? val4 = null;
		Vector2? val5 = null;
		if ((Object)(object)obj2 != (Object)null && players.Count == 1 && (Object)(object)_hcr != (Object)null)
		{
			val2 = _hcr.GetTrackPositionScreenSpace(val.HighwayIndex, 0f, 0f, (float?)null);
			val3 = _hcr.GetTrackPositionScreenSpace(val.HighwayIndex, 1f, 0f, (float?)null);
			val4 = _hcr.GetTrackPositionScreenSpace(val.HighwayIndex, 0f, 1f, (float?)null);
			val5 = _hcr.GetTrackPositionScreenSpace(val.HighwayIndex, 1f, 1f, (float?)null);
		}
		float num3 = 1f / Mathf.Max(0.01f, _canvas.scaleFactor);
		float num4 = ((val2.HasValue && val3.HasValue) ? (Mathf.Abs(val3.Value.x - val2.Value.x) * num3) : 0f);
		float num5 = ((val2.HasValue && val3.HasValue) ? ((val2.Value.y + val3.Value.y) * 0.5f * num3) : 0f);
		bool flag = num4 >= 60f && num5 >= 0f && num5 <= 1080f;
		bool flag2 = players.Count > 1;
		if (flag2 != _wasBand)
		{
			_wasBand = flag2;
			_songSet = false;
			_leftScale = 0f;
		}
		SongEntry song = _gm.Song;
		if (!_songSet || song != _lastSong)
		{
			_songSet = true;
			_lastSong = song;
			string text;
			SortString val6;
			if (song == null)
			{
				text = "";
			}
			else
			{
				val6 = song.Name;
				text = Clean(val6.Original);
			}
			string text2 = text;
			string text3;
			if (song == null)
			{
				text3 = "";
			}
			else
			{
				val6 = song.Artist;
				text3 = Clean(val6.Original).ToUpperInvariant();
			}
			string text4 = text3;
			_title.Set(text2);
			_artist.Set(text4);
			_introTitle.Set(text2.ToUpperInvariant());
			_highwayShownAt = float.NaN;
			_badgeX = float.NaN;
			_highwaySettled = false;
			_introArtist.Set(text4);
			FitIntroToPortrait();
			int bars = 0;
			if (flag2)
			{
				_part.Set(players.Count.ToString(CultureInfo.InvariantCulture) + " PLAYERS");
			}
			else
			{
				string text5 = DifficultyName(val, out bars);
				_part.Set((text5.Length > 0) ? (PartName(val) + "  /  " + text5) : PartName(val));
			}
			for (int i = 0; i < 4; i++)
			{
				((Graphic)DiffBar[i]).color = (Color)(flag2 ? Color.clear : ((i < bars) ? new Color(Lavender.r, Lavender.g, Lavender.b, 0.95f) : new Color(0.45f, 0.4f, 0.85f, 0.28f)));
			}
			ApplyFonts();
			StartArt(song);
		}
		PollArt();
		float num6 = Mathf.Clamp01((float)(3.5 - songTime));
		// iOS port: a 1-2 - the song title swings off to the left, then the panel swings in from
		// the left edge into place. No fades.
		// Timed from the moment the highway appears: the title flies off as it swings up, and
		// the panel is in place before it settles.
		float sinceHighway = float.IsNaN(_highwayShownAt) ? -1f : Time.unscaledTime - _highwayShownAt;
		float exit = Mathf.Clamp01(sinceHighway / 0.3f);
		float enter = Mathf.Clamp01((sinceHighway - 0.25f) / 0.35f);
		float settle = 1f + 2.2f * Mathf.Pow(enter - 1f, 3f) + 1.2f * Mathf.Pow(enter - 1f, 2f); // Ease out, small overshoot.
		_introSwing = -1600f * exit * exit * exit;                                              // Ease in: speeds off.
		_introGroup.alpha = exit < 1f ? 1f : 0f;
		_leftGroup.alpha = enter > 0f ? 1f : 0f;
		_panelSwing = (1f - settle) * -1100f;
		Arrange(flag2);
		float num7 = (flag2 ? 436f : 500f);
		float num8 = (flag2 ? 0.56f : 0.64f);
		float num9 = 30f;
		float num10 = 404f;
		if (flag2)
		{
			float num11 = 496.80002f;
			num9 = num11 - num7 * num8 * 0.5f;
			for (int j = 0; j < 2; j++)
			{
				float num12 = LeftRoom(players, num9, num3);
				if (float.IsNaN(num12))
				{
					break;
				}
				num8 = Mathf.Min(0.56f, (num12 - 40f - 24f) / 580f);
				num9 = num11 - num7 * Mathf.Max(num8, 0.2f) * 0.5f;
			}
			if (num8 < 0.38f)
			{
				float num13 = VocalReserve(num3) + 16f;
				float num14 = 500f;
				if ((Object)(object)_hcr != (Object)null)
				{
					for (int k = 0; k < players.Count; k++)
					{
						if (players[k] is TrackPlayer)
						{
							Vector2? trackPositionScreenSpace = _hcr.GetTrackPositionScreenSpace(players[k].HighwayIndex, 0.5f, 1f, (float?)null);
							if (trackPositionScreenSpace.HasValue)
							{
								num14 = Mathf.Min(num14, 1080f - trackPositionScreenSpace.Value.y * num3);
							}
						}
					}
				}
				num8 = Mathf.Clamp((num14 - num13 - 12f) / num7, 0.3f, 0.56f);
				num9 = 1080f - num13 - num7 * num8;
			}
			num10 = Mathf.Min(960f, num9 + num7 * num8 + 70f);
		}
		else if (flag)
		{
			float num15 = Mathf.Min(val2.Value.x, val3.Value.x) * num3;
			if (val4.HasValue && val5.HasValue)
			{
				float num16 = Mathf.Min(val4.Value.x, val5.Value.x) * num3;
				float num17 = (val4.Value.y + val5.Value.y) * 0.5f * num3;
				if (num17 - num5 > 20f)
				{
					num15 += (num16 - num15) * (num9 - num5) / (num17 - num5);
				}
			}
			num8 = Mathf.Clamp((num15 - 40f - 24f) / 580f, 0.4f, 0.64f);
		}
		// iOS port: in portrait the intro title and artist fit the screen's width (long titles
		// shrink instead of running off the side).
		bool introPortrait = Screen.height > Screen.width;
		// (From the screen's shape: the canvas scale is not settled in the intro's first frames.)
		float introWidth = introPortrait ? 1080f * Screen.width / Mathf.Max(1f, Screen.height) - 80f : 0f;
		_introArtist.Fit(introPortrait, 46f);
		_introTitle.Fit(introPortrait, 82f);
		_introArtist.Move(new Vector2(40f + _introSwing, num10), new Vector2(introPortrait ? introWidth : 1400f, 60f));
		_introTitle.Move(new Vector2(38f + _introSwing, num10 - 58f), new Vector2(introPortrait ? introWidth : 1700f, 100f));
		if (_leftScale <= 0f)
		{
			_leftScale = num8;
			_leftBottom = num9;
		}
		else
		{
			_leftScale = Mathf.Lerp(_leftScale, num8, Ease(5f, num));
			_leftBottom = Mathf.Lerp(_leftBottom, num9, Ease(5f, num));
		}
		Vector3 val7 = new Vector3(_leftScale, _leftScale, 1f);
		if (((Transform)_left).localScale != val7)
		{
			((Transform)_left).localScale = val7;
		}
		Vector2 val8 = new Vector2(40f, _leftBottom + num7 * _leftScale);
		if (!float.IsNaN(_footLeft))
		{
			// iOS port: centred between the screen's left edge and the highway, in the lower half.
			float room = _footLeft * num3;
			float panelWidth = 620f;
			float panelHeight = num7;
			float scale = Mathf.Max(0.3f, Mathf.Min(room * 0.9f / panelWidth, (1080f * 0.5f - 50f) / Mathf.Max(1f, panelHeight)));
			val7 = new Vector3(scale, scale, 1f);
			((Transform)_left).localScale = val7;
			float safeLeft = Screen.safeArea.xMin * num3;
			val8 = new Vector2(safeLeft + Mathf.Max(20f, (room - safeLeft - panelWidth * scale) / 2f) + _panelSwing, 30f + panelHeight * scale);
		}
		if (Screen.height > Screen.width)
		{
			// iOS port, portrait: the panel (song card, stars, Overdrive, score) sits at the top
			// left under the status line, the pause button beside it on the right.
			float canvasWidth = Screen.width * num3;
			float top = (Screen.safeArea.yMax) * num3 - PORTRAIT_TOP_GAP;
			// Room for the bigger portrait lyric bar when it could not all grow upward.
			top -= YARG.Gameplay.HUD.LyricBar.PortraitPush * num3;
			float safeLeft = Screen.safeArea.xMin * num3;
			float scale = Mathf.Clamp((canvasWidth - safeLeft - PORTRAIT_SIDE * 2f) * PORTRAIT_PANEL_SHARE / 620f, 0.3f, 1.2f);
			val7 = new Vector3(scale, scale, 1f);
			((Transform)_left).localScale = val7;
			val8 = new Vector2(safeLeft + PORTRAIT_SIDE + _panelSwing, top);
			// The free space right of the song card (for the logo).
			PortraitCardRight = safeLeft + PORTRAIT_SIDE + 620f * scale;
			PortraitCardCentreY = top - num7 * scale * 0.54f; // Beside the stars and Overdrive bar.
			PortraitCanvasWidth = canvasWidth;
		}
		if (_left.anchoredPosition != val8)
		{
			_left.anchoredPosition = val8;
		}
		float num18 = ((songLength > 1.0) ? Mathf.Clamp01((float)(songTime / songLength)) : 0f);
		_fracShown = ((Mathf.Abs(num18 - _fracShown) > 0.05f) ? num18 : Mathf.Lerp(_fracShown, num18, Ease(20f, num)));
		float num19 = Mathf.Max(8f, 430f * _fracShown);
		Size((Graphic)(object)_barFill, num19, 8f);
		Size((Graphic)(object)_barGlow, num19 + 28f, 36f);
		((Graphic)_barKnob).rectTransform.anchoredPosition = new Vector2(16f + num19, -134f);
		int num20 = (int)Math.Max(0.0, Math.Min(songTime, songLength));
		if (num20 != _lastSecond)
		{
			_lastSecond = num20;
			_time.Set(Clock(num20) + " / " + Clock((int)Math.Max(0.0, songLength)));
		}
		EngineManager engineManager = _gm.EngineManager;
		float num21 = Mathf.Max(0f, (flag2 && engineManager != null) ? engineManager.Stars : val.Stars);
		int num22 = Mathf.Min(5, Mathf.FloorToInt(num21));
		float num23 = num21 - Mathf.Floor(num21);
		float num24;
		if (num21 >= 6f)
		{
			num24 = 5f;
		}
		else
		{
			num24 = ((num21 >= 5f) ? ((num21 - 5f) * 5f) : 0f);
		}
		int num25 = Mathf.Min(5, Mathf.FloorToInt(num24));
		int num26 = num22 * 10 + num25;
		if (num26 != _lastEarned)
		{
			if (_lastEarned >= 0 && num26 > _lastEarned)
			{
				if (num25 > 0 && num25 > _lastEarned % 10)
				{
					StarPop[num25 - 1] = 1f;
				}
				else if (num22 >= 1)
				{
					StarPop[num22 - 1] = 1f;
				}
			}
			_lastEarned = num26;
		}
		for (int l = 0; l < 5; l++)
		{
			StarPop[l] = Mathf.Max(0f, StarPop[l] - num * 2.6f);
			float num27 = 1f + 0.35f * StarPop[l] * StarPop[l];
			((Transform)((Graphic)StarBack[l]).rectTransform).localScale = new Vector3(num27, num27, 1f);
			int num28;
			if (l < num25)
			{
				num28 = 3;
			}
			else
			{
				num28 = ((l < num22) ? 2 : ((l == num22 && num21 < 5f) ? 1 : 0));
			}
			if (num28 != StarState[l])
			{
				StarState[l] = num28;
				StarBack[l].sprite = Gfx.Get(num28 switch
				{
					2 => "star_on", 
					3 => "star_gold", 
					_ => "star_off", 
				});
				((Graphic)StarIcon[l]).color = (Color)((num28 >= 2) ? Color.white : ((num28 == 1) ? new Color(0.78f, 0.7f, 1f, 0.95f) : new Color(0.5f, 0.42f, 0.92f, 0.5f)));
			}
			bool flag3 = num21 >= 5f && num25 < 5 && l == num25;
			var val9 = StarRing[l];
			float fillAmount;
			if (num28 == 1)
			{
				fillAmount = num23;
			}
			else
			{
				fillAmount = (flag3 ? (num24 - (float)num25) : 0f);
			}
			((Image)val9).fillAmount = fillAmount;
			((Graphic)StarRing[l]).color = (flag3 ? new Color(1f, 0.84f, 0.32f, 1f) : new Color(0.9f, 0.85f, 1f, 1f));
			Color val10 = ((num28 == 3) ? Gold : Violet);
			((Graphic)StarGlow[l]).color = new Color(val10.r, val10.g, val10.b, (num28 >= 2) ? (0.3f + 0.55f * StarPop[l]) : 0f);
		}
		float num29 = Mathf.Clamp01((float)val.BaseEngine.GetStarPowerBarAmount());
		_spShown = Mathf.Lerp(_spShown, num29, Ease(12f, num));
		bool flag4 = !isStarPowerActive && num29 > 0.001f && (Plugin.OverdriveAnytime.Value || num29 >= 0.5f);
		Color val11 = (isStarPowerActive ? Color.Lerp(Gold, Hot, num2) : Gold);
		float num30 = _spShown * 10f;
		for (int m = 0; m < 10; m++)
		{
			float num31 = Mathf.Clamp01(num30 - (float)m);
			((Graphic)OdSeg[m]).color = Color.Lerp(new Color(0.42f, 0.34f, 0.62f, 0.3f), val11, num31);
		}
		float num32 = Mathf.Max(0f, _spShown * 400f);
		Size((Graphic)(object)_odLeftBloom, num32 + 44f, 70f);
		var val12 = _odLeftBloom;
		float num33;
		if (_spShown > 0.01f)
		{
			num33 = (isStarPowerActive ? (0.55f + 0.25f * num2) : 0.4f);
		}
		else
		{
			num33 = 0f;
		}
		((Graphic)val12).color = new Color(1f, 0.66f, 0.12f, num33);
		float num34;
		if (isStarPowerActive)
		{
			num34 = 1f;
		}
		else
		{
			num34 = (flag4 ? (0.62f + 0.38f * num2) : 0.45f);
		}
		((Graphic)_boltEdge).color = new Color(Gold.r, Gold.g, Gold.b, num34);
		((Graphic)_bolt).color = (Color)(isStarPowerActive ? Hot : (flag4 ? Gold : new Color(0.8f, 0.62f, 0.26f, 0.85f)));
		float num35 = ((flag2 && engineManager != null) ? engineManager.Score : val.Score);
		_scoreShown = ((Mathf.Abs(num35 - _scoreShown) < 1f) ? num35 : Mathf.Lerp(_scoreShown, num35, Ease(14f, num)));
		_score.Set(Mathf.RoundToInt(_scoreShown).ToString("N0", CultureInfo.InvariantCulture));
		((Graphic)_scoreEdge).color = (Color)((isStarPowerActive && !flag2) ? new Color(1f, 0.74f, 0.3f, 0.85f + 0.15f * num2) : Violet);
		float num36 = float.NaN;
		if (engineManager != null)
		{
			num36 = engineManager.Happiness;
		}
		if (float.IsNaN(num36) || float.IsInfinity(num36))
		{
			int notesHit = baseStats.NotesHit;
			int notesMissed = baseStats.NotesMissed;
			num36 = ((notesHit + notesMissed > 0) ? ((float)notesHit / (float)(notesHit + notesMissed)) : 1f);
		}
		num36 = Mathf.Clamp01(num36);
		_perfShown = Mathf.Lerp(_perfShown, num36, Ease(6f, num));
		Color val13;
		if (_perfShown >= 0.666f)
		{
			val13 = Green;
		}
		else
		{
			val13 = ((_perfShown >= 0.333f) ? Amber : Red);
		}
		float num37 = _perfShown * 24f;
		for (int n = 0; n < 24; n++)
		{
			float num38 = Mathf.Clamp01(num37 - (float)n);
			((Graphic)PerfSeg[n]).color = Color.Lerp(new Color(0.55f, 0.55f, 0.85f, 0.16f), val13, num38);
		}
		int num39 = 0;
		_badgeX = float.NaN;
		for (int num40 = 0; num40 < players.Count || num40 < Strikes.Count; num40++)
		{
			BasePlayer val14 = ((num40 < players.Count) ? players[num40] : null);
			TrackPlayer val15 = (TrackPlayer)(object)((val14 is TrackPlayer) ? val14 : null);
			Vector2? val16 = null;
			Vector2? val17 = null;
			if ((Object)(object)val15 != (Object)null && val14.BaseEngine != null && (Object)(object)_hcr != (Object)null)
			{
				val16 = _hcr.GetTrackPositionScreenSpace(val14.HighwayIndex, 0f, 0f, (float?)null);
				val17 = _hcr.GetTrackPositionScreenSpace(val14.HighwayIndex, 1f, 0f, (float?)null);
				// iOS port: the highway's real strike line, and the multiplier badge's spot.
				if (IosEdges(val15, out var strikeLeft, out var strikeRight, out _, out float footRight))
				{
					val16 = strikeLeft;
					val17 = strikeRight;
					float canvasWidth = Screen.width * num3;
					float room = canvasWidth - footRight * num3;
					_badgeX = (footRight * num3 + canvasWidth) / 2f;
					_badgeSize = Mathf.Clamp(room * 0.62f, 140f, 0.4f * 1080f);
					_badgeY = Mathf.Min(0.27f * 1080f, 1080f * 0.5f - _badgeSize * 0.55f);
				}
			}
			float num41 = ((val16.HasValue && val17.HasValue) ? (Mathf.Abs(val17.Value.x - val16.Value.x) * num3) : 0f);
			float num42 = ((val16.HasValue && val17.HasValue) ? ((val16.Value.y + val17.Value.y) * 0.5f * num3) : 0f);
			if (num41 < 60f || num42 < 0f || num42 > 1080f)
			{
				if (num40 < Strikes.Count)
				{
					Strikes[num40].Group.alpha = 0f;
				}
				continue;
			}
			while (Strikes.Count <= num40)
			{
				Strikes.Add(BuildStrike(Strikes.Count));
			}
			Strike strike = Strikes[num40];
			strike.Group.alpha = 1f;
			HideYargHud(val15);
			DrawStrike(strike, val14, Mathf.Min(val16.Value.x, val17.Value.x) * num3 + num41 / 2f, num42, num41, num, num2);
			num39++;
			if (float.IsNaN(_highwayShownAt))
			{
				_highwayShownAt = Time.unscaledTime;
				_settledFrames = 0;
				_highwaySettled = false;
			}
			if (num40 == 0 && !_highwaySettled)
			{
				// Settled once the strike line has stopped moving for a few frames.
				_settledFrames = Mathf.Abs(num42 - _lastStrikeY) < 0.5f ? _settledFrames + 1 : 0;
				_lastStrikeY = num42;
				_highwaySettled = _settledFrames >= 6;
			}
		}
		// iOS port: the side panel sits beside the highway only for one player (no band).
		if (players.Count != 1)
		{
			_footLeft = float.NaN;
		}
		if (num39 == 0 && _trackTucked)
		{
			_trackTucked = false;
			ShowYargHud();
			_nextHide = 0f;
		}
		HideYargHud(null);
	}

	private static void DrawStrike(Strike st, BasePlayer p, float cx, float sy, float sw, float dt, float pulse)
	{
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_041d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		//IL_0448: Unknown result type (might be due to invalid IL or missing references)
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0456: Unknown result type (might be due to invalid IL or missing references)
		//IL_0490: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_0544: Unknown result type (might be due to invalid IL or missing references)
		//IL_054f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0554: Unknown result type (might be due to invalid IL or missing references)
		//IL_055c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0563: Unknown result type (might be due to invalid IL or missing references)
		//IL_056a: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0619: Unknown result type (might be due to invalid IL or missing references)
		//IL_0649: Unknown result type (might be due to invalid IL or missing references)
		//IL_0692: Unknown result type (might be due to invalid IL or missing references)
		//IL_06fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0735: Unknown result type (might be due to invalid IL or missing references)
		//IL_074e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0759: Unknown result type (might be due to invalid IL or missing references)
		//IL_077d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0796: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07dd: Unknown result type (might be due to invalid IL or missing references)
		BaseStats baseStats = p.BaseStats;
		bool isStarPowerActive = baseStats.IsStarPowerActive;
		float num = Mathf.Clamp01((float)p.BaseEngine.GetStarPowerBarAmount());
		st.SpShown = Mathf.Lerp(st.SpShown, num, Ease(12f, dt));
		float num2 = Mathf.Clamp((sy - 6f) / (0.235f * sw), 0.45f, 1f);
		float num3 = sw * num2;
		float num4 = Mathf.Max(6f, 0.019f * num3);
		float num5 = sy - 0.047f * num3;
		float num6 = 0.98f * sw;
		Place((Graphic)(object)st.OdRim, cx, num5, num6 + 9f, num4 + 9f);
		Mult(st.OdRim, 62f / (num4 + 9f));
		Place((Graphic)(object)st.OdBack, cx, num5, num6 + 6f, num4 + 6f);
		Mult(st.OdBack, 62f / (num4 + 6f));
		float num7 = Mathf.Max(num4, num6 * st.SpShown);
		float x = cx - num6 / 2f + num7 / 2f;
		Place((Graphic)(object)st.OdFill, x, num5, num7, num4);
		Mult(st.OdFill, 62f / num4);
		Color val = (isStarPowerActive ? Color.Lerp(Hot, Color.white, 0.25f * pulse) : Gold);
		((Graphic)st.OdFill).color = new Color(val.r, val.g, val.b, (st.SpShown > 0.01f) ? 1f : 0f);
		float num8 = num4 * 5.5f;
		Place((Graphic)(object)st.OdBloom, x, num5, num7 + num8, num8);
		Mult(st.OdBloom, 80f / num8);
		((Graphic)st.OdBloom).color = (isStarPowerActive ? new Color(1f, 0.36f, 0.06f, (st.SpShown > 0.01f) ? (0.7f + 0.2f * pulse) : 0f) : new Color(1f, 0.62f, 0.1f, (st.SpShown > 0.01f) ? 0.4f : 0f));
		Place((Graphic)(object)st.OdTip, cx - num6 / 2f + num7, num5, num4 * 7f, num4 * 7f);
		var val2 = st.OdTip;
		float r = Hot.r;
		float g = Hot.g;
		float b = Hot.b;
		float num9;
		if (st.SpShown > 0.01f)
		{
			num9 = (isStarPowerActive ? 0.95f : 0.7f);
		}
		else
		{
			num9 = 0f;
		}
		((Graphic)val2).color = new Color(r, g, b, num9);
		int num10 = Mathf.Max(1, baseStats.ScoreMultiplier);
		int num11 = Mathf.Max(2, p.BaseParameters.MaxMultiplier);
		bool flag = (isStarPowerActive ? Mathf.Max(1, num10 / 2) : num10) >= num11;
		float num12 = (flag ? 1f : ((float)(baseStats.Combo % 10) / 10f));
		st.RingShown = ((num12 < st.RingShown - 0.5f) ? num12 : Mathf.Lerp(st.RingShown, num12, Ease(16f, dt)));
		if (num10 != st.LastMult)
		{
			if (st.LastMult >= 0 && num10 > st.LastMult)
			{
				st.MultPop = 1f;
			}
			st.LastMult = num10;
			st.Mult.Set(num10.ToString(CultureInfo.InvariantCulture) + "<size=82%>x");
		}
		st.MultPop = Mathf.Max(0f, st.MultPop - dt * 4f);
		st.OdMix = Mathf.Lerp(st.OdMix, isStarPowerActive ? 1f : 0f, Ease(9f, dt));
		float num13 = 0.076f * num3;
		float num14 = num5 - 0.86f * num13;
		float num15 = num13 * 3.6923077f;

		Color val3 = (isStarPowerActive ? Gold : Cyan);
		Place((Graphic)(object)st.Glow, cx, num14, num15 * 0.92f, num15 * 0.92f);
		var val4 = st.Glow;
		float r2 = val3.r;
		float g2 = val3.g;
		float b2 = val3.b;
		float num16;
		if (isStarPowerActive)
		{
			num16 = 0.46f + 0.16f * pulse;
		}
		else
		{
			num16 = (flag ? (0.26f + 0.1f * pulse) : (0.6f * st.MultPop));
		}
		((Graphic)val4).color = new Color(r2, g2, b2, num16);
		Place((Graphic)(object)st.Base, cx, num14, num15, num15);
		Place((Graphic)(object)st.ArcDim, cx, num14, num15, num15);
		Place((Graphic)(object)st.Arc, cx, num14, num15, num15);
		st.Arc.fillAmount = (126f + 108f * Mathf.Clamp01(st.RingShown)) / 360f;
		Color val5 = Color.Lerp(flag ? new Color(0.62f, 0.95f, 1f, 1f) : new Color(0.4f, 0.86f, 1f, 1f), new Color(1f, 0.78f, 0.1f, 1f), st.OdMix);
		((Graphic)st.Arc).color = new Color(val5.r, val5.g, val5.b, (st.RingShown > 0.004f) ? 1f : 0f);
		Place((Graphic)(object)st.Core, cx, num14, num15, num15);
		Place((Graphic)(object)st.CoreOd, cx, num14, num15, num15);
		((Graphic)st.CoreOd).color = new Color(1f, 1f, 1f, st.OdMix);
		Place((Graphic)(object)st.Sparks, cx, num14, num15, num15);
		((Graphic)st.Sparks).color = new Color(1f, 1f, 1f, st.OdMix * (0.6f + 0.4f * pulse));
		((Transform)((Graphic)st.Sparks).rectTransform).localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 16f % 360f);
		Place((Graphic)(object)st.Ring, cx, num14, num15, num15);
		Place((Graphic)(object)st.RingOd, cx, num14, num15, num15);
		((Graphic)st.RingOd).color = new Color(1f, 1f, 1f, st.OdMix);
		bool flag2 = p.IsFc && baseStats.Combo > 0;
		Place((Graphic)(object)st.Crown, cx, num14 - 0.56f * num13, 0.3f * num13, 0.3f * num13);
		((Graphic)st.Crown).color = new Color(1f, 0.9f, 0.4f, flag2 ? 1f : 0f);
		st.Mult.Size(num13 * 0.98f);
		st.Mult.Colour(Color.Lerp(new Color(0.95f, 0.97f, 1f, 1f), new Color(1f, 0.96f, 0.86f, 1f), st.OdMix));
		st.Mult.ShadowColour(Color.Lerp(new Color(0.04f, 0.08f, 0.4f, 0.8f), new Color(0.72f, 0.26f, 0.38f, 0.7f), st.OdMix));
		st.Mult.Move(new Vector2(cx, num14 + (flag2 ? 0.1f : 0.02f) * num13), new Vector2(3f * num13, 1.5f * num13));
		st.Mult.Scale(1f + 0.3f * st.MultPop * st.MultPop);
	}

	// iOS port: where the highway really is on screen (YARG's tiled highway projection).
	private static float _badgeX = float.NaN;
	private static float _badgeY;
	private static float _badgeSize;
	private static float _footLeft = float.NaN;
	private static float _panelSwing;

	/// <summary>
	/// iOS port: in portrait the intro title and artist fit the screen's width as soon as they
	/// are set (the intro plays before the highway shows).
	/// </summary>
	private static void FitIntroToPortrait()
	{
		if (_introArtist == null || _introTitle == null)
		{
			return;
		}
		bool portrait = Screen.height > Screen.width;
		_introArtist.Fit(portrait, 46f);
		_introTitle.Fit(portrait, 82f);
		if (portrait)
		{
			// The HUD canvas is 1080 units tall (matched to the height), so this wide.
			float width = 1080f * Screen.width / Mathf.Max(1f, Screen.height) - 80f;
			_introArtist.Rect.sizeDelta = new Vector2(width, 60f);
			_introTitle.Rect.sizeDelta = new Vector2(width, 100f);
			if ((Object)(object)_introTitle.Shadow != (Object)null)
			{
				((TMP_Text)_introTitle.Shadow).rectTransform.sizeDelta = new Vector2(width, 100f);
			}
			if ((Object)(object)_introArtist.Shadow != (Object)null)
			{
				((TMP_Text)_introArtist.Shadow).rectTransform.sizeDelta = new Vector2(width, 60f);
			}
		}
	}
	private const float PORTRAIT_TOP_GAP = 90f;
	internal static float PortraitCardRight = float.NaN;
	internal static float PortraitCardCentreY;
	internal static float PortraitCanvasWidth;
	private const float PORTRAIT_SIDE = 30f;
	private const float PORTRAIT_PANEL_SHARE = 0.72f;
	private static float _introSwing;
	private static float _highwayShownAt = float.NaN;
	private static bool _highwaySettled;
	private static Vector3 _lastSpot = new Vector3(float.NaN, float.NaN, float.NaN);
	private static int _settledFrames;
	private static float _lastStrikeY;
	internal const float LOGO_START_Y = 0.27f * 1080f;

	/// <summary>
	/// iOS port: the space right of the highway, in the lower half (canvas units of the HUD), where
	/// the stage's YARG FESTIVAL logo goes (NaN until a highway is on screen). False without a HUD.
	/// </summary>
	internal static bool LogoSpot(out Transform parent, out Vector2 centre, out float width)
	{
		parent = (Object)(object)_root != (Object)null ? _root.transform : null;
		// Before the highway appears: no spot (the logo waits at the bottom centre). From the
		// moment it appears the logo heads for its spot straight away, so the highway never
		// touches it: the spot it settled in last time (or an estimate), then the exact one
		// once this highway has settled.
		if (_highwaySettled && !float.IsNaN(_badgeX))
		{
			_lastSpot = new Vector3(_badgeX, _badgeY, _badgeSize);
		}
		if (float.IsNaN(_highwayShownAt))
		{
			centre = new Vector2(float.NaN, LOGO_START_Y);
			width = float.IsNaN(_lastSpot.z) ? 330f * 1.5f : _lastSpot.z * 1.5f;
		}
		else if (_highwaySettled && !float.IsNaN(_badgeX))
		{
			centre = new Vector2(_badgeX, _badgeY);
			width = _badgeSize * 1.5f;
		}
		else if (!float.IsNaN(_lastSpot.x))
		{
			centre = new Vector2(_lastSpot.x, _lastSpot.y);
			width = _lastSpot.z * 1.5f;
		}
		else
		{
			var canvas = parent as RectTransform;
			float canvasWidth = canvas != null ? canvas.rect.width : 1920f;
			centre = new Vector2(canvasWidth * 0.84f, LOGO_START_Y);
			width = Mathf.Min(canvasWidth * 0.2f, 480f);
		}
		return parent != null;
	}

	/// <summary>
	/// The highway's strike line ends and where its sides reach the bottom of the screen, in
	/// screen pixels.
	/// </summary>
	private static bool IosEdges(TrackPlayer player, out Vector2 strikeLeft, out Vector2 strikeRight,
		out float footLeft, out float footRight)
	{
		strikeLeft = strikeRight = default;
		footLeft = footRight = float.NaN;
		_footLeft = float.NaN;
		if ((Object)(object)_hcr == (Object)null || (Object)(object)player == (Object)null || player.TrackCamera == null)
		{
			return false;
		}
		var origin = player.transform.position;
		float half = TrackPlayer.TRACK_WIDTH / 2f;
		float strikeZ = TrackPlayer.STRIKE_LINE_POS;
		float farZ = Mathf.Lerp(strikeZ, player.ZeroFadePosition, 0.5f);
		if (!_hcr.TryWorldToScreen(player.TrackCamera, origin + new Vector3(-half, 0f, strikeZ), out strikeLeft) ||
			!_hcr.TryWorldToScreen(player.TrackCamera, origin + new Vector3(half, 0f, strikeZ), out strikeRight) ||
			!_hcr.TryWorldToScreen(player.TrackCamera, origin + new Vector3(-half, 0f, farZ), out var farLeft) ||
			!_hcr.TryWorldToScreen(player.TrackCamera, origin + new Vector3(half, 0f, farZ), out var farRight))
		{
			return false;
		}
		footLeft = Foot(strikeLeft, farLeft);
		footRight = Foot(strikeRight, farRight);
		_footLeft = footLeft;
		return true;
	}

	/// <summary>Where the line through two points meets the bottom of the screen (y = 0).</summary>
	private static float Foot(Vector2 near, Vector2 far)
	{
		return Mathf.Abs(far.y - near.y) < 0.01f ? near.x : near.x + (far.x - near.x) * (0f - near.y) / (far.y - near.y);
	}

	private static float Ease(float rate, float dt)
	{
		return 1f - Mathf.Exp((0f - rate) * dt);
	}

	private static void Arrange(bool band)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		int num = ((!band) ? 1 : 2);
		if (_arranged != num)
		{
			_arranged = num;
			_gStars.anchoredPosition = new Vector2(0f, -176f);
			((Component)_gOd).gameObject.SetActive(!band);
			_gScore.anchoredPosition = new Vector2(0f, band ? (-268f) : (-332f));
			_gPerf.anchoredPosition = new Vector2(0f, band ? (-372f) : (-436f));
			_scoreLabel.Set(band ? "BAND" : "SCORE");
			At((Graphic)(object)_backing, -50f, -50f, 680f, (band ? 436f : 500f) + 100f);
		}
	}

	private static float LeftRoom(IReadOnlyList<BasePlayer> players, float height, float k)
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_hcr == (Object)null)
		{
			return float.NaN;
		}
		float num = float.NaN;
		for (int i = 0; i < players.Count; i++)
		{
			if (!(players[i] is TrackPlayer))
			{
				continue;
			}
			int highwayIndex = players[i].HighwayIndex;
			Vector2? trackPositionScreenSpace = _hcr.GetTrackPositionScreenSpace(highwayIndex, 0f, 0f, (float?)null);
			Vector2? trackPositionScreenSpace2 = _hcr.GetTrackPositionScreenSpace(highwayIndex, 1f, 0f, (float?)null);
			Vector2? trackPositionScreenSpace3 = _hcr.GetTrackPositionScreenSpace(highwayIndex, 0f, 1f, (float?)null);
			Vector2? trackPositionScreenSpace4 = _hcr.GetTrackPositionScreenSpace(highwayIndex, 1f, 1f, (float?)null);
			if (!trackPositionScreenSpace.HasValue || !trackPositionScreenSpace2.HasValue)
			{
				continue;
			}
			float num2 = Mathf.Min(trackPositionScreenSpace.Value.x, trackPositionScreenSpace2.Value.x) * k;
			if (trackPositionScreenSpace3.HasValue && trackPositionScreenSpace4.HasValue)
			{
				float num3 = (trackPositionScreenSpace.Value.y + trackPositionScreenSpace2.Value.y) * 0.5f * k;
				float num4 = (trackPositionScreenSpace3.Value.y + trackPositionScreenSpace4.Value.y) * 0.5f * k;
				float num5 = Mathf.Min(trackPositionScreenSpace3.Value.x, trackPositionScreenSpace4.Value.x) * k;
				if (num4 - num3 > 20f)
				{
					num2 += (num5 - num2) * (height - num3) / (num4 - num3);
				}
			}
			if (float.IsNaN(num) || num2 < num)
			{
				num = num2;
			}
		}
		return num;
	}

	private static float VocalReserve(float k)
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		if (Time.unscaledTime < _nextVocal)
		{
			return _vocalReserve;
		}
		_nextVocal = Time.unscaledTime + 1f;
		float num = 270f;
		try
		{
			TrackViewManager val = Object.FindAnyObjectByType<TrackViewManager>();
			object? obj;
			if (!((Object)(object)val != (Object)null) || !(VocalImageField != null))
			{
				obj = null;
			}
			else
			{
				object? value = VocalImageField.GetValue(val);
				obj = ((value is RawImage) ? value : null);
			}
			RawImage val2 = (RawImage)obj;
			if ((Object)(object)val2 != (Object)null)
			{
				((Graphic)val2).rectTransform.GetWorldCorners(Corners);
				Canvas canvas = ((Graphic)val2).canvas;
				float y = RectTransformUtility.WorldToScreenPoint(((Object)(object)canvas != (Object)null && (int)canvas.renderMode != 0) ? canvas.worldCamera : null, Corners[0]).y;
				float num2 = ((float)Screen.height - y) * k;
				if (num2 > 90f && num2 < 420f)
				{
					num = num2;
				}
			}
		}
		catch
		{
		}
		_vocalReserve = num;
		return num;
	}

	private static string Clock(int seconds)
	{
		return (seconds / 60).ToString(CultureInfo.InvariantCulture) + ":" + (seconds % 60).ToString("00", CultureInfo.InvariantCulture);
	}

	private static void Place(Graphic g, float x, float y, float w, float h)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		RectTransform rectTransform = g.rectTransform;
		Vector2 val = new Vector2(x, y);
		Vector2 val2 = new Vector2(Mathf.Max(0f, w), Mathf.Max(0f, h));
		if (rectTransform.anchoredPosition != val)
		{
			rectTransform.anchoredPosition = val;
		}
		if (rectTransform.sizeDelta != val2)
		{
			rectTransform.sizeDelta = val2;
		}
	}

	private static void Size(Graphic g, float w, float h)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = new Vector2(Mathf.Max(0f, w), Mathf.Max(0f, h));
		if (g.rectTransform.sizeDelta != val)
		{
			g.rectTransform.sizeDelta = val;
		}
	}

	private static void Mult(Image img, float m)
	{
		m = Mathf.Max(0.01f, m);
		if (Mathf.Abs(img.pixelsPerUnitMultiplier - m) > 0.0005f)
		{
			img.pixelsPerUnitMultiplier = m;
		}
	}

	private static void Show(bool on)
	{
		if ((Object)(object)_root != (Object)null && _root.activeSelf != on)
		{
			_root.SetActive(on);
		}
	}

	private static void StartArt(SongEntry song)
	{
		_artTask = null;
		ShowArt(null);
		if (song == null)
		{
			return;
		}
		try
		{
			_artTask = Task.Run(() => song.LoadAlbumData());
		}
		catch
		{
			_artTask = null;
		}
	}

	private static void PollArt()
	{
		if (_artTask == null || !_artTask.IsCompleted)
		{
			return;
		}
		Task<YARGImage> artTask = _artTask;
		_artTask = null;
		try
		{
			if (artTask.Status != TaskStatus.RanToCompletion)
			{
				return;
			}
			YARGImage result = artTask.Result;
			try
			{
				if (result != null)
				{
					ShowArt(ImageExtensions.LoadTexture(result, false));
				}
			}
			finally
			{
				((IDisposable)result)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogInfo((object)("Couldn't show this song's cover (" + ex.GetType().Name + ") - using the stand-in."));
			ShowArt(null);
		}
	}

	private static void ShowArt(Texture2D tex)
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_ownArt != (Object)null && (Object)(object)_ownArt != (Object)(object)tex)
		{
			Object.Destroy((Object)(object)_ownArt);
		}
		_ownArt = tex;
		if (!((Object)(object)_art == (Object)null))
		{
			if ((Object)(object)tex != (Object)null)
			{
				_art.texture = (Texture)(object)tex;
				_art.uvRect = new Rect(0f, 0f, 1f, -1f);
			}
			else
			{
				_art.texture = (Texture)(object)Gfx.Texture("art_default");
				_art.uvRect = new Rect(0f, 0f, 1f, 1f);
			}
		}
	}

	private static void HideYargHud(TrackPlayer track)
	{
		if ((Object)(object)track != (Object)null)
		{
			_trackTucked = true;
			FieldInfo[] trackFields = TrackFields;
			foreach (FieldInfo fieldInfo in trackFields)
			{
				if (!(fieldInfo == null))
				{
					object? value = fieldInfo.GetValue(track);
					Tuck((Component)((value is Component) ? value : null));
				}
			}
		}
		if (!(Time.unscaledTime < _nextHide))
		{
			_nextHide = Time.unscaledTime + 1f;
			Tuck((Component)(object)Object.FindAnyObjectByType<ScoreBox>());
			Tuck((Component)(object)Object.FindAnyObjectByType<SongInfoText>());
			Tuck((Component)(object)Object.FindAnyObjectByType<FailMeter>());
		}
	}

	private static void Tuck(Component comp)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)comp == (Object)null))
		{
			Transform transform = comp.transform;
			if (!Hidden.ContainsKey(transform))
			{
				Hidden[transform] = transform.localScale;
			}
			if (transform.localScale != Vector3.zero)
			{
				transform.localScale = Vector3.zero;
			}
		}
	}

	private static void ShowYargHud()
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		_trackTucked = false;
		if (Hidden.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<Transform, Vector3> item in Hidden)
		{
			if ((Object)(object)item.Key != (Object)null)
			{
				item.Key.localScale = item.Value;
			}
		}
		Hidden.Clear();
	}

	private static string PartName(BasePlayer p)
	{
		string text = "";
		try
		{
			text = ((object)p.Player.Profile.CurrentInstrument/*cast due to constrained. prefix*/).ToString();
		}
		catch
		{
		}
		if (text.IndexOf("Coop", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (!Plugin.PadDifficulty.Value)
			{
				if (!Plugin.Names.Value)
				{
					return "CO-OP";
				}
				return "CONTROLLER";
			}
			return "LEAD";
		}
		if (text.IndexOf("Rhythm", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "RHYTHM";
		}
		if (text.IndexOf("Bass", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "BASS";
		}
		if (text.IndexOf("Drum", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "DRUMS";
		}
		if (text.IndexOf("Key", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "KEYS";
		}
		if (text.IndexOf("Vocal", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Harmony", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "VOCALS";
		}
		return "LEAD";
	}

	private static string DifficultyName(BasePlayer p, out int bars)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Invalid comparison between Unknown and I4
		bars = 0;
		string text = "";
		try
		{
			if (Plugin.PadDifficulty.Value && (int)p.Player.Profile.CurrentInstrument == 3)
			{
				bars = 4;
				return "PAD";
			}
			text = ((object)p.Player.Profile.CurrentDifficulty/*cast due to constrained. prefix*/).ToString();
		}
		catch
		{
		}
		switch (text)
		{
		case "Beginner":
			bars = 1;
			return "BEGINNER";
		case "Easy":
			bars = 1;
			return "EASY";
		case "Medium":
			bars = 2;
			return "MEDIUM";
		case "Hard":
			bars = 3;
			return "HARD";
		case "Expert":
			bars = 4;
			return "EXPERT";
		case "ExpertPlus":
			bars = 4;
			return "EXPERT+";
		default:
			return text.ToUpperInvariant();
		}
	}

	private static string Clean(string t)
	{
		t = t ?? "";
		string[] array = new string[3] { " (Controller)", " (controller)", " (Pad)" };
		foreach (string text in array)
		{
			if (t.EndsWith(text, StringComparison.Ordinal))
			{
				t = t.Substring(0, t.Length - text.Length);
			}
		}
		if (t.IndexOf('<') < 0)
		{
			return t;
		}
		StringBuilder stringBuilder = new StringBuilder(t.Length);
		bool flag = false;
		string text2 = t;
		foreach (char c in text2)
		{
			if (c == '<')
			{
				flag = true;
			}
			else if ((c == '>') & flag)
			{
				flag = false;
			}
			else if (!flag)
			{
				stringBuilder.Append(c);
			}
		}
		if (stringBuilder.Length <= 0)
		{
			return t;
		}
		return stringBuilder.ToString();
	}

	private static void Build()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected Obj, but got Unknown
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)_root != (Object)null))
		{
			_root = new GameObject("Festival HUD (Claude Strife - X)");
			_root.layer = 5;
			Object.DontDestroyOnLoad((Object)(object)_root);
			_canvas = _root.AddComponent<Canvas>();
			_canvas.renderMode = (RenderMode)0;
			_canvas.sortingOrder = 30;
			CanvasScaler val = _root.AddComponent<CanvasScaler>();
			val.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			val.referenceResolution = new Vector2(1920f, 1080f);
			val.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			val.matchWidthOrHeight = 1f;
			BuildLeft();
			RectTransform val2 = Node("Intro", _root.transform);
			_introGroup = ((Component)val2).gameObject.AddComponent<CanvasGroup>();
			_introGroup.blocksRaycasts = false;
			_introGroup.interactable = false;
			_introArtist = Text("Intro Artist", (Transform)(object)val2, 46f, new Color(1f, 1f, 1f, 0.95f), (TextAlignmentOptions)1025, new Color(0f, 0f, 0f, 0.55f));
			_introArtist.Move(new Vector2(40f, 404f), new Vector2(1400f, 60f));
			_introTitle = Text("Intro Title", (Transform)(object)val2, 82f, Color.white, (TextAlignmentOptions)1025, new Color(0.2f, 0.1f, 0.6f, 0.7f));
			_introTitle.Move(new Vector2(38f, 346f), new Vector2(1700f, 100f));
			FitIntroToPortrait();
			ApplyFonts();
			ShowArt(null);
			Plugin.Log.LogInfo((object)("HUD pictures: " + Gfx.Report));
		}
	}

	private static Strike BuildStrike(int n)
	{
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
		Strike strike = new Strike();
		_centre = Node("Strike " + (n + 1), _root.transform);
		((Transform)_centre).SetAsFirstSibling();
		strike.Node = _centre;
		strike.Group = ((Component)_centre).gameObject.AddComponent<CanvasGroup>();
		strike.Group.blocksRaycasts = false;
		strike.Group.interactable = false;
		strike.OdBloom = Mid("Overdrive Bloom", Gfx.Get("glow_box", 40f), Color.clear, stretchy: true);
		strike.OdRim = Mid("Overdrive Track Rim", Gfx.Get("pill", 31f), new Color(0.66f, 0.7f, 1f, 0.42f), stretchy: true);
		strike.OdBack = Mid("Overdrive Track", Gfx.Get("pill", 31f), new Color(0.02f, 0.02f, 0.07f, 0.94f), stretchy: true);
		strike.OdFill = Mid("Overdrive Fill", Gfx.Get("pill_gloss", 31f), Color.clear, stretchy: true);
		strike.OdTip = Mid("Overdrive Tip", Gfx.Get("glow"), Color.clear);
		strike.Glow = Mid("Badge Glow", Gfx.Get("glow"), Color.clear);
		strike.Base = Mid("Badge Base", Gfx.Get("badge_base"), Color.white);
		strike.ArcDim = Mid("Badge Segments", Gfx.Get("badge_arc_dim"), Color.white);
		strike.Arc = Mid("Badge Segments Lit", Gfx.Get("badge_arc"), Color.clear);
		strike.Arc.type = (Image.Type)3;
		strike.Arc.fillMethod = (Image.FillMethod)4;
		strike.Arc.fillOrigin = 2;
		strike.Arc.fillClockwise = false;
		strike.Arc.fillAmount = 0f;
		strike.Core = Mid("Badge Disc", Gfx.Get("badge_core"), Color.white);
		strike.CoreOd = Mid("Badge Disc Overdrive", Gfx.Get("badge_core_od"), Color.clear);
		strike.Sparks = Mid("Badge Sparks", Gfx.Get("badge_sparks"), Color.clear);
		strike.Ring = Mid("Badge Ring", Gfx.Get("badge_ring"), Color.white);
		strike.RingOd = Mid("Badge Ring Overdrive", Gfx.Get("badge_ring_od"), Color.clear);
		strike.Crown = Mid("Badge Crown", Gfx.Get("crown"), Color.clear);
		strike.Mult = Text("Multiplier", (Transform)(object)_centre, 40f, new Color(0.95f, 0.97f, 1f, 1f), (TextAlignmentOptions)514, new Color(0.04f, 0.08f, 0.4f, 0.8f));
		strike.Mult.Drop = 0.085f;
		((TMP_Text)strike.Mult.Main).richText = true;
		((TMP_Text)strike.Mult.Shadow).richText = true;
		strike.Mult.Rect.pivot = new Vector2(0.5f, 0.5f);
		((RectTransform)((TMP_Text)strike.Mult.Shadow).transform).pivot = new Vector2(0.5f, 0.5f);
		if ((Object)(object)_heavyItalic != (Object)null)
		{
			Font(strike.Mult, _heavyItalic, (FontStyles)((!_heavyItalicIsReal) ? 2 : 0));
		}
		return strike;
	}

	private static void BuildLeft()
	{
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_029c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0452: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0542: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0600: Unknown result type (might be due to invalid IL or missing references)
		//IL_0650: Unknown result type (might be due to invalid IL or missing references)
		//IL_066e: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0735: Unknown result type (might be due to invalid IL or missing references)
		//IL_0797: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_080a: Unknown result type (might be due to invalid IL or missing references)
		//IL_080f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0816: Unknown result type (might be due to invalid IL or missing references)
		//IL_0828: Unknown result type (might be due to invalid IL or missing references)
		//IL_0833: Unknown result type (might be due to invalid IL or missing references)
		//IL_0847: Unknown result type (might be due to invalid IL or missing references)
		//IL_0882: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_090e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0940: Unknown result type (might be due to invalid IL or missing references)
		//IL_0995: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a30: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b02: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b52: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b8e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bc6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c57: Unknown result type (might be due to invalid IL or missing references)
		_left = Node("Left", _root.transform);
		_leftGroup = ((Component)_left).gameObject.AddComponent<CanvasGroup>();
		_leftGroup.blocksRaycasts = false;
		_leftGroup.interactable = false;
		_backing = Pic("Backing", (Transform)(object)_left, Gfx.Get("glow_box", 40f), new Color(0.02f, 0.01f, 0.08f, 0.55f));
		Stretchy(_backing, 0.5f);
		At((Graphic)(object)_backing, -50f, -50f, 680f, 600f);
		Glass((Transform)(object)_left, "Song Card", 0f, 0f, 580f, 156f, new Color(0.64f, 0.68f, 1f, 0.9f), 0f, 1f);
		Image val = Pic("Cover Glow", (Transform)(object)_left, Gfx.Get("glow_box", 40f), new Color(0.56f, 0.4f, 1f, 0.55f));
		Stretchy(val, 1.3333334f);
		At((Graphic)(object)val, -6f, -8f, 144f, 144f);
		Image val2 = Pic("Cover", (Transform)(object)_left, Gfx.Get("pill", 31f), Color.white);
		Stretchy(val2, 2.2142856f);
		At((Graphic)(object)val2, 16f, 14f, 100f, 100f);
		((Component)val2).gameObject.AddComponent<Mask>().showMaskGraphic = false;
		_art = ((Component)Node("Cover Picture", ((Component)val2).transform)).gameObject.AddComponent<RawImage>();
		((Graphic)_art).raycastTarget = false;
		Fill((Graphic)(object)_art);
		float num = 1.1666666f;
		float num2 = 20f * num;
		Image val3 = Pic("Cover Frame", (Transform)(object)_left, Gfx.Get("panel_edge", 72f), new Color(0.88f, 0.83f, 1f, 0.95f));
		Stretchy(val3, 2f / num);
		At((Graphic)(object)val3, 16f - num2, 14f - num2, 100f + 2f * num2, 100f + 2f * num2);
		_part = Text("Part", (Transform)(object)_left, 17f, new Color(0.7f, 0.67f, 1f, 1f), (TextAlignmentOptions)4097, new Color(0f, 0f, 0f, 0f));
		_part.Spacing(6f);
		_part.Box(134f, 14f, 380f, 24f);
		_title = Text("Title", (Transform)(object)_left, 40f, Color.white, (TextAlignmentOptions)4097, new Color(0.1f, 0.04f, 0.36f, 0.75f));
		TextMeshProUGUI[] array = new TextMeshProUGUI[2] { _title.Main, _title.Shadow };
		foreach (TextMeshProUGUI obj in array)
		{
			((TMP_Text)obj).enableAutoSizing = true;
			((TMP_Text)obj).fontSizeMin = 20f;
			((TMP_Text)obj).fontSizeMax = 40f;
			((TMP_Text)obj).overflowMode = (TextOverflowModes)1;
		}
		_title.Box(134f, 36f, 372f, 52f);
		_artist = Text("Artist", (Transform)(object)_left, 20f, new Color(0.86f, 0.86f, 0.98f, 0.92f), (TextAlignmentOptions)4097, new Color(0f, 0f, 0f, 0f));
		_artist.Spacing(3f);
		((TMP_Text)_artist.Main).overflowMode = (TextOverflowModes)1;
		_artist.Box(134f, 86f, 420f, 26f);
		for (int j = 0; j < 4; j++)
		{
			float num3 = 9f + 6f * (float)j;
			DiffBar[j] = Pic("Difficulty Bar", (Transform)(object)_left, Gfx.Get("pill", 31f), Color.clear);
			Stretchy(DiffBar[j], 12.4f);
			At((Graphic)(object)DiffBar[j], 522f + (float)j * 11f, 80f - num3, 7f, num3);
			Slant((Graphic)(object)DiffBar[j], 0.16f);
		}
		Image val4 = Pic("Progress Track", (Transform)(object)_left, Gfx.Get("pill", 31f), new Color(0.36f, 0.28f, 0.74f, 0.5f));
		Stretchy(val4, 7.75f);
		At((Graphic)(object)val4, 16f, 130f, 430f, 8f);
		_barGlow = Pic("Progress Glow", (Transform)(object)_left, Gfx.Get("glow_box", 40f), new Color(0.6f, 0.42f, 1f, 0.45f));
		Stretchy(_barGlow, 2.2222223f);
		At((Graphic)(object)_barGlow, 2f, 116f, 36f, 36f);
		_barFill = Pic("Progress Fill", (Transform)(object)_left, Gfx.Get("pill_gloss", 31f), new Color(0.7f, 0.54f, 1f, 1f));
		Stretchy(_barFill, 7.75f);
		At((Graphic)(object)_barFill, 16f, 130f, 8f, 8f);
		_barKnob = Pic("Progress Knob", (Transform)(object)_left, Gfx.Get("knob"), Color.white);
		Centre((Graphic)(object)_barKnob, 16f, 134f, 30f, 30f);
		_time = Text("Time", (Transform)(object)_left, 19f, new Color(0.88f, 0.86f, 1f, 1f), (TextAlignmentOptions)4100, new Color(0f, 0f, 0f, 0f));
		_time.Box(446f, 120f, 118f, 28f);
		_gStars = Node("Stars", (Transform)(object)_left);
		for (int k = 0; k < 5; k++)
		{
			float cx = 44f + (float)k * 88f;
			float cy = 40f;
			StarGlow[k] = Pic("Star Glow", (Transform)(object)_gStars, Gfx.Get("glow"), Color.clear);
			Centre((Graphic)(object)StarGlow[k], cx, cy, 180f, 180f);
			StarBack[k] = Pic("Star", (Transform)(object)_gStars, Gfx.Get("star_off"), Color.white);
			Centre((Graphic)(object)StarBack[k], cx, cy, 96f, 96f);
			StarRing[k] = Pic("Star Ring", ((Component)StarBack[k]).transform, Gfx.Get("ring"), new Color(0.9f, 0.85f, 1f, 1f));
			Fill((Graphic)(object)StarRing[k]);
			Radial(StarRing[k]);
			StarIcon[k] = Pic("Star Icon", ((Component)StarBack[k]).transform, Gfx.Get("star_icon"), Color.clear);
			RectTransform rectTransform = ((Graphic)StarIcon[k]).rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, 0.5f);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = new Vector2(42f, 42f);
		}
		_gOd = Node("Overdrive", (Transform)(object)_left);
		_gOd.anchoredPosition = new Vector2(0f, -268f);
		_odLeftBloom = Pic("Overdrive Bloom", (Transform)(object)_gOd, Gfx.Get("glow_box", 40f), Color.clear);
		Stretchy(_odLeftBloom, 1.1428572f);
		At((Graphic)(object)_odLeftBloom, 50f, -13f, 44f, 70f);
		Slant((Graphic)(object)_odLeftBloom, 0.22f);
		_boltEdge = Glass((Transform)(object)_gOd, "Overdrive Badge", 0f, 0f, 58f, 44f, Gold, 0.22f, 0.6f);
		_bolt = Pic("Overdrive Bolt", (Transform)(object)_gOd, Gfx.Get("bolt"), Gold);
		Centre((Graphic)(object)_bolt, 29f, 22f, 21f, 28f);
		for (int l = 0; l < 10; l++)
		{
			OdSeg[l] = Pic("Overdrive Segment", (Transform)(object)_gOd, Gfx.Get("pill_gloss", 31f), Color.clear);
			Stretchy(OdSeg[l], 6.2f);
			At((Graphic)(object)OdSeg[l], 72f + (float)l * 40.6f, 9f, 34.6f, 26f);
			Slant((Graphic)(object)OdSeg[l], 0.22f);
		}
		_gScore = Node("Score", (Transform)(object)_left);
		_scoreEdge = Glass((Transform)(object)_gScore, "Score Panel", 0f, 0f, 476f, 84f, Violet, 0.22f, 1f);
		_scoreLabel = Text("Score Label", (Transform)(object)_gScore, 21f, new Color(0.76f, 0.68f, 1f, 1f), (TextAlignmentOptions)4097, new Color(0f, 0f, 0f, 0f));
		_scoreLabel.Spacing(6f);
		_scoreLabel.Box(36f, 0f, 200f, 84f);
		_scoreLabel.Set("SCORE");
		_score = Text("Score", (Transform)(object)_gScore, 54f, Color.white, (TextAlignmentOptions)4100, new Color(0.42f, 0.26f, 0.95f, 0.75f));
		_score.Box(140f, 0f, 306f, 84f);
		_gPerf = Node("Performance", (Transform)(object)_left);
		_gPerf.anchoredPosition = new Vector2(0f, -436f);
		Glass((Transform)(object)_gPerf, "Performance Panel", 0f, 0f, 476f, 64f, new Color(0.56f, 0.6f, 1f, 0.62f), 0.22f, 1f);
		_perfLabel = Text("Performance Label", (Transform)(object)_gPerf, 15f, new Color(0.74f, 0.74f, 0.96f, 1f), (TextAlignmentOptions)4097, new Color(0f, 0f, 0f, 0f));
		_perfLabel.Spacing(5f);
		_perfLabel.Box(32f, 5f, 300f, 22f);
		_perfLabel.Set("PERFORMANCE");
		for (int m = 0; m < 24; m++)
		{
			PerfSeg[m] = Pic("Performance Segment", (Transform)(object)_gPerf, Gfx.Get("pill_gloss", 31f), Color.clear);
			Stretchy(PerfSeg[m], 10.333333f);
			At((Graphic)(object)PerfSeg[m], 30f + (float)m * 17.6f, 34f, 14f, 15f);
			Slant((Graphic)(object)PerfSeg[m], 0.22f);
		}
		_arranged = 0;
		Arrange(band: false);
	}

	private static Image Glass(Transform parent, string name, float x, float y, float w, float h, Color edge, float lean, float size)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		float num = 20f * size;
		Image val = Pic(name, parent, Gfx.Get("panel_body", 72f), Color.white);
		Stretchy(val, 2f / size);
		At((Graphic)(object)val, x - num, y - num, w + 2f * num, h + 2f * num);
		Image val2 = Pic(name + " Edge", parent, Gfx.Get("panel_edge", 72f), edge);
		Stretchy(val2, 2f / size);
		At((Graphic)(object)val2, x - num, y - num, w + 2f * num, h + 2f * num);
		if (lean != 0f)
		{
			Slant((Graphic)(object)val, lean);
			Slant((Graphic)(object)val2, lean);
		}
		return val2;
	}

	private static RectTransform Node(string name, Transform parent)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Expected Obj, but got Unknown
		RectTransform val = (RectTransform)new GameObject(name, new Type[1] { typeof(RectTransform) })
		{
			layer = 5
		}.transform;
		((Transform)val).SetParent(parent, false);
		Vector2 anchorMin = (val.anchorMax = Vector2.zero);
		val.anchorMin = anchorMin;
		val.pivot = new Vector2(0f, 1f);
		val.anchoredPosition = Vector2.zero;
		val.sizeDelta = Vector2.zero;
		return val;
	}

	private static Image Pic(string name, Transform parent, Sprite sprite, Color c)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		Image val = ((Component)Node(name, parent)).gameObject.AddComponent<Image>();
		val.sprite = sprite;
		((Graphic)val).color = c;
		((Graphic)val).raycastTarget = false;
		return val;
	}

	private static void Stretchy(Image img, float multiplier)
	{
		img.type = (Image.Type)1;
		img.pixelsPerUnitMultiplier = Mathf.Max(0.01f, multiplier);
	}

	private static void Slant(Graphic g, float amount)
	{
		Lean lean = ((Component)g).gameObject.GetComponent<Lean>();
		if ((Object)(object)lean == (Object)null)
		{
			lean = ((Component)g).gameObject.AddComponent<Lean>();
		}
		lean.Set(amount);
	}

	private static Image Mid(string name, Sprite sprite, Color c, bool stretchy = false)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		Image val = Pic(name, (Transform)(object)_centre, sprite, c);
		if (stretchy)
		{
			Stretchy(val, 2f);
		}
		((Graphic)val).rectTransform.pivot = new Vector2(0.5f, 0.5f);
		return val;
	}

	private static void At(Graphic g, float x, float y, float w, float h)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		g.rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		g.rectTransform.sizeDelta = new Vector2(w, h);
	}

	private static void Centre(Graphic g, float cx, float cy, float w, float h)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		g.rectTransform.pivot = new Vector2(0.5f, 0.5f);
		g.rectTransform.anchoredPosition = new Vector2(cx, 0f - cy);
		g.rectTransform.sizeDelta = new Vector2(w, h);
	}

	private static void Fill(Graphic g)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		RectTransform rectTransform = g.rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = Vector2.zero;
	}

	private static void Radial(Image img)
	{
		img.type = (Image.Type)3;
		img.fillMethod = (Image.FillMethod)4;
		img.fillOrigin = 2;
		img.fillClockwise = true;
		img.fillAmount = 0f;
	}

	private static Label Text(string name, Transform parent, float size, Color c, TextAlignmentOptions align, Color shadow)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		Label label = new Label();
		if (shadow.a > 0.01f)
		{
			label.Shadow = MakeText(name + " Shadow", parent, size, shadow, align);
		}
		label.Main = MakeText(name, parent, size, c, align);
		return label;
	}

	private static TextMeshProUGUI MakeText(string name, Transform parent, float size, Color c, TextAlignmentOptions align)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		TextMeshProUGUI val = ((Component)Node(name, parent)).gameObject.AddComponent<TextMeshProUGUI>();
		((TMP_Text)val).fontSize = size;
		((Graphic)val).color = c;
		((TMP_Text)val).alignment = align;
		((TMP_Text)val).richText = false;
		((Graphic)val).raycastTarget = false;
		((TMP_Text)val).textWrappingMode = (TextWrappingModes)0;
		((TMP_Text)val).overflowMode = (TextOverflowModes)0;
		((TMP_Text)val).text = "";
		return val;
	}

	private static void ApplyFonts()
	{
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
		TMP_FontAsset val = PickFont(array, "Barlow-Black", "Barlow-ExtraBold", "Barlow-Bold", "Barlow-SemiBold", "Barlow-Medium", "Barlow-Regular");
		TMP_FontAsset val2 = PickFont(array, "Barlow-BlackItalic", "Barlow-ExtraBoldItalic", "Barlow-BoldItalic", "Barlow-SemiBoldItalic", "Barlow-MediumItalic", "Barlow-Italic");
		TMP_FontAsset val3 = PickFont(array, "Barlow-Bold", "Barlow-SemiBold", "Barlow-ExtraBold", "Barlow-Medium", "Barlow-Regular");
		if ((Object)(object)val == (Object)null)
		{
			TMP_FontAsset[] array2 = array;
			foreach (TMP_FontAsset val4 in array2)
			{
				if ((Object)(object)val4 != (Object)null && ((Object)val4).name.IndexOf("Barlow", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					val = val4;
					break;
				}
			}
		}
		if ((Object)(object)val == (Object)null)
		{
			val = TMP_Settings.defaultFontAsset;
		}
		if ((Object)(object)val3 == (Object)null)
		{
			val3 = val;
		}
		if ((Object)(object)val != (Object)(object)_heavy || (Object)(object)val2 != (Object)(object)_heavyItalic || (Object)(object)val3 != (Object)(object)_labelFont)
		{
			Plugin.Log.LogInfo((object)("HUD fonts: " + Name((Object)(object)val) + " / " + Name((Object)(object)val2) + " / " + Name((Object)(object)val3) + "  (" + array.Length + " loaded)"));
		}
		_heavy = val;
		_heavyItalicIsReal = (Object)(object)val2 != (Object)null;
		_heavyItalic = val2 ?? val;
		_labelFont = val3;
		FontStyles style = (FontStyles)((!_heavyItalicIsReal) ? 2 : 0);
		Font(_title, _heavyItalic, style);
		Font(_score, _heavyItalic, style);
		Font(_time, _heavyItalic, style);
		foreach (Strike strike in Strikes)
		{
			Font(strike.Mult, _heavyItalic, style);
		}
		Font(_introArtist, _heavyItalic, style);
		Font(_introTitle, _heavyItalic, style);
		Font(_artist, _labelFont, (FontStyles)0);
		Font(_part, _labelFont, (FontStyles)2);
		Font(_scoreLabel, _labelFont, (FontStyles)2);
		Font(_perfLabel, _labelFont, (FontStyles)2);
	}

	private static string Name(UnityEngine.Object o)
	{
		if (!(o != (Object)null))
		{
			return "(default)";
		}
		return o.name;
	}

	private static TMP_FontAsset PickFont(TMP_FontAsset[] all, params string[] wanted)
	{
		foreach (string text in wanted)
		{
			foreach (TMP_FontAsset val in all)
			{
				if (!((Object)(object)val == (Object)null) && (((Object)val).name.Equals(text, StringComparison.OrdinalIgnoreCase) || ((Object)val).name.StartsWith(text + " ", StringComparison.OrdinalIgnoreCase)))
				{
					return val;
				}
			}
		}
		return null;
	}

	private static void Font(Label l, TMP_FontAsset font, FontStyles style)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		if (l == null)
		{
			return;
		}
		TextMeshProUGUI[] array = new TextMeshProUGUI[2] { l.Main, l.Shadow };
		foreach (TextMeshProUGUI val in array)
		{
			if (!((Object)(object)val == (Object)null))
			{
				if ((Object)(object)font != (Object)null && (Object)(object)((TMP_Text)val).font != (Object)(object)font)
				{
					((TMP_Text)val).font = font;
				}
				((TMP_Text)val).fontStyle = style;
			}
		}
	}

	static Hud()
	{
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
	}
}
}
