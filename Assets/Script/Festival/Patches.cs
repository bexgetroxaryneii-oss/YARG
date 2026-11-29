using System;
using Object = UnityEngine.Object;
using HarmonyLib;
using UnityEngine;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YARG.Themes;

namespace ClaudeStrife.FestivalSkin
{
[HarmonyPatch]
internal static class Patches
{
	private static readonly FieldRef<NoteGroup, ThemeNote> ThemeNoteRef = AccessTools.FieldRefAccess<NoteGroup, ThemeNote>("_themeNote");

	[HarmonyPatch(typeof(NoteGroup), "SetColorWithEmission")]
	[HarmonyPostfix]
	internal static void NoteColored(NoteGroup __instance, Color color)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ThemeNote val = ThemeNoteRef.Invoke(__instance);
			if ((Object)(object)val != (Object)null && (int)val.NoteType == 4)
			{
				LetGoNote letGoNote = ((Component)__instance).GetComponent<LetGoNote>();
				if ((Object)(object)letGoNote == (Object)null)
				{
					letGoNote = ((Component)__instance).gameObject.AddComponent<LetGoNote>();
					letGoNote.Build(val);
				}
				letGoNote.Refresh();
			}
			else
			{
				FestivalNote festivalNote = ((Component)__instance).GetComponent<FestivalNote>();
				if ((Object)(object)festivalNote == (Object)null)
				{
					festivalNote = ((Component)__instance).gameObject.AddComponent<FestivalNote>();
					festivalNote.Build(val);
				}
				festivalNote.SetColor(color);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Festival Skin] note: " + ex.Message));
		}
	}

	[HarmonyPatch(typeof(Fret), "Initialize")]
	[HarmonyPostfix]
	internal static void FretInit(Fret __instance)
	{
		try
		{
			FiveFretGuitarPlayer componentInParent = ((Component)__instance).GetComponentInParent<FiveFretGuitarPlayer>(true);
			if (!((Object)(object)componentInParent == (Object)null))
			{
				if (!((Component)__instance).TryGetComponent<FestivalFret>(out var festivalFret))
				{
					festivalFret = ((Component)__instance).gameObject.AddComponent<FestivalFret>();
				}
				festivalFret.Build(__instance);
				TrackDeco.Ensure(componentInParent);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Festival Skin] fret: " + ex.Message));
		}
	}

	[HarmonyPatch(typeof(Fret), "SetPressed", new Type[]
	{
		typeof(bool),
		typeof(float)
	})]
	[HarmonyPostfix]
	internal static void FretPressed(Fret __instance, float value)
	{
		FestivalFret component = ((Component)__instance).GetComponent<FestivalFret>();
		if ((Object)(object)component != (Object)null)
		{
			component.Pressed = value;
		}
	}

	[HarmonyPatch(typeof(Fret), "PlayHitAnimation")]
	[HarmonyPostfix]
	internal static void FretHit(Fret __instance)
	{
		FestivalFret component = ((Component)__instance).GetComponent<FestivalFret>();
		if (!((Object)(object)component == (Object)null))
		{
			if (OpenAnimPatches.Bursting)
			{
				component.Burst();
			}
			else
			{
				component.Hit();
			}
		}
	}

	[HarmonyPatch(typeof(Fret), "SetSustained")]
	[HarmonyPostfix]
	internal static void FretSustained(Fret __instance, bool sustained)
	{
		FestivalFret component = ((Component)__instance).GetComponent<FestivalFret>();
		if ((Object)(object)component != (Object)null)
		{
			component.Sustained = sustained;
		}
	}
}
}
