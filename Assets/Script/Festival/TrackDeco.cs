using System.Collections.Generic;
using UnityEngine;
using YARG.Core.Engine;
using YARG.Gameplay.Player;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class TrackDeco : SkinPart
{
	private FiveFretGuitarPlayer _player;

	private Material _streak;

	private Material _overdrive;

	private Material _glint;

	private Material _railCore;

	private Material _railGlow;

	private readonly List<Transform> _glints = new List<Transform>();

	private const float PORTRAIT_NEAR = -14f;

	private static readonly float[] GlintZ = new float[7] { 3.18f, 2.92f, 2.5f, 1.95f, 1.2f, 0.3f, -0.8f };

	private static readonly float[] GlintInset = new float[7] { 0.1f, 0.05f, 0.14f, 0.06f, 0.11f, 0.05f, 0.08f };

	private static readonly float[] GlintSize = new float[7] { 0.13f, 0.085f, 0.1f, 0.07f, 0.06f, 0.035f, 0.025f };

	private float _streakShown;

	private float _overdriveShown;

	public static void Ensure(FiveFretGuitarPlayer player)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		if (Mats.Ready && !((Object)(object)((Component)player).GetComponentInChildren<TrackDeco>(true) != (Object)null))
		{
			GameObject val = new GameObject("Festival Track Deco")
			{
				layer = ((Component)player).gameObject.layer
			};
			val.transform.SetParent(((Component)player).transform, false);
			val.transform.localPosition = Vector3.zero;
			TrackDeco trackDeco = val.AddComponent<TrackDeco>();
			trackDeco._player = player;
			trackDeco.Build();
		}
	}

	private void Update()
	{
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		if (!On || (Object)(object)_streak == (Object)null)
		{
			return;
		}
		float num = 0f;
		float num2 = 0f;
		try
		{
			BaseStats val = (((Object)(object)_player != (Object)null) ? ((BasePlayer)_player).BaseStats : null);
			if (val != null)
			{
				bool isStarPowerActive = val.IsStarPowerActive;
				int num3 = val.ScoreMultiplier / ((!isStarPowerActive) ? 1 : 2);
				num = ((num3 >= 4) ? 1f : (num3 switch
				{
					2 => 0.6f, 
					3 => 0.8f, 
					_ => 0f, 
				}));
				num2 = (isStarPowerActive ? 1f : 0f);
			}
		}
		catch
		{
		}
		float deltaTime = Time.deltaTime;
		_streakShown = Mathf.Lerp(_streakShown, num, 1f - Mathf.Exp(-6f * deltaTime));
		_overdriveShown = Mathf.Lerp(_overdriveShown, num2, 1f - Mathf.Exp(-7f * deltaTime));
		float num4 = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
		Mats.Tint(_streak, new Color(0.1f, 0.42f, 1f, _streakShown * (0.22f + 0.03f * num4)));
		Mats.Tint(_overdrive, new Color(1f, 1f, 1f, _overdriveShown * (0.9f + 0.1f * num4)));
		Mats.Tint(_glint, new Color(1f, 1f, 1f, _overdriveShown));
		for (int i = 0; i < _glints.Count; i++)
		{
			float num5 = 0.55f + 0.45f * Mathf.Sin(Time.time * (3.1f + 0.9f * (float)(i % 5)) + (float)i * 1.7f);
			float num6 = GlintSize[i % GlintSize.Length] * num5 * _overdriveShown;
			_glints[i].localScale = new Vector3(num6, num6, num6);
		}
		Color val2 = Color.Lerp(new Color(0.55f, 0.4f, 1f), new Color(0.22f, 0.62f, 1f), _streakShown);
		val2 = Color.Lerp(val2, new Color(1f, 0.62f, 0.14f), _overdriveShown);
		float num7 = 0.55f + 0.25f * _streakShown + 0.2f * _overdriveShown * (0.6f + 0.4f * num4);
		Mats.Tint(_railGlow, new Color(val2.r, val2.g, val2.b, 0.62f * num7));
		Color val3 = Color.Lerp(val2, Color.white, 0.55f);
		Mats.Tint(_railCore, new Color(val3.r, val3.g, val3.b, Mathf.Min(1f, 0.55f + 0.6f * num7)));
	}

	private void Build()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		// iOS port, portrait: the board shows below the frets down to the bottom of the screen,
		// so the deco starts further back.
		float near = Screen.height > Screen.width ? PORTRAIT_NEAR : -3f;
		_streak = Mats.Own(Mats.Add);
		_overdrive = Mats.Own(Mats.Add);
		Mats.Tint(_streak, Color.clear);
		Mats.Tint(_overdrive, Color.clear);
		AddPiece("Festival Streak Glow", Shapes.BoardGlow(new float[5] { near, -2f, -1f, 0.2f, 1.4f }, new float[5] { 1f, 1f, 0.62f, 0.25f, 0f }), _streak, new Vector3(0f, 0.0012f, 0f));
		_glint = Mats.Own(Mats.Add);
		Mats.Tint(_glint, Color.clear);
		Mesh mesh = Shapes.Glint(0.3f, new Color(1f, 0.52f, 0.16f, 0.45f));
		Mesh mesh2 = Shapes.Glint(1f, new Color(1f, 0.92f, 0.74f, 1f));
		Quaternion localRotation = Quaternion.Euler(30f, 0f, 0f);
		for (int i = -1; i <= 1; i += 2)
		{
			AddPiece("Festival Overdrive Edge", Shapes.EdgeLight(i, near < -3f ? near : -2.7f), _overdrive, new Vector3(0f, 0.0014f, 0f));
			((Component)AddPiece("Festival Overdrive Bloom", mesh, _overdrive, new Vector3((float)i * 0.86f, 0.03f, 3.26f))).transform.localRotation = localRotation;
			for (int j = 0; j < GlintZ.Length; j++)
			{
				Transform transform = ((Component)AddPiece("Festival Overdrive Glint", mesh2, _glint, new Vector3((float)i * (1f - GlintInset[j]), 0.03f, GlintZ[j]))).transform;
				transform.localRotation = localRotation;
				transform.localScale = Vector3.zero;
				_glints.Add(transform);
			}
		}
		_railCore = Mats.Own(Mats.Add);
		_railGlow = Mats.Own(Mats.Add);
		Mats.Tint(_railCore, Color.clear);
		Mats.Tint(_railGlow, Color.clear);
		float[] zs = new float[4] { near, -2f, 1.2f, 3.4f };
		float[] alphas = new float[4] { 1f, 1f, 0.55f, 0f };
		Mesh mesh3 = Shapes.Rail(0.17f, zs, alphas);
		Mesh mesh4 = Shapes.Rail(0.022f, zs, alphas);
		for (int k = -1; k <= 1; k += 2)
		{
			AddPiece("Festival Rail Glow", mesh3, _railGlow, new Vector3((float)k * 1f, 0.004f, 0f));
			AddPiece("Festival Rail", mesh4, _railCore, new Vector3((float)k * 0.992f, 0.006f, 0f));
		}
		Color nearCol = new Color(0.62f, 0.7f, 1f, 0.2f);
		Color farCol = new Color(0.62f, 0.7f, 1f, 0.05f);
		Mesh mesh5 = Shapes.Strip(0.012f, near, 6f, nearCol, farCol);
		for (int l = 1; l < 5; l++)
		{
			AddPiece("Festival Lane Line", mesh5, Mats.Blend, new Vector3(-1f + 0.4f * (float)l, 0.002f, 0f));
		}
		FitToHighwayLength();
		Active = true;
		Apply();
	}

	/// <summary>
	/// iOS port: the deco is drawn for the default highway; a longer or shorter highway (the
	/// profile's Highway Length) stretches everything past the strike line to match, so the
	/// streak glow, star power edges and rails reach the end of the highway.
	/// </summary>
	private void FitToHighwayLength()
	{
		float length = 1f;
		try
		{
			length = _player.Player.Profile.HighwayLength;
		}
		catch
		{
		}
		const float strike = TrackPlayer.STRIKE_LINE_POS;
		float k = (TrackPlayer.DEFAULT_ZERO_FADE_POS * length - strike) / (TrackPlayer.DEFAULT_ZERO_FADE_POS - strike);
		if (Mathf.Abs(k - 1f) < 0.001f || k <= 0f)
		{
			return;
		}
		float Map(float z) => z > strike ? strike + (z - strike) * k : z;

		var done = new System.Collections.Generic.HashSet<Mesh>();
		foreach (Transform child in transform)
		{
			var position = child.localPosition;
			if (child.name.Contains("Glint") || child.name.Contains("Bloom"))
			{
				// Small sprites: only moved, not stretched.
				child.localPosition = new Vector3(position.x, position.y, Map(position.z));
				continue;
			}
			var filter = child.GetComponent<MeshFilter>();
			if (filter == null || filter.sharedMesh == null || !done.Add(filter.sharedMesh))
			{
				continue;
			}
			var mesh = filter.sharedMesh;
			var vertices = mesh.vertices;
			for (int i = 0; i < vertices.Length; i++)
			{
				vertices[i].z = Map(vertices[i].z + position.z) - position.z;
			}
			mesh.vertices = vertices;
			mesh.RecalculateBounds();
		}
	}
}
}
