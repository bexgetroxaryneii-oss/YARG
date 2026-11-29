using HarmonyLib;
using UnityEngine;

namespace ClaudeStrife.FestivalSkin
{
[HarmonyPatch]
internal static class GoldStarPatch
{
	[HarmonyPatch(/*Could not decode attribute arguments.*/)]
	[HarmonyPrefix]
	internal static void Set(ref int[] value)
	{
		if (value == null || value.Length < 6 || !Plugin.Enabled.Value)
		{
			return;
		}
		float num = Mathf.Clamp01(Plugin.GoldStarEase.Value);
		if (!(num <= 0f))
		{
			int[] array = (int[])value.Clone();
			int num2 = array[4];
			int num3 = array[5];
			if (num3 > num2)
			{
				array[5] = num2 + Mathf.Max(1, Mathf.RoundToInt((float)(num3 - num2) * (1f - num)));
				value = array;
			}
		}
	}
}
}
