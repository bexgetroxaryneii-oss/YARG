using UnityEngine;
using YARG.Core.Chart;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YARG.Themes;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class LetGoNote : SkinPart
{
	/// <summary>iOS port: a Festival open note, a full-width purple bar (touch players).</summary>
	private static readonly Color OPEN_COLOR = new Color(0.7f, 0.32f, 1f, 1f);

	private bool _openBar;

	public void Build(ThemeNote theme)
	{
		if (!((Object)(object)((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true) == (Object)null))
		{
			Collect((Component)(object)theme);
			if (Mats.Ready)
			{
				AddPiece("Festival Open Glow", Shapes.Glow(1.86f, 0.13f, 0.06f, OPEN_COLOR, 0.4f), Mats.Add, new Vector3(0f, 0.004f, 0f));
				AddPiece("Festival Open Gem", Shapes.Gem(1.86f, 0.13f, 0.06f, OPEN_COLOR, hopo: false), Mats.Solid, new Vector3(0f, 0.006f, 0f));
			}
		}
	}

	public void Refresh()
	{
		FiveFretGuitarNoteElement componentInParent = ((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true);
		GuitarNote val = (((Object)(object)componentInParent != (Object)null) ? ((NoteElement<GuitarNote, FiveFretGuitarPlayer>)(object)componentInParent).NoteRef : null);
		bool open = val != null && val.Fret == 7;
		// Touch players: every note is a tap (tap mode), so an open note is not a "let go" cue
		// but a note to play, shown as a purple bar. Otherwise a tapped open is a let-go and hidden.
		_openBar = open && IsTouchPlayer(componentInParent);
		Active = open && (val.IsTap || _openBar);
		Apply();
	}

	public override void Apply()
	{
		base.Apply();
		foreach (Renderer our in Ours)
		{
			if ((Object)(object)our != (Object)null)
			{
				our.enabled = On && _openBar;
			}
		}
	}

	private static bool IsTouchPlayer(FiveFretGuitarNoteElement element)
	{
#if UNITY_IOS || YARG_TOUCH_OVERLAY || YARG_MOBILE_UI
		var player = (Object)(object)element != (Object)null ? element.GetComponentInParent<FiveFretGuitarPlayer>(true) : null;
		return (Object)(object)player != (Object)null && YARG.Input.Touch.TouchTapLanes.IsTouchPlayer(player.Player);
#else
		return false;
#endif
	}
}
}
