using System;
using Object = UnityEngine.Object;
using HarmonyLib;
using UnityEngine;
using YARG.Core.Chart;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;

namespace ClaudeStrife.FestivalSkin
{
[HarmonyPatch]
internal static class OpenAnimPatches
{
	private static bool _letGo;

	internal static bool Bursting;

	private static readonly FieldRef<FiveFretGuitarPlayer, FretArray> FretArrayOf = AccessTools.FieldRefAccess<FiveFretGuitarPlayer, FretArray>("_fretArray");

	[HarmonyPatch(typeof(FiveFretGuitarPlayer), "OnNoteHit")]
	[HarmonyPrefix]
	internal static void BeforeHit(FiveFretGuitarPlayer __instance, GuitarNote chordParent)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		_letGo = chordParent != null && chordParent.IsTap && chordParent.Fret == 7;
		if (!_letGo || !Plugin.Enabled.Value)
		{
			return;
		}
		try
		{
			int num = 0;
			GuitarNote previousNote = ((Note<GuitarNote>)(object)chordParent).PreviousNote;
			int num2 = 0;
			while (previousNote != null && num2 < 16)
			{
				var enumerator = ((Note<GuitarNote>)(object)previousNote).AllNotes.GetEnumerator();
				while (enumerator.MoveNext())
				{
					GuitarNote current = enumerator.Current;
					if (current.Fret >= 1 && current.Fret <= 5 && ((ChartEvent)current).TickLength != 0 && Math.Abs((long)((ChartEvent)current).Tick + (long)((ChartEvent)current).TickLength - ((ChartEvent)chordParent).Tick) <= 2)
					{
						num |= 1 << current.Fret;
					}
				}
				num2++;
				previousNote = ((Note<GuitarNote>)(object)previousNote).PreviousNote;
			}
			if (num == 0 && ((Note<GuitarNote>)(object)chordParent).PreviousNote != null)
			{
				var enumerator = ((Note<GuitarNote>)(object)((Note<GuitarNote>)(object)chordParent).PreviousNote).AllNotes.GetEnumerator();
				while (enumerator.MoveNext())
				{
					GuitarNote current2 = enumerator.Current;
					if (current2.Fret >= 1 && current2.Fret <= 5)
					{
						num |= 1 << current2.Fret;
					}
				}
			}
			FretArray val = FretArrayOf.Invoke(__instance);
			if ((Object)(object)val == (Object)null || num == 0)
			{
				return;
			}
			Bursting = true;
			for (int i = 1; i <= 5; i++)
			{
				if ((num & (1 << i)) != 0)
				{
					val.PlayHitAnimation(i);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Festival Skin] let-go burst: " + ex.Message));
		}
		finally
		{
			Bursting = false;
		}
	}

	[HarmonyPatch(typeof(FiveFretGuitarPlayer), "OnNoteHit")]
	[HarmonyFinalizer]
	internal static void AfterHit()
	{
		_letGo = false;
	}

	[HarmonyPatch(typeof(FretArray), "PlayOpenHitAnimation")]
	[HarmonyPrefix]
	internal static bool OpenHit()
	{
		if (_letGo)
		{
			return !Plugin.Enabled.Value;
		}
		return true;
	}
}
}
