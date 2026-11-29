using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using YARG.Gameplay.Visuals;
using YARG.Helpers.Authoring;
using YARG.Themes;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class FestivalFret : SkinPart
{
	private Material _rim;

	private Material _fill;

	private Material _glow;

	private Material _beam;

	private Transform _glowT;

	private Transform _beamT;

	private Color _color;

	public float Pressed;

	public bool Sustained;

	private float _flash;

	private float _fillShown;

	private float _glowShown;

	private Material _ringMat;

	private Material _arrowMat;

	private Transform _ringT;

	private Transform _arrowT;

	private float _burst;

	private const int SPARKS = 18;

	private readonly Transform[] _spark = new Transform[18];

	private readonly Vector3[] _vel = new Vector3[18];

	private readonly float[] _life = new float[18];

	private readonly float[] _lifeMax = new float[18];

	private int _nextSpark;

	private float _sustainSparkWait;

	private const float SUSTAIN_SPARK_EVERY = 0.035f;

	private static Material _sparkMat;

	private readonly List<Renderer> _effects = new List<Renderer>();

	private readonly List<Light> _lights = new List<Light>();

	private static readonly FieldRef<Fret, Color> TopColor = AccessTools.FieldRefAccess<Fret, Color>("_originalUnityTopColor");

	private static readonly Color BeamBlue = new Color(0.42f, 0.78f, 1f, 1f);

	public void Build(Fret fret)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Unknown result type (might be due to invalid IL or missing references)
		if (Active || !Mats.Ready)
		{
			return;
		}
		ThemeFret themeBind = fret.ThemeBind;
		if ((Object)(object)themeBind == (Object)null)
		{
			return;
		}
		_color = TopColor.Invoke(fret);
		_color.a = 1f;
		List<Transform> list = new List<Transform>();
		EffectGroup[] array = new EffectGroup[6] { themeBind.HitEffect, themeBind.OpenHitEffect, themeBind.MissEffect, themeBind.OpenMissEffect, themeBind.SustainEffect, themeBind.PressedEffect };
		foreach (EffectGroup val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				list.Add(((Component)val).transform);
			}
		}
		Renderer[] componentsInChildren = ((Component)themeBind).GetComponentsInChildren<Renderer>(true);
		foreach (Renderer r in componentsInChildren)
		{
			if (list.Any((Transform e) => ((Component)r).transform.IsChildOf(e)))
			{
				_effects.Add(r);
			}
			else if (r is MeshRenderer || r is SkinnedMeshRenderer)
			{
				Originals.Add(r);
			}
		}
		Light[] componentsInChildren2 = ((Component)themeBind).GetComponentsInChildren<Light>(true);
		foreach (Light item in componentsInChildren2)
		{
			_lights.Add(item);
		}
		_glow = Mats.Own(Mats.Add);
		_fill = Mats.Own(Mats.Blend);
		_rim = Mats.Own(Mats.Solid);
		_beam = Mats.Own(Mats.Add);
		_glowT = ((Component)AddPiece("Festival Fret Glow", Shapes.Glow(0.36f, 0.09f, 0.09f, Color.white, 1f), _glow, new Vector3(0f, 0.003f, 0f))).transform;
		AddPiece("Festival Fret Inside", Shapes.Pad(0.34f, 0.07f), _fill, new Vector3(0f, 0.005f, 0f));
		AddPiece("Festival Fret Rim", Shapes.PadRim(0.37f, 0.095f, 0.014f), _rim, new Vector3(0f, 0.007f, 0f));
		_beamT = ((Component)AddPiece("Festival Hit Beam", Shapes.Beam(0.34f, 1f), _beam, new Vector3(0f, 0.01f, 0f))).transform;
		_ringMat = Mats.Own(Mats.Add);
		_arrowMat = Mats.Own(Mats.Add);
		_ringT = ((Component)AddPiece("Festival Burst Ring", Shapes.Ring(0.3f, 0.07f, 0.05f), _ringMat, new Vector3(0f, 0.009f, 0f), listed: false)).transform;
		_arrowT = ((Component)AddPiece("Festival Burst Arrow", Shapes.Arrow(0.2f, 0.26f), _arrowMat, new Vector3(0f, 0.02f, 0.02f), listed: false)).transform;
		((Component)_ringT).gameObject.SetActive(false);
		((Component)_arrowT).gameObject.SetActive(false);
		if ((Object)(object)_sparkMat == (Object)null)
		{
			_sparkMat = Mats.Own(Mats.Add);
			Mats.Tint(_sparkMat, new Color(0.55f, 0.85f, 1.25f, 1f));
		}
		Mesh mesh = Shapes.Spark(0.013f, 0.085f);
		for (int num = 0; num < 18; num++)
		{
			MeshRenderer val2 = AddPiece("Festival Spark", mesh, _sparkMat, Vector3.zero, listed: false);
			((Component)val2).gameObject.SetActive(false);
			_spark[num] = ((Component)val2).transform;
		}
		Active = true;
		Apply();
		Paint();
	}

	public void Hit()
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		if (!On)
		{
			return;
		}
		_flash = 1f;
		for (int i = 0; i < 5; i++)
		{
			int nextSpark = _nextSpark;
			_nextSpark = (_nextSpark + 1) % 18;
			if (!((Object)(object)_spark[nextSpark] == (Object)null))
			{
				float num = Random.Range(-1f, 1f);
				_vel[nextSpark] = new Vector3(num * Random.Range(0.5f, 1.3f), Random.Range(0.9f, 2f), Random.Range(-0.15f, 0.25f));
				_lifeMax[nextSpark] = (_life[nextSpark] = Random.Range(0.16f, 0.3f));
				_spark[nextSpark].localPosition = new Vector3(Random.Range(-0.14f, 0.14f), 0.03f, Random.Range(-0.02f, 0.02f));
				((Component)_spark[nextSpark]).gameObject.SetActive(true);
			}
		}
	}

	public void Burst()
	{
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		if (!On)
		{
			return;
		}
		_flash = 1f;
		_burst = 1f;
		if ((Object)(object)_ringT != (Object)null)
		{
			((Component)_ringT).gameObject.SetActive(true);
		}
		if ((Object)(object)_arrowT != (Object)null)
		{
			((Component)_arrowT).gameObject.SetActive(true);
		}
		for (int i = 0; i < 11; i++)
		{
			int nextSpark = _nextSpark;
			_nextSpark = (_nextSpark + 1) % 18;
			if (!((Object)(object)_spark[nextSpark] == (Object)null))
			{
				float num = Random.Range(-1f, 1f);
				_vel[nextSpark] = new Vector3(num * Random.Range(0.9f, 2.4f), Random.Range(1.1f, 2.9f), Random.Range(-0.3f, 0.5f));
				_lifeMax[nextSpark] = (_life[nextSpark] = Random.Range(0.22f, 0.42f));
				_spark[nextSpark].localPosition = new Vector3(Random.Range(-0.15f, 0.15f), 0.03f, Random.Range(-0.03f, 0.03f));
				((Component)_spark[nextSpark]).gameObject.SetActive(true);
			}
		}
		PaintBurst();
	}

	private void PaintBurst()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		float num = 1f - _burst;
		float num2 = 1f - (1f - num) * (1f - num);
		Color c = Color.Lerp(Color.white, _color, Mathf.Clamp01(num * 1.8f));
		c.a = Mathf.Clamp01(_burst * 1.2f) * 0.95f;
		Mats.Tint(_ringMat, c);
		_ringT.localScale = new Vector3(1f + 1.6f * num2, 1f, 1f + 6f * num2);
		Color c2 = Color.Lerp(new Color(1.25f, 1.25f, 1.25f, 1f), _color, 0.3f);
		c2.a = Mathf.Clamp01(_burst * 1.5f);
		Mats.Tint(_arrowMat, c2);
		float num3 = 1f + 1f * num2;
		_arrowT.localScale = new Vector3(num3, 1f, num3);
		_arrowT.localPosition = new Vector3(0f, 0.02f + 0.12f * num2, 0.02f + 0.16f * num2);
	}

	private void EndBurst()
	{
		_burst = 0f;
		if ((Object)(object)_ringT != (Object)null)
		{
			((Component)_ringT).gameObject.SetActive(false);
		}
		if ((Object)(object)_arrowT != (Object)null)
		{
			((Component)_arrowT).gameObject.SetActive(false);
		}
	}

	public override void Apply()
	{
		base.Apply();
		bool flag = On;
		foreach (Renderer effect in _effects)
		{
			if ((Object)(object)effect != (Object)null)
			{
				effect.enabled = !flag;
			}
		}
		foreach (Light light in _lights)
		{
			if ((Object)(object)light != (Object)null)
			{
				((Behaviour)light).enabled = !flag;
			}
		}
		if (flag)
		{
			return;
		}
		EndBurst();
		for (int i = 0; i < 18; i++)
		{
			_life[i] = 0f;
			if ((Object)(object)_spark[i] != (Object)null)
			{
				((Component)_spark[i]).gameObject.SetActive(false);
			}
		}
	}

	private void Paint()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		float num = Mathf.Max(Pressed, Sustained ? 1f : 0f);
		float num2 = Mathf.Clamp01(0.1f + 0.42f * num + 0.9f * _flash);
		float deltaTime = Time.deltaTime;
		_fillShown = Mathf.Lerp(_fillShown, num2, 1f - Mathf.Exp(-40f * deltaTime));
		float num3 = 0.3f + 0.35f * num + 0.9f * _flash;
		_glowShown = Mathf.Lerp(_glowShown, num3, 1f - Mathf.Exp(-40f * deltaTime));
		Color val = Color.Lerp(SkinPart.Dark(_color, 0.16f), _color, _fillShown);
		val = Color.Lerp(val, Color.white, 0.55f * _flash);
		val.a = 0.88f;
		Mats.Tint(_fill, val);
		Color val2 = Color.Lerp(_color, Color.white, 0.25f + 0.5f * _flash);
		float num4 = 1.15f + 0.6f * _flash;
		Mats.Tint(_rim, new Color(val2.r * num4, val2.g * num4, val2.b * num4, 1f));
		Color color = _color;
		color.a = Mathf.Clamp01(_glowShown);
		Mats.Tint(_glow, color);
		float num5 = 1f + 0.55f * (1f - _flash) * Mathf.Clamp01(_flash * 6f) + 0.25f * _flash;
		_glowT.localScale = new Vector3(1f + 0.25f * _flash + 0.1f * num, 1f, num5 + 0.8f * _flash);
		float num6 = Mathf.Max(_flash, Sustained ? (0.3f + 0.08f * Mathf.Sin(Time.time * 38f)) : 0f);
		Color c = Color.Lerp(BeamBlue, Color.white, 0.35f * _flash);
		c.a = Mathf.Clamp01(num6) * 0.85f;
		Mats.Tint(_beam, c);
		_beamT.localScale = new Vector3(0.75f + 0.25f * num6, 0.35f + 0.85f * Mathf.Sqrt(Mathf.Clamp01(num6)), 1f);
	}

	private void Update()
	{
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		if (!On)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		_flash = Mathf.Max(0f, _flash - deltaTime * 4.5f);
		Paint();
		if (_burst > 0f)
		{
			_burst -= deltaTime * 3.1f;
			if (_burst <= 0f)
			{
				EndBurst();
			}
			else
			{
				PaintBurst();
			}
		}
		// iOS port: a held note keeps sparking (a few sparks at a time) along with its glow.
		if (Sustained && On)
		{
			_sustainSparkWait -= deltaTime;
			if (_sustainSparkWait <= 0f)
			{
				_sustainSparkWait = SUSTAIN_SPARK_EVERY;
				int next = _nextSpark;
				_nextSpark = (_nextSpark + 1) % 18;
				if ((Object)(object)_spark[next] != (Object)null)
				{
					float side = Random.Range(-1f, 1f);
					_vel[next] = new Vector3(side * Random.Range(0.4f, 1.1f), Random.Range(0.8f, 1.7f), Random.Range(-0.1f, 0.2f));
					_lifeMax[next] = (_life[next] = Random.Range(0.14f, 0.26f));
					_spark[next].localPosition = new Vector3(Random.Range(-0.12f, 0.12f), 0.03f, Random.Range(-0.02f, 0.02f));
					((Component)_spark[next]).gameObject.SetActive(true);
				}
			}
		}
		else
		{
			_sustainSparkWait = 0f;
		}
		for (int i = 0; i < 18; i++)
		{
			if (!(_life[i] <= 0f) && !((Object)(object)_spark[i] == (Object)null))
			{
				_life[i] -= deltaTime;
				if (_life[i] <= 0f)
				{
					((Component)_spark[i]).gameObject.SetActive(false);
					continue;
				}
				Transform obj = _spark[i];
				ref Vector3 reference = ref _vel[i];
				reference *= Mathf.Exp(-3.5f * deltaTime);
				_vel[i].y -= 2.2f * deltaTime;
				obj.localPosition += _vel[i] * deltaTime;
				float num = Mathf.Atan2(0f - _vel[i].x, _vel[i].y) * 57.29578f;
				obj.localRotation = Quaternion.Euler(0f, 0f, num);
				float num2 = _life[i] / _lifeMax[i];
				obj.localScale = new Vector3(1f, 0.35f + 0.65f * num2, 1f);
			}
		}
	}

	static FestivalFret()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
	}
}
}
