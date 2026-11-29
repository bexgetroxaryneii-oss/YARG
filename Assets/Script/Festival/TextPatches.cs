using System;
using System.Collections.Generic;
using HarmonyLib;
using YARG.Localization;

namespace ClaudeStrife.FestivalSkin
{
[HarmonyPatch]
internal static class TextPatches
{
	private static readonly Dictionary<string, KeyValuePair<string, string>> Seen = new Dictionary<string, KeyValuePair<string, string>>();

	private static bool _padNames;

	[HarmonyPatch(typeof(LocalizationManager), "TryGetLocalizedKey")]
	[HarmonyPostfix]
	internal static void Lookup(string key, ref string value, bool __result)
	{
		if (!__result || key == null || value == null || !Plugin.Enabled.Value)
		{
			return;
		}
		if (!Plugin.Names.Value)
		{
			return;
		}
		bool value2 = Plugin.PadDifficulty.Value;
		if (value2 != _padNames)
		{
			_padNames = value2;
			Seen.Clear();
		}
		if (!Seen.TryGetValue(key, out var value3) || (object)value3.Key != value)
		{
			if (Seen.Count > 5000)
			{
				Seen.Clear();
			}
			value3 = new KeyValuePair<string, string>(value, Rename(key, value));
			Seen[key] = value3;
		}
		if (value3.Value != null)
		{
			value = value3.Value;
		}
	}

	private static string Rename(string key, string text)
	{
		switch (key)
		{
		case "Enum.Instrument.FiveFretCoopGuitar":
		case "Enum.SortAttribute.FiveFretCoop":
			if (!_padNames)
			{
				return "Controller";
			}
			return "Pad";
		case "Settings.Setting.SongBackgroundOpacity.Name":
			if (!Plugin.StageOn.Value)
			{
				return null;
			}
			return "Stage Brightness";
		case "Settings.Setting.SongBackgroundOpacity.Description":
			if (!Plugin.StageOn.Value)
			{
				return null;
			}
			return "How bright the Festival stage is behind the highways (lower = dimmer). Also dims song backgrounds.";
		default:
		{
			if (text.IndexOf("tar", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return null;
			}
			string text2 = text.Replace("Star Power", "Overdrive").Replace("STAR POWER", "OVERDRIVE").Replace("Starpower", "Overdrive")
				.Replace("StarPower", "Overdrive")
				.Replace("Star power", "Overdrive")
				.Replace("star power", "overdrive")
				.Replace("starpower", "overdrive");
			if (!(text2 == text))
			{
				return text2;
			}
			return null;
		}
		}
	}
}
}
