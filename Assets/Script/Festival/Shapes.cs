using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClaudeStrife.FestivalSkin
{
internal static class Shapes
{
	private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

	private static readonly MeshMaker M = new MeshMaker();

	private static readonly float[] NearGain = new float[6] { 1.15f, 0.86f, 0.66f, 0.74f, 0.95f, 1.2f };

	private static readonly float[] NearWhite = new float[6] { 0.38f, 0f, 0f, 0f, 0.06f, 0.28f };

	private static readonly float[] FarGain = new float[6] { 1.1f, 0.95f, 1f, 1.25f, 1.3f, 1.2f };

	private static readonly float[] FarWhite = new float[6] { 0.32f, 0f, 0.06f, 0.32f, 0.45f, 0.28f };

	private static string Key(string what, Color c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		Color32 val = (Color32)(c);
		return what + val.r + "," + val.g + "," + val.b + "," + val.a + ((c.maxColorComponent > 1f) ? ("h" + c.maxColorComponent.ToString("0.00")) : "");
	}

	private static List<Vector2> Pill(float w, float d, float inset, float mark)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		float num = d / 2f;
		float num2 = Mathf.Max(0f, w / 2f - num);
		float num3 = Mathf.Max(0.0006f, num - inset);
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i <= 6; i++)
		{
			float num4 = (-90f + 180f * (float)i / 6f) * (MathF.PI / 180f);
			list.Add(new Vector2(num2 + Mathf.Cos(num4) * num3, Mathf.Sin(num4) * num3));
		}
		list.Add(new Vector2(mark, num3));
		list.Add(new Vector2(0f - mark, num3));
		for (int j = 0; j <= 6; j++)
		{
			float num5 = (90f + 180f * (float)j / 6f) * (MathF.PI / 180f);
			list.Add(new Vector2(0f - num2 + Mathf.Cos(num5) * num3, Mathf.Sin(num5) * num3));
		}
		list.Add(new Vector2(0f - mark, 0f - num3));
		list.Add(new Vector2(mark, 0f - num3));
		return list;
	}

	private static Color GemColor(Color c, int level, bool far, bool strip)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		float num = (far ? FarGain[level] : NearGain[level]);
		float num2 = (far ? FarWhite[level] : NearWhite[level]);
		if (strip)
		{
			num *= 0.26f;
			num2 *= 0.25f;
		}
		return Color.Lerp(new Color(c.r * num, c.g * num, c.b * num, 1f), new Color(1.08f, 1.08f, 1.08f, 1f), num2);
	}

	public static Mesh Gem(float w, float d, float h, Color c, bool hopo)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		string text = Key("gem" + w + "," + d + "," + h + (hopo ? "H" : "N"), c);
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		float num = d / 2f;
		float num2 = Mathf.Max(0f, w / 2f - num);
		float num3 = (hopo ? Mathf.Min(num2 * 0.7f, w * 0.17f) : (num2 * 0.5f));
		List<Vector2>[] array = new List<Vector2>[6];
		float[] array2 = new float[6];
		for (int i = 0; i <= 5; i++)
		{
			float num4 = (float)i / 5f * 90f * (MathF.PI / 180f);
			array[i] = Pill(w, d, num * (1f - Mathf.Cos(num4)), num3);
			array2[i] = h * Mathf.Sin(num4);
		}
		M.Clear();
		int count = array[0].Count;
		for (int j = 0; j < 5; j++)
		{
			for (int k = 0; k < count; k++)
			{
				int index = (k + 1) % count;
				Vector2 val = array[j][k];
				Vector2 val2 = array[j][index];
				Vector2 val3 = array[j + 1][k];
				Vector2 val4 = array[j + 1][index];
				bool strip = hopo && Mathf.Abs((val.x + val2.x) * 0.5f) < num3 * 0.98f && Mathf.Abs(val.x - val2.x) > 0.001f;
				bool far = (val.y + val2.y) * 0.5f >= 0f;
				M.Quad(new Vector3(val.x, array2[j], val.y), new Vector3(val2.x, array2[j], val2.y), new Vector3(val4.x, array2[j + 1], val4.y), new Vector3(val3.x, array2[j + 1], val3.y), GemColor(c, j, far, strip), GemColor(c, j, far, strip), GemColor(c, j + 1, far, strip), GemColor(c, j + 1, far, strip));
			}
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh Glow(float w, float d, float spread, Color c, float alpha)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		string text = Key("glow" + w + "," + d + "," + spread + "," + alpha, c);
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		List<Vector2> list = Pill(w, d, 0f, w * 0.2f);
		List<Vector2> list2 = Pill(w + 2f * spread, d + 2f * spread, 0f, w * 0.2f);
		Color val = new Color(c.r, c.g, c.b, alpha);
		Color val2 = new Color(c.r, c.g, c.b, 0f);
		M.Clear();
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			int index = (i + 1) % count;
			M.Tri(Vector3.zero, new Vector3(list[i].x, 0f, list[i].y), new Vector3(list[index].x, 0f, list[index].y), val, val, val);
			M.Quad(new Vector3(list[i].x, 0f, list[i].y), new Vector3(list[index].x, 0f, list[index].y), new Vector3(list2[index].x, 0f, list2[index].y), new Vector3(list2[i].x, 0f, list2[i].y), val, val, val2, val2);
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh Pad(float w, float d)
	{
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		string text = "pad" + w + "," + d;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		List<Vector2> list = Pill(w, d, 0f, w * 0.2f);
		M.Clear();
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			int index = (i + 1) % count;
			M.Tri(Vector3.zero, new Vector3(list[i].x, 0f, list[i].y), new Vector3(list[index].x, 0f, list[index].y), Color.white, Color.white, Color.white);
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh PadRim(float w, float d, float thick)
	{
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		string text = "rim" + w + "," + d + "," + thick;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		List<Vector2> list = Pill(w, d, 0f, w * 0.2f);
		List<Vector2> list2 = Pill(w, d, thick, w * 0.2f);
		M.Clear();
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			int index = (i + 1) % count;
			M.Quad(new Vector3(list[i].x, 0f, list[i].y), new Vector3(list[index].x, 0f, list[index].y), new Vector3(list2[index].x, 0f, list2[index].y), new Vector3(list2[i].x, 0f, list2[i].y), Color.white);
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh Beam(float w, float h)
	{
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		string text = "beam" + w + "," + h;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		float[] array = new float[4]
		{
			(0f - w) / 2f,
			(0f - w) * 0.28f,
			w * 0.28f,
			w / 2f
		};
		float[] array2 = new float[4] { 0f, 1f, 1f, 0f };
		float[] array3 = new float[4]
		{
			0f,
			h * 0.18f,
			h * 0.55f,
			h
		};
		float[] array4 = new float[4] { 1f, 0.75f, 0.3f, 0f };
		M.Clear();
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				M.Quad(new Vector3(array[j], array3[i], 0f), new Vector3(array[j + 1], array3[i], 0f), new Vector3(array[j + 1], array3[i + 1], 0f), new Vector3(array[j], array3[i + 1], 0f), new Color(1f, 1f, 1f, array2[j] * array4[i]), new Color(1f, 1f, 1f, array2[j + 1] * array4[i]), new Color(1f, 1f, 1f, array2[j + 1] * array4[i + 1]), new Color(1f, 1f, 1f, array2[j] * array4[i + 1]));
			}
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh Spark(float w, float len)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		string text = "spark" + w + "," + len;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		M.Clear();
		Color val = new Color(1f, 1f, 1f, 1f);
		Color val2 = new Color(1f, 1f, 1f, 0.15f);
		M.Quad(new Vector3((0f - w) / 2f, 0f, 0f), new Vector3(w / 2f, 0f, 0f), new Vector3(w / 2f, len, 0f), new Vector3((0f - w) / 2f, len, 0f), val2, val2, val, val);
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh BoardGlow(float[] zs, float[] alphas)
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		float[] array = new float[4] { -1f, -0.8f, 0.8f, 1f };
		float[] array2 = new float[4] { 0.5f, 1f, 1f, 0.5f };
		M.Clear();
		for (int i = 0; i + 1 < zs.Length; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				M.Quad(new Vector3(array[j], 0f, zs[i]), new Vector3(array[j + 1], 0f, zs[i]), new Vector3(array[j + 1], 0f, zs[i + 1]), new Vector3(array[j], 0f, zs[i + 1]), new Color(1f, 1f, 1f, array2[j] * alphas[i]), new Color(1f, 1f, 1f, array2[j + 1] * alphas[i]), new Color(1f, 1f, 1f, array2[j + 1] * alphas[i + 1]), new Color(1f, 1f, 1f, array2[j] * alphas[i + 1]));
			}
		}
		return M.Build("Festival board glow");
	}

	public static Mesh Ring(float w, float d, float thick)
	{
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		string text = "ring" + w + "," + d + "," + thick;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		List<Vector2> list = Pill(w, d, 0f, w * 0.2f);
		List<Vector2> list2 = Pill(w + thick, d + thick, 0f, w * 0.2f);
		List<Vector2> list3 = Pill(w + 2f * thick, d + 2f * thick, 0f, w * 0.2f);
		Color val = new Color(1f, 1f, 1f, 1f);
		Color val2 = new Color(1f, 1f, 1f, 0f);
		M.Clear();
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			int index = (i + 1) % count;
			M.Quad(new Vector3(list[i].x, 0f, list[i].y), new Vector3(list[index].x, 0f, list[index].y), new Vector3(list2[index].x, 0f, list2[index].y), new Vector3(list2[i].x, 0f, list2[i].y), val2, val2, val, val);
			M.Quad(new Vector3(list2[i].x, 0f, list2[i].y), new Vector3(list2[index].x, 0f, list2[index].y), new Vector3(list3[index].x, 0f, list3[index].y), new Vector3(list3[i].x, 0f, list3[i].y), val, val, val2, val2);
		}
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh Arrow(float w, float len)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		string text = "arrow" + w + "," + len;
		if (Cache.TryGetValue(text, out var value))
		{
			return value;
		}
		float num = (0f - len) * 0.5f;
		float num2 = len * 0.12f;
		float num3 = len * 0.5f;
		Color val = new Color(1f, 1f, 1f, 1f);
		Color val2 = new Color(1f, 1f, 1f, 0.55f);
		M.Clear();
		M.Quad(new Vector3((0f - w) / 2f, 0f, num), new Vector3(w / 2f, 0f, num), new Vector3(w / 2f, 0f, num2), new Vector3((0f - w) / 2f, 0f, num2), val2, val2, val, val);
		M.Tri(new Vector3((0f - w) / 2f, 0f, num2), new Vector3(w / 2f, 0f, num2), new Vector3(0f, 0f, num3), val, val, val);
		return Cache[text] = M.Build("Festival " + text);
	}

	public static Mesh EdgeLight(float side, float near = -2.7f)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		float[,] rows = new float[9, 6]
		{
			// iOS port: in portrait the board runs on below the frets, and so does the glow.
			{ near, 0.2f, near < -2.7f ? 0.34f : 0f, 0.9f, 0.76f, 0.96f },
			{ -2f, 0.24f, 0.34f, 0.92f, 0.76f, 0.94f },
			{ -1f, 0.3f, 0.48f, 0.96f, 0.74f, 0.84f },
			{ 0.2f, 0.36f, 0.62f, 1f, 0.7f, 0.62f },
			{ 1.4f, 0.41f, 0.78f, 1f, 0.62f, 0.38f },
			{ 2.4f, 0.45f, 0.92f, 1f, 0.54f, 0.2f },
			{ 3.1f, 0.47f, 1f, 1f, 0.5f, 0.14f },
			{ 3.42f, 0.47f, 0.92f, 1f, 0.5f, 0.14f },
			{ 3.66f, 0.47f, 0f, 1f, 0.5f, 0.14f }
		};
		float[] us = new float[6] { 0f, 0.07f, 0.2f, 0.42f, 0.7f, 1f };
		float[] ua = new float[6] { 1f, 0.95f, 0.8f, 0.55f, 0.24f, 0f };
		float[] hot = new float[6] { 0.55f, 0.3f, 0.08f, 0f, 0f, 0f };
		int length = rows.GetLength(0);
		M.Clear();
		for (int i = 0; i + 1 < length; i++)
		{
			for (int j = 0; j + 1 < us.Length; j++)
			{
				M.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), C(i, j), C(i, j + 1), C(i + 1, j + 1), C(i + 1, j));
			}
		}
		return M.Build("Festival Overdrive edge light");
		Color C(int r, int c)
		{
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			Color result = Color.Lerp(new Color(rows[r, 3], rows[r, 4], rows[r, 5]), new Color(1f, 0.93f, 0.78f), hot[c]);
			result.a = ua[c] * rows[r, 2];
			return result;
		}
		Vector3 P(int r, int c)
		{
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			return new Vector3(side * (1f - us[c] * rows[r, 1]), 0f, rows[r, 0]);
		}
	}

	public static Mesh Glint(float radius, Color c)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		Color val = new Color(c.r, c.g, c.b, 0f);
		Color val2 = new Color(c.r, c.g, c.b, c.a * 0.42f);
		M.Clear();
		for (int i = 0; i < 14; i++)
		{
			float a = MathF.PI * 2f * (float)i / 14f;
			float a2 = MathF.PI * 2f * (float)(i + 1) / 14f;
			M.Quad(Vector3.zero, D(a, radius * 0.36f), D(a2, radius * 0.36f), Vector3.zero, c, val2, val2, c);
			M.Quad(D(a, radius * 0.36f), D(a, radius), D(a2, radius), D(a2, radius * 0.36f), val2, val, val, val2);
		}
		return M.Build("Festival glint");
		static Vector3 D(float num, float r)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			return new Vector3(Mathf.Cos(num) * r, Mathf.Sin(num) * r, 0f);
		}
	}

	public static Mesh Rail(float half, float[] zs, float[] alphas)
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		float[] array = new float[3]
		{
			0f - half,
			0f,
			half
		};
		float[] array2 = new float[3] { 0f, 1f, 0f };
		M.Clear();
		for (int i = 0; i + 1 < zs.Length; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				M.Quad(new Vector3(array[j], 0f, zs[i]), new Vector3(array[j + 1], 0f, zs[i]), new Vector3(array[j + 1], 0f, zs[i + 1]), new Vector3(array[j], 0f, zs[i + 1]), new Color(1f, 1f, 1f, array2[j] * alphas[i]), new Color(1f, 1f, 1f, array2[j + 1] * alphas[i]), new Color(1f, 1f, 1f, array2[j + 1] * alphas[i + 1]), new Color(1f, 1f, 1f, array2[j] * alphas[i + 1]));
			}
		}
		return M.Build("Festival rail");
	}

	public static Mesh Strip(float w, float z0, float z1, Color nearCol, Color farCol)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		M.Clear();
		M.Quad(new Vector3((0f - w) / 2f, 0f, z0), new Vector3(w / 2f, 0f, z0), new Vector3(w / 2f, 0f, z1), new Vector3((0f - w) / 2f, 0f, z1), nearCol, nearCol, farCol, farCol);
		return M.Build("Festival strip");
	}

	public static void LiftBar(MeshMaker m, float start, float length, Color c, float bright, float alpha, bool lift)
	{
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_038e: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_0519: Unknown result type (might be due to invalid IL or missing references)
		//IL_0527: Unknown result type (might be due to invalid IL or missing references)
		//IL_052c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0536: Unknown result type (might be due to invalid IL or missing references)
		//IL_053b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Unknown result type (might be due to invalid IL or missing references)
		//IL_057c: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0597: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_043d: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Unknown result type (might be due to invalid IL or missing references)
		//IL_046f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0474: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d2: Unknown result type (might be due to invalid IL or missing references)
		if (!lift)
		{
			float num = Mathf.Max(start, 0f);
			if (!(length <= num))
			{
				Color val = new Color(c.r * 0.78f * bright, c.g * 0.78f * bright, c.b * 0.78f * bright, 0.86f * alpha);
				Color col = Color.Lerp(new Color(c.r * bright, c.g * bright, c.b * bright, 1f), Color.white, 0.5f);
				col.a = 0.95f * alpha;
				Color col2 = Color.Lerp(new Color(c.r * bright, c.g * bright, c.b * bright, 1f), Color.white, 0.18f);
				col2.a = 0.5f * alpha;
				m.Quad(new Vector3(-0.065f, 0.012f, num), new Vector3(0.065f, 0.012f, num), new Vector3(0.065f, 0.012f, length), new Vector3(-0.065f, 0.012f, length), val);
				m.Quad(new Vector3(-0.065f, 0.013f, num), new Vector3(-0.051f, 0.013f, num), new Vector3(-0.051f, 0.013f, length), new Vector3(-0.065f, 0.013f, length), col);
				m.Quad(new Vector3(0.051f, 0.013f, num), new Vector3(0.065f, 0.013f, num), new Vector3(0.065f, 0.013f, length), new Vector3(0.051f, 0.013f, length), col);
				m.Quad(new Vector3(-0.012f, 0.013f, num), new Vector3(0.012f, 0.013f, num), new Vector3(0.012f, 0.013f, length), new Vector3(-0.012f, 0.013f, length), col2);
				m.Tri(new Vector3(-0.065f, 0.012f, length), new Vector3(0.065f, 0.012f, length), new Vector3(0f, 0.012f, length + 0.03f), val, val, val);
			}
			return;
		}
		float num2 = length - 0.085f;
		float num3 = Mathf.Max(start, 0f);
		Color col3 = new Color(c.r * 0.55f * bright, c.g * 0.55f * bright, c.b * 0.55f * bright, 0.58f * alpha);
		Color col4 = Color.Lerp(new Color(c.r * bright, c.g * bright, c.b * bright, 1f), Color.white, 0.45f);
		col4.a = 0.95f * alpha;
		Color col5 = Color.Lerp(new Color(c.r * bright, c.g * bright, c.b * bright, 1f), Color.white, 0.22f);
		col5.a = 0.6f * alpha;
		if (num2 > num3)
		{
			m.Quad(new Vector3(-0.1f, 0.012f, num3), new Vector3(0.1f, 0.012f, num3), new Vector3(0.1f, 0.012f, num2), new Vector3(-0.1f, 0.012f, num2), col3);
			m.Quad(new Vector3(-0.1f, 0.013f, num3), new Vector3(-0.084f, 0.013f, num3), new Vector3(-0.084f, 0.013f, num2), new Vector3(-0.1f, 0.013f, num2), col4);
			m.Quad(new Vector3(0.084f, 0.013f, num3), new Vector3(0.1f, 0.013f, num3), new Vector3(0.1f, 0.013f, num2), new Vector3(0.084f, 0.013f, num2), col4);
			float num4 = 0.084f;
			for (float num5 = 0.08f; num5 + 0.06f + 0.055f <= num2; num5 += 0.15f)
			{
				if (!(num5 < num3))
				{
					m.Quad(new Vector3(0f - num4, 0.014f, num5), new Vector3(0f, 0.014f, num5 + 0.06f), new Vector3(0f, 0.014f, num5 + 0.06f + 0.055f), new Vector3(0f - num4, 0.014f, num5 + 0.055f), col5);
					m.Quad(new Vector3(num4, 0.014f, num5), new Vector3(0f, 0.014f, num5 + 0.06f), new Vector3(0f, 0.014f, num5 + 0.06f + 0.055f), new Vector3(num4, 0.014f, num5 + 0.055f), col5);
				}
			}
		}
		if (length > num3)
		{
			float num6 = Mathf.Max(num2, num3);
			Color val2 = Color.Lerp(new Color(c.r * bright, c.g * bright, c.b * bright, 1f), Color.white, 0.72f);
			val2.a = 0.96f * alpha;
			Color val3 = new Color(1.05f, 1.05f, 1.05f, 0.98f * alpha);
			float num7 = 0.112f;
			m.Quad(new Vector3(0f - num7, 0.015000001f, num6), new Vector3(num7, 0.015000001f, num6), new Vector3(num7, 0.015000001f, length), new Vector3(0f - num7, 0.015000001f, length), val2, val2, val3, val3);
			m.Tri(new Vector3(0f - num7, 0.015000001f, length), new Vector3(num7, 0.015000001f, length), new Vector3(0f, 0.015000001f, length + 0.05f), val3, val3, val3);
		}
	}
}
}
