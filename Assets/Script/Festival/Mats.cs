using UnityEngine;

namespace ClaudeStrife.FestivalSkin
{
internal static class Mats
{
	public static Material Solid;

	public static Material Blend;

	public static Material Add;

	public static bool Linear;

	private static float _nextTry;

	private static int _tries;

	private static bool _hasBaseColor;

	private static bool _hasColor;

	private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private const string SHADER = "YargParticlesUnlit";

	public static bool Ready
	{
		get
		{
			if ((Object)(object)Solid == (Object)null && _tries < 20 && Time.unscaledTime >= _nextTry)
			{
				Init();
			}
			return (Object)(object)Solid != (Object)null;
		}
	}

	private static void Init()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Invalid comparison between Unknown and I4
		_nextTry = Time.unscaledTime + 1f;
		_tries++;
		Linear = (int)QualitySettings.activeColorSpace == 1;
		Shader val = Shader.Find("YargParticlesUnlit");
		if ((Object)(object)val == (Object)null)
		{
			Shader[] array = Resources.FindObjectsOfTypeAll<Shader>();
			foreach (Shader val2 in array)
			{
				if ((Object)(object)val2 != (Object)null && ((Object)val2).name == "YargParticlesUnlit")
				{
					val = val2;
					break;
				}
			}
		}
		if ((Object)(object)val == (Object)null)
		{
			if (_tries == 20)
			{
				Plugin.Log.LogWarning((object)"Couldn't find YARG's flat shader (YargParticlesUnlit) - the Festival notes and strike line stay off (YARG's own look is used).");
			}
			return;
		}
		_hasBaseColor = val.FindPropertyIndex("_BaseColor") >= 0;
		_hasColor = val.FindPropertyIndex("_Color") >= 0;
		Solid = Make(val, 1, 0, 1, 2450, seeThrough: false);
		Blend = Make(val, 5, 10, 0, 3050, seeThrough: true);
		Add = Make(val, 5, 1, 0, 3100, seeThrough: true);
		Plugin.Log.LogInfo((object)("Shapes are drawn with \"" + ((Object)val).name + "\" (" + val.passCount + " passes, " + (Linear ? "linear" : "gamma") + " colours, tint: " + (_hasBaseColor ? "_BaseColor" : (_hasColor ? "_Color" : "none")) + ", supported: " + val.isSupported + ")"));
	}

	private static void Set(Material m, string name, float value)
	{
		if (m.HasProperty(name))
		{
			m.SetFloat(name, value);
		}
	}

	private static Material Make(Shader sh, int src, int dst, int zwrite, int queue, bool seeThrough)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Expected Obj, but got Unknown
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		Material val = new Material(sh)
		{
			hideFlags = (HideFlags)61
		};
		string[] shaderKeywords = val.shaderKeywords;
		foreach (string text in shaderKeywords)
		{
			val.DisableKeyword(text);
		}
		Set(val, "_Surface", seeThrough ? 1f : 0f);
		Set(val, "_Blend", 0f);
		Set(val, "_BlendOp", 0f);
		Set(val, "_SrcBlend", src);
		Set(val, "_DstBlend", dst);
		Set(val, "_SrcBlendAlpha", 1f);
		Set(val, "_DstBlendAlpha", seeThrough ? 10f : 0f);
		Set(val, "_ZWrite", zwrite);
		Set(val, "_Cull", 0f);
		Set(val, "_AlphaClip", 0f);
		Set(val, "_AlphaToMask", 0f);
		Set(val, "_ColorMode", 0f);
		Set(val, "_SoftParticlesEnabled", 0f);
		Set(val, "_CameraFadingEnabled", 0f);
		Set(val, "_DistortionEnabled", 0f);
		Set(val, "_DistortionBlend", 0f);
		Set(val, "_DistortionStrength", 0f);
		Set(val, "_DistortionStrengthScaled", 0f);
		if (val.HasProperty("_SoftParticleFadeParams"))
		{
			val.SetVector("_SoftParticleFadeParams", Vector4.zero);
		}
		if (val.HasProperty("_CameraFadeParams"))
		{
			val.SetVector("_CameraFadeParams", new Vector4(0f, 1000000f, 0f, 0f));
		}
		if (val.HasProperty("_BaseMap"))
		{
			val.SetTexture("_BaseMap", (Texture)(object)Texture2D.whiteTexture);
		}
		if (val.HasProperty("_MainTex"))
		{
			val.SetTexture("_MainTex", (Texture)(object)Texture2D.whiteTexture);
		}
		if (val.HasProperty("_EmissionColor"))
		{
			val.SetColor("_EmissionColor", Color.black);
		}
		val.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		val.SetOverrideTag("RenderType", seeThrough ? "Transparent" : "Opaque");
		val.renderQueue = queue;
		Tint(val, Color.white);
		return val;
	}

	public static Material Own(Material shared)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Expected Obj, but got Unknown
		return new Material(shared)
		{
			hideFlags = (HideFlags)61
		};
	}

	public static void Tint(Material m, Color c)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)m == (Object)null))
		{
			if (_hasBaseColor)
			{
				m.SetColor(BaseColorId, c);
			}
			if (_hasColor)
			{
				m.SetColor(ColorId, c);
			}
		}
	}

	public static Color V(Color c)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		if (!Linear)
		{
			return c;
		}
		return c.linear;
	}
}
}
