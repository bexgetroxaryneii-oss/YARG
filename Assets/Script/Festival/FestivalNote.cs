using UnityEngine;
using YARG.Gameplay.Visuals;
using YARG.Themes;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class FestivalNote : SkinPart
{
	private bool _hopo;

	private MeshFilter _gem;

	private MeshFilter _glow;

	private Color32 _last;

	private bool _hasColor;

	public void Build(ThemeNote theme)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Invalid comparison between Unknown and I4
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Invalid comparison between Unknown and I4
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Invalid comparison between Unknown and I4
		if (!((Object)(object)theme == (Object)null) && Mats.Ready && !((Object)(object)((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true) == (Object)null))
		{
			ThemeNoteType noteType = theme.NoteType;
			if ((int)noteType == 0 || (int)noteType == 1 || (int)noteType == 2)
			{
				_hopo = (int)noteType == 1;
				Collect((Component)(object)theme);
				_glow = ((Component)AddPiece("Festival Gem Glow", null, Mats.Add, new Vector3(0f, 0.004f, 0f))).GetComponent<MeshFilter>();
				_gem = ((Component)AddPiece("Festival Gem", null, Mats.Solid, new Vector3(0f, 0.006f, 0f))).GetComponent<MeshFilter>();
				Active = true;
				Apply();
			}
		}
	}

	public void SetColor(Color c)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		if (!Active)
		{
			return;
		}
		Color32 val = (Color32)(c);
		if (!_hasColor || val.r != _last.r || val.g != _last.g || val.b != _last.b)
		{
			_hasColor = true;
			_last = val;
			c.a = 1f;
			if (_hopo)
			{
				_gem.sharedMesh = Shapes.Gem(0.27f, 0.135f, 0.07f, c, hopo: true);
				_glow.sharedMesh = Shapes.Glow(0.27f, 0.135f, 0.05f, c, 0.32f);
			}
			else
			{
				_gem.sharedMesh = Shapes.Gem(0.36f, 0.17f, 0.085f, c, hopo: false);
				_glow.sharedMesh = Shapes.Glow(0.36f, 0.17f, 0.06f, c, 0.38f);
			}
		}
		Apply();
	}
}
}
