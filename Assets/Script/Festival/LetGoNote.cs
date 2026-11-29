using UnityEngine;
using YARG.Core.Chart;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YARG.Themes;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class LetGoNote : SkinPart
{
	public void Build(ThemeNote theme)
	{
		if (!((Object)(object)((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true) == (Object)null))
		{
			Collect((Component)(object)theme);
		}
	}

	public void Refresh()
	{
		FiveFretGuitarNoteElement componentInParent = ((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true);
		GuitarNote val = (((Object)(object)componentInParent != (Object)null) ? ((NoteElement<GuitarNote, FiveFretGuitarPlayer>)(object)componentInParent).NoteRef : null);
		Active = val != null && val.IsTap && val.Fret == 7;
		Apply();
	}
}
}
