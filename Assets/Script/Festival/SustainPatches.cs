using System;
using Object = UnityEngine.Object;
using HarmonyLib;
using UnityEngine;
using YARG.Gameplay.Visuals;

namespace ClaudeStrife.FestivalSkin
{
[HarmonyPatch]
internal static class SustainPatches
{
	[HarmonyPatch(typeof(SustainLine), "Initialize")]
	[HarmonyPostfix]
	internal static void Init(SustainLine __instance, float len)
	{
		try
		{
			if (!((Component)__instance).TryGetComponent<LiftBar>(out var liftBar))
			{
				liftBar = ((Component)__instance).gameObject.AddComponent<LiftBar>();
			}
			liftBar.Begin(len);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Festival Skin] lift bar: " + ex.Message));
		}
	}

	[HarmonyPatch(typeof(SustainLine), "SetState")]
	[HarmonyPostfix]
	internal static void State(SustainLine __instance, SustainState state, Color c)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		LiftBar component = ((Component)__instance).GetComponent<LiftBar>();
		if ((Object)(object)component != (Object)null)
		{
			component.SetState(state, c);
		}
	}
}
}
