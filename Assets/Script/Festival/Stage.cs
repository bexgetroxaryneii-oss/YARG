using System;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Chart;
using YARG.Gameplay;
using YARG.Gameplay.Player;
using YARG.Settings;
using YARG.Settings.Types;

namespace ClaudeStrife.FestivalSkin
{
internal static class Stage
{
	private const float W = 1672f;

	private const float H = 941f;

	private static GameManager _gm;

	private static float _nextFind;

	private static float _nextCheck;

	private static float _nextBuild;

	private static bool _broken;

	private static bool _ownBackground;

	private static bool _warned;

	private static RectTransform _root;

	private static CanvasGroup _group;

	private static float _fitted;
	private static RectTransform _portraitPicture;
	private static Texture2D _portraitTexture;

	private static float _shown;

	private static float _od;

	private static float _travel;

	private static double _lastBeat;

	private static bool _haveBeat;

	private static Image _dim;

	private static Image _haze;

	private static Image _logo;

	private static Image _floorStar;

	private static RawImage _cool;

	private static RawImage _warm;

	private static readonly Image[] Beam = new Image[4];

	private static readonly Image[] Flare = new Image[6];

	private static readonly Image[] Ring = new Image[2];

	private static readonly Image[] Spark = new Image[7];

	private static readonly Image[] Mote = new Image[16];

	private static readonly EqScreen[] Eq = new EqScreen[2];

	private static readonly float[] EqShown = new float[16];

	private static readonly Vector2[] LampAt = new Vector2[4]
	{
		new Vector2(345f, 95f),
		new Vector2(515f, 35f),
		new Vector2(1160f, 35f),
		new Vector2(1325f, 95f)
	};

	private static readonly float[] BeamRest = new float[4] { 31f, 25f, -25f, -31f };

	private static readonly float[] BeamSwing = new float[4] { 15f, 19f, 19f, 15f };

	private static readonly float[] BeamPhase = new float[4] { 0f, 0.25f, 0.75f, 0.5f };

	private static readonly bool[] BeamWarm = new bool[4] { true, false, false, true };

	private static readonly Vector2[] FlareAt = new Vector2[6]
	{
		new Vector2(345f, 95f),
		new Vector2(515f, 35f),
		new Vector2(1160f, 35f),
		new Vector2(1325f, 95f),
		new Vector2(208f, 70f),
		new Vector2(1462f, 70f)
	};

	private static readonly Vector2[] SparkAt = new Vector2[7]
	{
		new Vector2(566f, 148f),
		new Vector2(1108f, 132f),
		new Vector2(640f, 318f),
		new Vector2(1046f, 306f),
		new Vector2(452f, 262f),
		new Vector2(1228f, 250f),
		new Vector2(836f, 62f)
	};

	private static readonly Color Orange = new Color(1f, 0.62f, 0.22f, 1f);

	private static readonly Color Violet = new Color(0.72f, 0.46f, 1f, 1f);

	private static readonly Color Gold = new Color(1f, 0.82f, 0.36f, 1f);

	private static readonly FieldInfo VenueOutputField = AccessTools.Field(typeof(BackgroundManager), "_venueOutput");

	private static readonly FieldInfo BackgroundImageField = AccessTools.Field(typeof(BackgroundManager), "_backgroundImage");

	private static readonly FieldInfo TypeField = AccessTools.Field(typeof(BackgroundManager), "_type");

	private static readonly FieldInfo SourceField = AccessTools.Field(typeof(BackgroundManager), "_source");

	public static void Tick()
	{
		if (_broken)
		{
			if ((Object)(object)_gm != (Object)null)
			{
				return;
			}
			_broken = false;
		}
		try
		{
			TickInner();
		}
		catch (Exception ex)
		{
			_broken = true;
			Remove();
			try
			{
				Plugin.Log.LogWarning((object)("The stage background switched off (YARG's own backgrounds are back): " + ex));
			}
			catch
			{
			}
		}
	}

	private static void TickInner()
	{
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0594: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05db: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		//IL_042b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0432: Unknown result type (might be due to invalid IL or missing references)
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0861: Unknown result type (might be due to invalid IL or missing references)
		//IL_088d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0738: Unknown result type (might be due to invalid IL or missing references)
		//IL_073d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0747: Unknown result type (might be due to invalid IL or missing references)
		//IL_074c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0750: Unknown result type (might be due to invalid IL or missing references)
		//IL_0755: Unknown result type (might be due to invalid IL or missing references)
		//IL_0760: Unknown result type (might be due to invalid IL or missing references)
		//IL_0762: Unknown result type (might be due to invalid IL or missing references)
		//IL_0910: Unknown result type (might be due to invalid IL or missing references)
		//IL_092c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_096b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0950: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0970: Unknown result type (might be due to invalid IL or missing references)
		//IL_097a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0981: Unknown result type (might be due to invalid IL or missing references)
		//IL_0988: Unknown result type (might be due to invalid IL or missing references)
		//IL_099a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_051f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0524: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0535: Unknown result type (might be due to invalid IL or missing references)
		//IL_053c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0abf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ac6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aed: Unknown result type (might be due to invalid IL or missing references)
		if (!Plugin.Enabled.Value || !Plugin.StageOn.Value)
		{
			Remove();
			return;
		}
		if ((Object)(object)_gm == (Object)null)
		{
			Remove();
			if (Time.unscaledTime < _nextFind)
			{
				return;
			}
			_nextFind = Time.unscaledTime + 1f;
			_gm = Object.FindAnyObjectByType<GameManager>();
			if ((Object)(object)_gm == (Object)null)
			{
				return;
			}
			_nextCheck = 0f;
			_ownBackground = false;
			_haveBeat = false;
			_warned = false;
			_shown = 0f;
		}
		if (Time.unscaledTime >= _nextCheck)
		{
			_nextCheck = Time.unscaledTime + 0.5f;
			_ownBackground = !Plugin.StageOverSongBackgrounds.Value && SongHasOwnBackground();
		}
		if (_ownBackground)
		{
			Remove();
			return;
		}
		if ((Object)(object)_root == (Object)null)
		{
			if (Time.unscaledTime < _nextBuild)
			{
				return;
			}
			if (!Build())
			{
				_nextBuild = Time.unscaledTime + 1f;
				return;
			}
		}
		Fit();
		float num = Mathf.Min(0.1f, Time.unscaledDeltaTime);
		_shown = Mathf.MoveTowards(_shown, 1f, num * 1.6f);
		_group.alpha = _shown;
		double num2 = BeatNow();
		float num3 = 0f;
		if (_haveBeat)
		{
			double num4 = num2 - _lastBeat;
			if (num4 > 0.0 && num4 < 1.0)
			{
				num3 = (float)num4;
			}
		}
		_lastBeat = num2;
		_haveBeat = true;
		double num5 = Math.Floor(num2);
		int num6 = (int)num5;
		float num7 = (float)(num2 - num5);
		float num8 = (1f - num7) * (1f - num7) * (1f - num7);
		float num9 = ((num7 < 0.5f) ? (num7 + 0.5f) : (num7 - 0.5f));
		float num10 = (1f - num9) * (1f - num9) * (1f - num9);
		float num11 = (((num6 % 4 + 4) % 4 == 0) ? 1f : 0.72f);
		bool flag = (num6 & 1) == 0;
		bool flag2 = false;
		try
		{
			IReadOnlyList<BasePlayer> players = _gm.Players;
			int num12 = 0;
			while (players != null && num12 < players.Count)
			{
				BasePlayer val = players[num12];
				if ((Object)(object)val != (Object)null && val.BaseEngine != null && val.BaseStats.IsStarPowerActive)
				{
					flag2 = true;
					break;
				}
				num12++;
			}
		}
		catch
		{
		}
		_od = Mathf.MoveTowards(_od, flag2 ? 1f : 0f, num * 3f);
		float num13 = 1f + 0.35f * _od;
		float num14 = Mathf.Clamp(Plugin.StageBrightness.Value, 0f, 1f) * YargSlider();
		Tint((Graphic)(object)_dim, new Color(0.02f, 0.01f, 0.06f, 1f - num14));
		Tint((Graphic)(object)_warm, new Color(1f, 1f, 1f, Mathf.Clamp01((0.2f + 0.62f * num8 * num11) * num13)));
		Tint((Graphic)(object)_cool, new Color(1f, 1f, 1f, Mathf.Clamp01(0.16f + 0.5f * num10)));
		float num15 = num8 * (flag ? 1f : 0.35f) * num11;
		float num16 = num8 * (flag ? 0.35f : 1f);
		for (int i = 0; i < 4; i++)
		{
			float num17 = BeamRest[i] + BeamSwing[i] * Mathf.Sin(MathF.PI * 2f * ((float)(num2 / 8.0 % 1.0) + BeamPhase[i]));
			((Transform)((Graphic)Beam[i]).rectTransform).localRotation = Quaternion.Euler(0f, 0f, num17);
			float num18 = (BeamWarm[i] ? num15 : num16);
			Color val2 = Color.Lerp(BeamWarm[i] ? Orange : Violet, Gold, _od);
			Tint((Graphic)(object)Beam[i], new Color(val2.r, val2.g, val2.b, Mathf.Clamp01((0.2f + 0.4f * num18) * num13)));
		}
		for (int j = 0; j < 6; j++)
		{
			bool flag3 = j == 0 || j == 3 || j >= 4;
			float num19;
			if (j >= 4)
			{
				num19 = num10;
			}
			else
			{
				num19 = (flag3 ? num15 : num16);
			}
			float num20 = ((j >= 4) ? 70f : 120f) + ((j >= 4) ? 50f : 110f) * num19;
			((Graphic)Flare[j]).rectTransform.sizeDelta = new Vector2(num20, num20);
			Color val3 = Color.Lerp(flag3 ? new Color(1f, 0.78f, 0.45f, 1f) : new Color(0.86f, 0.66f, 1f, 1f), Gold, _od);
			Tint((Graphic)(object)Flare[j], new Color(val3.r, val3.g, val3.b, Mathf.Clamp01(0.4f + 0.6f * num19)));
		}
		float num21 = 1f + 0.035f * num8 * num11;
		((Transform)((Graphic)_logo).rectTransform).localScale = new Vector3(num21, num21, 1f);
		PlaceLogo();
		Color val4 = Color.Lerp(new Color(0.56f, 0.34f, 1f, 1f), Gold, _od);
		Tint((Graphic)(object)_haze, new Color(val4.r, val4.g, val4.b, 0.26f + 0.3f * num8 * num11));
		int num22 = (int)Math.Floor(num2 * 2.0);
		float num23 = (((num22 & 1) == 0) ? 1f : 0.62f);
		for (int k = 0; k < 2; k++)
		{
			EqScreen eqScreen = Eq[k];
			bool flag4 = false;
			for (int l = 0; l < 8; l++)
			{
				int num24 = k * 8 + l;
				float num25 = 1f - 0.45f * Mathf.Abs((float)l - 3.5f) / 3.5f;
				float num26 = (0.18f + 0.82f * Hash(num22, num24)) * num23 * num25 * (1f + 0.15f * _od);
				float num27 = EqShown[num24];
				num27 = ((num26 > num27) ? Mathf.Lerp(num27, num26, 1f - Mathf.Exp(-34f * num)) : Mathf.Max(num26, num27 - num3 * 1.5f));
				EqShown[num24] = num27;
				float num28 = Mathf.Clamp01(num27);
				if (Mathf.Abs(eqScreen.Level[l] - num28) > 0.002f)
				{
					eqScreen.Level[l] = num28;
					flag4 = true;
				}
			}
			Color val5 = Color.Lerp(new Color(1f, 0.93f, 0.62f, 1f), Color.white, _od);
			if (eqScreen.High != val5)
			{
				eqScreen.High = val5;
				flag4 = true;
			}
			if (flag4)
			{
				((Graphic)eqScreen).SetVerticesDirty();
			}
		}
		float num29 = (float)(num2 / 4.0 - Math.Floor(num2 / 4.0));
		SetRing(Ring[0], Mathf.Lerp(110f, 760f, 1f - (1f - num7) * (1f - num7)), 0.55f * Mathf.Pow(1f - num7, 1.5f) * num13);
		SetRing(Ring[1], Mathf.Lerp(220f, 1150f, 1f - (1f - num29) * (1f - num29)), 0.42f * (1f - num29) * (1f - num29) * num13);
		((Graphic)_floorStar).rectTransform.sizeDelta = new Vector2(250f + 150f * num8, 64f + 40f * num8);
		Tint((Graphic)(object)_floorStar, new Color(1f, 0.8f, 0.42f, 0.45f + 0.55f * num8));
		for (int m = 0; m < Spark.Length; m++)
		{
			float num30 = (float)((num2 / 2.0 + (double)m * 0.37) % 1.0);
			if (num30 < 0f)
			{
				num30++;
			}
			float num31 = Mathf.Sin(MathF.PI * num30);
			num31 *= num31;
			float num32 = 22f + 44f * num31;
			RectTransform rectTransform = ((Graphic)Spark[m]).rectTransform;
			rectTransform.sizeDelta = new Vector2(num32, num32);
			((Transform)rectTransform).localRotation = Quaternion.Euler(0f, 0f, 18f * num31);
			Color val6 = (((m & 1) == 0) ? new Color(1f, 0.86f, 0.55f, 1f) : new Color(0.9f, 0.8f, 1f, 1f));
			Tint((Graphic)(object)Spark[m], new Color(val6.r, val6.g, val6.b, 0.85f * num31 * num31));
		}
		_travel += num3;
		for (int n = 0; n < Mote.Length; n++)
		{
			float num33 = 0.022f + 0.03f * Hash(11, n);
			float num34 = Hash(7, n) + _travel * num33;
			num34 -= Mathf.Floor(num34);
			float num35 = 60f + 1552f * Hash(3, n) + 26f * Mathf.Sin(_travel * 0.55f + (float)n * 1.7f);
			float num36 = 961f - num34 * 1001f;
			((Graphic)Mote[n]).rectTransform.anchoredPosition = new Vector2(num35, 0f - num36);
			float num37 = Mathf.Clamp01(num34 * 6f) * Mathf.Clamp01((1f - num34) * 4f);
			Color val7 = (Color)((n % 3 == 0) ? Orange : new Color(0.8f, 0.66f, 1f, 1f));
			Tint((Graphic)(object)Mote[n], new Color(val7.r, val7.g, val7.b, num37 * (0.16f + 0.26f * Hash(5, n) + 0.22f * num8)));
		}
	}

	private static float YargSlider()
	{
		try
		{
			float value = ((AbstractSetting<float>)(object)SettingsManager.Settings.SongBackgroundOpacity).Value;
			return float.IsNaN(value) ? 1f : Mathf.Clamp01(value);
		}
		catch
		{
			return 1f;
		}
	}

	private static double BeatNow()
	{
		double songTime;
		try
		{
			songTime = _gm.SongTime;
		}
		catch
		{
			return _haveBeat ? _lastBeat : 0.0;
		}
		if (songTime < 0.0)
		{
			return songTime * 2.0;
		}
		try
		{
			SongChart chart = _gm.Chart;
			SyncTrack val = ((chart != null) ? chart.SyncTrack : null);
			if (val != null)
			{
				return val.GetQuarterNotePosition(songTime);
			}
		}
		catch
		{
		}
		return songTime * 2.0;
	}

	private static bool SongHasOwnBackground()
	{
		try
		{
			BackgroundManager backgroundManager = _gm.BackgroundManager;
			if ((Object)(object)backgroundManager == (Object)null || TypeField == null || SourceField == null)
			{
				return false;
			}
			int num = Convert.ToInt32(TypeField.GetValue(backgroundManager));
			int num2 = Convert.ToInt32(SourceField.GetValue(backgroundManager));
			return num != 0 && num2 == 1;
		}
		catch
		{
			return false;
		}
	}

	private static void SetRing(Image ring, float radius, float alpha)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		float num = radius * 2f * 128f / 108f;
		((Graphic)ring).rectTransform.sizeDelta = new Vector2(num, num * 0.105f);
		Tint((Graphic)(object)ring, new Color(1f, 0.7f, 0.3f, Mathf.Clamp01(alpha)));
	}

	private static void Tint(Graphic g, Color c)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		if (g.color != c)
		{
			g.color = c;
		}
	}

	private static float Hash(int a, int b)
	{
		int num = a * 374761393 + b * 668265263;
		int num2 = (num ^ ((int)((uint)(num) >> 13))) * 1274126177;
		return (float)(uint)((num2 ^ ((int)((uint)(num2) >> 16))) & 0xFFFFFF) / 16777215f;
	}

	private static void Fit()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		Transform parent = ((Transform)_root).parent;
		RectTransform val = (RectTransform)(object)((parent is RectTransform) ? parent : null);
		if (!((Object)(object)val == (Object)null))
		{
			Rect rect = val.rect;
			float num = Mathf.Max(rect.width / 1672f, rect.height / 941f);
			if (!(num <= 0f) && !Mathf.Approximately(num, _fitted))
			{
				_fitted = num;
				((Transform)_root).localScale = new Vector3(num, num, 1f);
				if ((Object)(object)_portraitPicture != (Object)null && (Object)(object)_portraitTexture != (Object)null)
				{
					// Covers the visible part of the stage (the screen, in stage units).
					Vector2 visible = rect.size / num;
					float cover = Mathf.Max(visible.x / _portraitTexture.width, visible.y / _portraitTexture.height) * 1.06f;
					_portraitPicture.sizeDelta = new Vector2(_portraitTexture.width * cover, _portraitTexture.height * cover);
				}
			}
		}
	}

	private static void Remove()
	{
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)((Component)_root).gameObject);
			// The logo may have moved to the HUD (PlaceLogo).
			if ((Object)(object)_logo != (Object)null)
			{
				Object.Destroy(((Component)_logo).gameObject);
			}
			if ((Object)(object)_haze != (Object)null)
			{
				Object.Destroy(((Component)_haze).gameObject);
			}
		}
		_root = null;
		_fitted = 0f;
	}

	private static bool Build()
	{
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Expected Obj, but got Unknown
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_0438: Unknown result type (might be due to invalid IL or missing references)
		//IL_0447: Unknown result type (might be due to invalid IL or missing references)
		//IL_0456: Unknown result type (might be due to invalid IL or missing references)
		//IL_0476: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0549: Unknown result type (might be due to invalid IL or missing references)
		Transform val = null;
		int siblingIndex = 0;
		GameObject val2 = GameObject.Find("Highways Output");
		if ((Object)(object)val2 != (Object)null && (Object)(object)val2.transform.parent != (Object)null)
		{
			val = val2.transform.parent;
			siblingIndex = val2.transform.GetSiblingIndex();
		}
		else
		{
			BackgroundManager backgroundManager = _gm.BackgroundManager;
			object? obj;
			if (!((Object)(object)backgroundManager != (Object)null) || !(VenueOutputField != null))
			{
				obj = null;
			}
			else
			{
				object? value = VenueOutputField.GetValue(backgroundManager);
				obj = ((value is Component) ? value : null);
			}
			Component val3 = (Component)obj;
			object? obj2;
			if (!((Object)(object)backgroundManager != (Object)null) || !(BackgroundImageField != null))
			{
				obj2 = null;
			}
			else
			{
				object? value2 = BackgroundImageField.GetValue(backgroundManager);
				obj2 = ((value2 is Component) ? value2 : null);
			}
			Component val4 = (Component)obj2;
			if ((Object)(object)val3 != (Object)null && (Object)(object)val3.transform.parent != (Object)null)
			{
				val = val3.transform.parent;
				siblingIndex = val3.transform.GetSiblingIndex() + 1;
			}
			else if ((Object)(object)val4 != (Object)null && (Object)(object)val4.transform.parent != (Object)null && (Object)(object)val4.transform.parent.parent != (Object)null)
			{
				val = val4.transform.parent.parent;
				siblingIndex = val4.transform.parent.GetSiblingIndex() + 1;
			}
		}
		if ((Object)(object)val == (Object)null)
		{
			if (!_warned)
			{
				_warned = true;
				Plugin.Log.LogWarning((object)"The stage background can't find where YARG draws its backgrounds - it stays off for this song.");
			}
			return false;
		}
		GameObject val5 = new GameObject("Festival Stage (Claude Strife - X)", new Type[1] { typeof(RectTransform) })
		{
			layer = ((Component)val).gameObject.layer
		};
		_root = (RectTransform)val5.transform;
		((Transform)_root).SetParent(val, false);
		((Transform)_root).SetSiblingIndex(siblingIndex);
		RectTransform root = _root;
		Vector2 anchorMin = (_root.anchorMax = new Vector2(0.5f, 0.5f));
		root.anchorMin = anchorMin;
		_root.pivot = new Vector2(0.5f, 0.5f);
		_root.anchoredPosition = Vector2.zero;
		_root.sizeDelta = new Vector2(1672f, 941f);
		val5.AddComponent<Canvas>();
		_group = val5.AddComponent<CanvasGroup>();
		_group.blocksRaycasts = false;
		_group.interactable = false;
		_group.alpha = 0f;
		_fitted = 0f;
		((Graphic)Whole("Picture", "stage")).color = Color.white;
		_dim = Box("Brightness", 0f, 0f, 1672f, 941f, new Color(0.02f, 0.01f, 0.06f, 0.3f));
		_cool = Whole("Violet Lights", "stage_cool");
		_warm = Whole("Orange Lights", "stage_warm");
		_haze = Pic("Logo Glow", "glow", 836f, 204f, 980f, 470f);
		for (int i = 0; i < 4; i++)
		{
			Beam[i] = Pic("Spotlight Beam", "stage_beam", LampAt[i].x, LampAt[i].y, 250f, 640f);
			((Graphic)Beam[i]).rectTransform.pivot = new Vector2(0.5f, 1f);
			((Graphic)Beam[i]).rectTransform.anchoredPosition = new Vector2(LampAt[i].x, 0f - LampAt[i].y);
		}
		for (int j = 0; j < 6; j++)
		{
			Flare[j] = Pic("Lamp Flare", "glow", FlareAt[j].x, FlareAt[j].y, 120f, 120f);
		}
		Eq[0] = MakeScreen("Left Screen", new Vector2(94f, 607f), new Vector2(196f, 622f), new Vector2(145f, 363f), new Vector2(236f, 393f));
		Eq[1] = MakeScreen("Right Screen", new Vector2(1479f, 622f), new Vector2(1579f, 608f), new Vector2(1438f, 394f), new Vector2(1530f, 362f));
		for (int k = 0; k < 2; k++)
		{
			Ring[k] = Pic("Floor Ring", "stage_ring", 836f, 815f, 200f, 20f);
		}
		_floorStar = Pic("Floor Star", "stage_spark", 836f, 813f, 250f, 64f);
		_logo = Pic("Logo", "logo", 836f, 200f, 354f, 194.84468f);
		_logo.preserveAspect = true;
		((Graphic)_logo).color = Color.white;
		for (int l = 0; l < Spark.Length; l++)
		{
			Spark[l] = Pic("Sparkle", "stage_spark", SparkAt[l].x, SparkAt[l].y, 30f, 30f);
		}
		for (int m = 0; m < Mote.Length; m++)
		{
			float num = 7f + 13f * Hash(9, m);
			Mote[m] = Pic("Dust", "glow", 0f, 0f, num, num);
		}
		for (int n = 0; n < EqShown.Length; n++)
		{
			EqShown[n] = 0f;
		}
		// iOS port, portrait: a picture of the stage made for an upright screen covers the wide
		// one (blown up to fill a tall screen, the wide picture would be blurry).
		_portraitPicture = null;
		if (Screen.height > Screen.width)
		{
			_portraitTexture ??= Resources.Load<Texture2D>("Festival/stage_portrait");
			if ((Object)(object)_portraitTexture != (Object)null)
			{
				_portraitPicture = Node("Portrait Picture");
				_portraitPicture.anchorMin = _portraitPicture.anchorMax = new Vector2(0.5f, 0.5f);
				_portraitPicture.pivot = new Vector2(0.5f, 0.5f);
				_portraitPicture.anchoredPosition = Vector2.zero;
				RawImage picture = ((Component)_portraitPicture).gameObject.AddComponent<RawImage>();
				picture.texture = (Texture)(object)_portraitTexture;
				((Graphic)picture).raycastTarget = false;
			}
		}
		((Component)_dim).transform.SetAsLastSibling();
		Plugin.Log.LogInfo((object)("Stage background on (under \"" + ((Object)val).name + "\", place " + siblingIndex + ")"));
		return true;
	}

	private static RectTransform Node(string name)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Expected Obj, but got Unknown
		RectTransform val = (RectTransform)new GameObject(name, new Type[1] { typeof(RectTransform) })
		{
			layer = ((Component)_root).gameObject.layer
		}.transform;
		((Transform)val).SetParent((Transform)(object)_root, false);
		Vector2 anchorMin = (val.anchorMax = new Vector2(0f, 1f));
		val.anchorMin = anchorMin;
		val.pivot = new Vector2(0.5f, 0.5f);
		return val;
	}

	private static RawImage Whole(string name, string picture)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Node(name);
		val.anchorMin = Vector2.zero;
		val.anchorMax = Vector2.one;
		Vector2 offsetMin = (val.offsetMax = Vector2.zero);
		val.offsetMin = offsetMin;
		RawImage val2 = ((Component)val).gameObject.AddComponent<RawImage>();
		val2.texture = (Texture)(object)Gfx.Texture(picture);
		((Graphic)val2).raycastTarget = false;
		return val2;
	}

	/// <summary>
	/// iOS port: the bouncing YARG FESTIVAL logo goes in the space right of the highway, bottom
	/// right (see Hud.LogoSpot), instead of over the top of the highway.
	/// </summary>
	private static void PlaceLogo()
	{
		if (!Hud.LogoSpot(out var parent, out var target, out float targetWidth))
		{
			return;
		}

		// A new stage (a new song): the previous song's logo goes, and the intro starts over.
		if (_movedLogo != _logo)
		{
			if ((Object)(object)_movedLogo != (Object)null && _movedLogo != _logo)
			{
				Object.Destroy(((Component)_movedLogo).gameObject);
			}
			if ((Object)(object)_movedHaze != (Object)null && _movedHaze != _haze)
			{
				Object.Destroy(((Component)_movedHaze).gameObject);
			}
			_movedLogo = _logo;
			_movedHaze = _haze;
			_logoIntroStart = Time.unscaledTime;
			foreach (var image in new[] { _haze, _logo })
			{
				var rect = ((Graphic)image).rectTransform;
				rect.SetParent(parent, false);
				rect.SetAsFirstSibling();
				rect.anchorMin = rect.anchorMax = Vector2.zero;
				rect.pivot = new Vector2(0.5f, 0.5f);
			}
		}

		// Intro: big in the middle of the screen, then it glides to its spot bottom right. It
		// waits in the middle until the highway is on screen (and its spot is known).
		var canvas = parent as RectTransform;
		// Start: bottom centre, at the height of its spot. The moment the highway appears it
		// heads for its spot (quick ease-out) so the highway never touches it, then eases into
		// the exact spot once the highway has settled.
		Vector2 middle = new Vector2(canvas != null ? canvas.rect.width / 2f : 0f, Hud.LOGO_START_Y);
		float middleWidth = canvas != null ? Mathf.Min(canvas.rect.width * 0.3f, 640f) : targetWidth;
		if (float.IsNaN(target.x))
		{
			_logoIntroStart = Time.unscaledTime;
			_logoPos = middle;
			_logoWidth = middleWidth;
		}
		else
		{
			float t = Mathf.Clamp01((Time.unscaledTime - _logoIntroStart) / LOGO_GLIDE);
			t = 1f - Mathf.Pow(1f - t, 3f);
			var glide = Vector2.Lerp(middle, target, t);
			float glideWidth = Mathf.Lerp(middleWidth, targetWidth, t);
			// After the glide, follow the (corrected) spot smoothly.
			float follow = t >= 1f ? 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime) : 1f;
			_logoPos = Vector2.Lerp(_logoPos, glide, follow);
			_logoWidth = Mathf.Lerp(_logoWidth, glideWidth, follow);
		}
		var centre = _logoPos;
		float width = _logoWidth;

		// Portrait: a faint backdrop in the middle of the screen, above the highway.
		bool portrait = Screen.height > Screen.width;
		if (portrait && canvas != null)
		{
			// Small, in the free space right of the song card (under the pause button).
			if (!float.IsNaN(Hud.PortraitCardRight))
			{
				float right = canvas.rect.width - PORTRAIT_LOGO_MARGIN;
				width = Mathf.Max(60f, (right - Hud.PortraitCardRight - PORTRAIT_LOGO_MARGIN) * 0.9f);
				centre = new Vector2((Hud.PortraitCardRight + right) / 2f, Hud.PortraitCardCentreY);
			}
			else
			{
				centre = new Vector2(canvas.rect.width / 2f, canvas.rect.height * PORTRAIT_LOGO_Y);
				width = canvas.rect.width * PORTRAIT_LOGO_WIDTH;
			}
			_logoPos = centre;
			_logoWidth = width;
		}
		foreach (var image in new[] { _haze, _logo })
		{
			if (!((Component)image).TryGetComponent<CanvasGroup>(out var group))
			{
				group = ((Component)image).gameObject.AddComponent<CanvasGroup>();
			}
			group.alpha = portrait ? PORTRAIT_LOGO_ALPHA : 1f;
			group.blocksRaycasts = false;
			group.interactable = false;
		}

		foreach (var image in new[] { _haze, _logo })
		{
			((Graphic)image).rectTransform.anchoredPosition = centre;
		}
		((Graphic)_logo).rectTransform.sizeDelta = new Vector2(width, width / 1.8168317f);
		((Graphic)_haze).rectTransform.sizeDelta = new Vector2(width * 2.7f, width * 1.33f);
	}

	private const float LOGO_HOLD = 0f;
	private const float PORTRAIT_LOGO_Y = 0.6f;
	private const float PORTRAIT_LOGO_WIDTH = 0.8f;
	private const float PORTRAIT_LOGO_ALPHA = 1f;
	private const float PORTRAIT_LOGO_MARGIN = 24f;
	private const float LOGO_GLIDE = 0.3f;
	private static Vector2 _logoPos;
	private static float _logoWidth;
	private static Image _movedLogo;
	private static Image _movedHaze;
	private static float _logoIntroStart;

	private static Image Pic(string name, string picture, float cx, float cy, float w, float h)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Node(name);
		val.anchoredPosition = new Vector2(cx, 0f - cy);
		val.sizeDelta = new Vector2(w, h);
		Image val2 = ((Component)val).gameObject.AddComponent<Image>();
		val2.sprite = Gfx.Get(picture);
		((Graphic)val2).raycastTarget = false;
		((Graphic)val2).color = Color.clear;
		return val2;
	}

	private static Image Box(string name, float x, float y, float w, float h, Color c)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Node(name);
		val.pivot = new Vector2(0f, 1f);
		val.anchoredPosition = new Vector2(x, 0f - y);
		val.sizeDelta = new Vector2(w, h);
		Image val2 = ((Component)val).gameObject.AddComponent<Image>();
		((Graphic)val2).raycastTarget = false;
		((Graphic)val2).color = c;
		return val2;
	}

	private static EqScreen MakeScreen(string name, Vector2 bl, Vector2 br, Vector2 tl, Vector2 tr)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = Node(name);
		val.anchorMin = Vector2.zero;
		val.anchorMax = Vector2.one;
		Vector2 offsetMin = (val.offsetMax = Vector2.zero);
		val.offsetMin = offsetMin;
		val.pivot = new Vector2(0f, 1f);
		EqScreen eqScreen = ((Component)val).gameObject.AddComponent<EqScreen>();
		((Graphic)eqScreen).raycastTarget = false;
		eqScreen.BL = new Vector2(bl.x, 0f - bl.y);
		eqScreen.BR = new Vector2(br.x, 0f - br.y);
		eqScreen.TL = new Vector2(tl.x, 0f - tl.y);
		eqScreen.TR = new Vector2(tr.x, 0f - tr.y);
		((Graphic)eqScreen).SetVerticesDirty();
		return eqScreen;
	}

	static Stage()
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
	}
}
}
