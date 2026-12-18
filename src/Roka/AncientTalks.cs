using System;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models;
using System.Linq;

namespace Roka;

/// <summary>
/// 芦花 gets her own dialogue for every ancient. The dialogue set builds its localization keys by walking
/// CharacterDialogues, so the entries are injected just before that walk happens; the keys themselves live in
/// the mod's own "ancients" table, and the base game's table is merged with ours by key.
///
/// Three dialogues per ancient, keyed by visit count (1st, 2nd, 3rd visit). A dialogue's line count is fixed
/// by its script, so it is listed per ancient here and must match the keys written by gen_loc.py.
/// </summary>
[HarmonyPatch(typeof(AncientDialogueSet), nameof(AncientDialogueSet.PopulateLocKeys))]
[HarmonyPriority(Priority.High)]
internal static class PatchAncientDialogueLocKeys
{
	private const string CharEntry = "AYATSUJI_ROKA";

	/// <summary>Dialogue line counts per ancient, in visit order.</summary>
	private static readonly Dictionary<string, int[]> LineCounts = new Dictionary<string, int[]>
	{
		["NEOW"] = new int[] { 3, 3, 3 },
		["OROBAS"] = new int[] { 3, 3, 3 },
		["PAEL"] = new int[] { 3, 2, 3 },
		["TEZCATARA"] = new int[] { 3, 3, 3 },
		["DARV"] = new int[] { 3, 3, 4 },
		["NONUPEIPE"] = new int[] { 3, 2, 3 },
		["TANX"] = new int[] { 3, 3, 3 },
		["VAKUU"] = new int[] { 3, 3, 3 },
		["THE_ARCHITECT"] = new int[] { 3, 3, 3 }
	};

	private static readonly int[] DefaultCounts = new int[] { 3, 3, 3 };

	private static void Prefix(AncientDialogueSet __instance, string ancientEntry)
	{
		EnsureDialogues(__instance, ancientEntry);
	}

	/// <summary>
	/// Adds 芦花's three scripts to a dialogue set that does not have them yet. Shared with the fallback
	/// below so a set that never reached our prefix (another mod short-circuited the original method)
	/// still ends up with usable dialogues.
	///
	/// Only the ancients we wrote scripts for get an entry: for anyone else's ancient (another mod adds
	/// its own) inventing a dialogue would point at localization keys that do not exist, so those keep
	/// using the set's own character-agnostic lines (see the fallback below).
	/// </summary>
	internal static bool EnsureDialogues(AncientDialogueSet __instance, string? ancientEntry)
	{
		if (__instance.CharacterDialogues.ContainsKey(CharEntry))
		{
			return false;
		}
		if (!LineCounts.TryGetValue(ancientEntry ?? string.Empty, out int[]? counts))
		{
			return false;
		}
		// The architect plays an ending animation based on this flag; without it the run win is silent.
		ArchitectAttackers attackers = string.Equals(ancientEntry, "THE_ARCHITECT", StringComparison.Ordinal)
			? ArchitectAttackers.Both
			: ArchitectAttackers.None;
		List<AncientDialogue> dialogues = new List<AncientDialogue>();
		for (int visit = 0; visit < counts.Length; visit++)
		{
			dialogues.Add(Make(counts[visit], visit, attackers));
		}
		__instance.CharacterDialogues[CharEntry] = dialogues;
		return true;
	}

	/// <summary>
	/// One dialogue with a fixed line count. The SFX array has to match the line count (the constructor
	/// rejects an empty one); empty strings mean "no sound for this line".
	/// </summary>
	private static AncientDialogue Make(int lines, int visitIndex, ArchitectAttackers attackers)
	{
		string[] sfx = new string[Math.Max(1, lines)];
		for (int i = 0; i < sfx.Length; i++)
		{
			sfx[i] = string.Empty;
		}
		return new AncientDialogue(sfx) { VisitIndex = visitIndex, EndAttackers = attackers };
	}
}

/// <summary>
/// 芦花's three scripts are all eligible on every visit: the caller picks one with Rng.NextItem, so each of the
/// three fires at random instead of being locked to visit 1/2/3. This also means a visit count beyond the
/// scripts can never come back empty (an empty pool makes the ancient dereference a null dialogue and freeze).
/// </summary>
[HarmonyPatch(typeof(AncientDialogueSet), nameof(AncientDialogueSet.GetValidDialogues))]
internal static class PatchAncientDialogueFallback
{
	private const string CharEntry = "AYATSUJI_ROKA";

	private static void Postfix(AncientDialogueSet __instance, ModelId characterId, ref IEnumerable<AncientDialogue> __result)
	{
		if (characterId.Entry != CharEntry)
		{
			return;
		}
		if (__instance.CharacterDialogues.TryGetValue(CharEntry, out IReadOnlyList<AncientDialogue>? ours) && ours.Count > 0)
		{
			__result = ours.ToList();
			return;
		}
		// An ancient we did not write for (another mod's, or one added after we shipped): our own scripts
		// would point at keys that do not exist, so keep whatever the set already produced and only step
		// in when the pool is empty — an empty pool makes the event dereference a null dialogue and freeze.
		if (__result != null && __result.Any())
		{
			return;
		}
		List<AncientDialogue> agnostic = __instance.AgnosticDialogues.ToList();
		if (agnostic.Count > 0)
		{
			__result = agnostic;
		}
	}
}
