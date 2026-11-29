using UnityEngine;
using UnityEngine.UI;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class EqScreen : MaskableGraphic
{
	public const int Cols = 8;

	public const int Rows = 12;

	public Vector2 BL;

	public Vector2 BR;

	public Vector2 TL;

	public Vector2 TR;

	public readonly float[] Level = new float[8];

	public Color Back = new Color(0.05f, 0.02f, 0.14f, 0.74f);

	public Color Low = new Color(1f, 0.52f, 0.16f, 1f);

	public Color High = new Color(1f, 0.93f, 0.62f, 1f);

	protected override void OnPopulateMesh(VertexHelper vh)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		vh.Clear();
		Quad(vh, 0f, 0f, 1f, 1f, Back, Back);
		for (int i = 0; i < 8; i++)
		{
			float u = ((float)i + 0.15f) / 8f;
			float u2 = ((float)i + 0.85f) / 8f;
			float num = Level[i] * 12f;
			for (int j = 0; j < 12; j++)
			{
				float v = 0.03f + 0.94f * ((float)j + 0.16f) / 12f;
				float v2 = 0.03f + 0.94f * ((float)j + 0.84f) / 12f;
				float num2 = Mathf.Clamp01(num - (float)j);
				Color val = Color.Lerp(Low, High, (float)j / 11f);
				val.a = 0.1f + 0.86f * num2;
				Quad(vh, u, v, u2, v2, val, val);
			}
		}
	}

	private Vector2 At(float u, float v)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		return Vector2.Lerp(Vector2.Lerp(BL, BR, u), Vector2.Lerp(TL, TR, u), v);
	}

	private void Quad(VertexHelper vh, float u0, float v0, float u1, float v1, Color bottom, Color top)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		int currentVertCount = vh.currentVertCount;
		Vector2 val = new Vector2(0.5f, 0.5f);
		vh.AddVert((Vector2)(At(u0, v0)), (Color32)(bottom), (Vector4)(val));
		vh.AddVert((Vector2)(At(u0, v1)), (Color32)(top), (Vector4)(val));
		vh.AddVert((Vector2)(At(u1, v1)), (Color32)(top), (Vector4)(val));
		vh.AddVert((Vector2)(At(u1, v0)), (Color32)(bottom), (Vector4)(val));
		vh.AddTriangle(currentVertCount, currentVertCount + 1, currentVertCount + 2);
		vh.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 3);
	}

	public EqScreen()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
	}
}
}
