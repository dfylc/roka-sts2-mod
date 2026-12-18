using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using Roka.Cards;
using Roka.Powers;
using Roka.Relics;

namespace Roka;

/// <summary>
/// Asset paths that must exist. The mod ships no Godot-imported resources, so anything the base game
/// would look up under "ayatsuji_roka" is redirected at an existing Silent asset.
/// </summary>
internal static class Redirect
{
	public const string IconTexture = "res://images/ui/top_panel/character_icon_silent.png";
	public const string IconOutlineTexture = "res://images/ui/top_panel/character_icon_silent_outline.png";
	public const string EnergyCounter = "res://scenes/combat/energy_counters/silent_energy_counter.tscn";
	public const string MerchantAnim = "res://scenes/merchant/characters/ayatsuji_roka_merchant.tscn";
	public const string RestSiteAnim = "res://scenes/rest_site/characters/silent_rest_site.tscn";
	public const string Transition = "res://materials/transitions/silent_transition_mat.tres";
	public const string Trail = "res://scenes/vfx/card_trail_silent.tscn";
	public const string ArmPoint = "res://images/ui/hands/multiplayer_hand_silent_point.png";
	public const string ArmRock = "res://images/ui/hands/multiplayer_hand_silent_rock.png";
	public const string ArmPaper = "res://images/ui/hands/multiplayer_hand_silent_paper.png";
	public const string ArmScissors = "res://images/ui/hands/multiplayer_hand_silent_scissors.png";
	public const string SfxSelect = "event:/sfx/characters/silent/silent_select";
	public const string SfxAttack = "event:/sfx/characters/silent/silent_attack";
	public const string SfxCast = "event:/sfx/characters/silent/silent_cast";
	public const string SfxDie = "event:/sfx/characters/silent/silent_die";
	public const string SfxWipe = "event:/sfx/ui/wipe_silent";

	public static bool Applies(CharacterModel? model)
	{
		return model is AyatsujiRoka;
	}
}

#if ROKA_DEV_DRIVE
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.NGame), "_Ready")]
internal static class PatchNGameReady
{
	private static void Postfix(MegaCrit.Sts2.Core.Nodes.NGame __instance)
	{
		try
		{
			Drive.Spawn(__instance);
		}
		catch (Exception ex)
		{
			GD.Print("[Roka] drive spawn failed: " + ex);
		}
	}
}
#endif

[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.AllCharacters), MethodType.Getter)]
internal static class PatchAllCharacters
{
	private static CharacterModel? _ours;

	private static CharacterModel? Ours()
	{
		if (_ours != null)
		{
			return _ours;
		}
		try
		{
			_ours = ModelDb.Character<AyatsujiRoka>();
		}
		catch (Exception)
		{
			// Called before ModelDb.Init has registered the content; try again on the next call.
		}
		return _ours;
	}

	private static void Postfix(ref IEnumerable<CharacterModel> __result)
	{
		CharacterModel? ours = Ours();
		if (ours == null || __result.Any((CharacterModel c) => c == ours))
		{
			return;
		}
		__result = __result.Concat(new CharacterModel[] { ours }).ToList();
	}
}

[HarmonyPatch(typeof(CharacterModel), "IconTexturePath", MethodType.Getter)]
internal static class PatchIconTexturePath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.IconTexture;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), "IconOutlineTexturePath", MethodType.Getter)]
internal static class PatchIconOutlineTexturePath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.IconOutlineTexture;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.EnergyCounterPath), MethodType.Getter)]
internal static class PatchEnergyCounterPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.EnergyCounter;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.MerchantAnimPath), MethodType.Getter)]
internal static class PatchMerchantAnimPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.MerchantAnim;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.RestSiteAnimPath), MethodType.Getter)]
internal static class PatchRestSiteAnimPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.RestSiteAnim;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CharacterSelectTransitionPath), MethodType.Getter)]
internal static class PatchTransitionPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.Transition;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.TrailPath), MethodType.Getter)]
internal static class PatchTrailPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.Trail;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), "ArmPointingTexturePath", MethodType.Getter)]
internal static class PatchArmPointPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.ArmPoint;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), "ArmRockTexturePath", MethodType.Getter)]
internal static class PatchArmRockPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.ArmRock;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), "ArmPaperTexturePath", MethodType.Getter)]
internal static class PatchArmPaperPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.ArmPaper;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), "ArmScissorsTexturePath", MethodType.Getter)]
internal static class PatchArmScissorsPath
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.ArmScissors;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CharacterSelectSfx), MethodType.Getter)]
internal static class PatchSelectSfx
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.SfxSelect;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.AttackSfx), MethodType.Getter)]
internal static class PatchAttackSfx
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.SfxAttack;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CastSfx), MethodType.Getter)]
internal static class PatchCastSfx
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.SfxCast;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.DeathSfx), MethodType.Getter)]
internal static class PatchDeathSfx
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.SfxDie;
		}
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CharacterTransitionSfx), MethodType.Getter)]
internal static class PatchWipeSfx
{
	private static void Postfix(CharacterModel __instance, ref string __result)
	{
		if (Redirect.Applies(__instance))
		{
			__result = Redirect.SfxWipe;
		}
	}
}

/// <summary>
/// The art for the character's own icon in the top bar / bestiary / run history.
/// </summary>
[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.IconTexture), MethodType.Getter)]
internal static class PatchIconTexture
{
	private static bool Prefix(CharacterModel __instance, ref Texture2D __result)
	{
		if (!Redirect.Applies(__instance))
		{
			return true;
		}
		__result = Art.Get("icon") ?? Art.Blank();
		return false;
	}
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.IconOutlineTexture), MethodType.Getter)]
internal static class PatchIconOutlineTexture
{
	private static bool Prefix(CharacterModel __instance, ref Texture2D __result)
	{
		if (!Redirect.Applies(__instance))
		{
			return true;
		}
		__result = Art.Get("icon_outline") ?? Art.Blank();
		return false;
	}
}

/// <summary>
/// The top-bar icon is a scene that ships with the base game and hard-codes Silent's texture, so the
/// instantiated node is retargeted at our own art.
/// </summary>
[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.Icon), MethodType.Getter)]
internal static class PatchCharacterIconScene
{
	private static void Postfix(CharacterModel __instance, ref Control? __result)
	{
		if (!Redirect.Applies(__instance) || __result == null)
		{
			return;
		}
		Texture2D? texture = Art.Get("icon");
		if (texture != null)
		{
			Retarget(__result, texture);
		}
	}

	private static void Retarget(Node node, Texture2D texture)
	{
		if (node is TextureRect rect)
		{
			rect.Texture = texture;
		}
		foreach (Node child in node.GetChildren())
		{
			Retarget(child, texture);
		}
	}
}

/// <summary>
/// 打击/防御 leave their art blank, 暗恋/释然 use the supplied artwork.
/// </summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.Portrait), MethodType.Getter)]
internal static class PatchCardPortrait
{
	private static bool Prefix(CardModel __instance, ref Texture2D __result)
	{
		if (__instance.Pool is not RokaCardPool)
		{
			return true;
		}

		// Cards with artwork of their own use it — status cards (脸红 / 心跳) included now that the
		// author drew them; the blank face is only for the ones still without art.
		Texture2D? art = Art.Get("card_" + __instance.Id.Entry.ToLowerInvariant());
		if (art != null)
		{
			__result = art;
			return false;
		}

		if (__instance.Type is CardType.Status or CardType.Curse)
		{
			__result = Art.Blank();
			return false;
		}

		// Cards that have no artwork of their own fall back to the generic per-type face the
		// author supplied, which keeps the hand readable instead of showing empty frames.
		string fallback = __instance.Type switch
		{
			CardType.Attack => "card_placeholder_attack",
			CardType.Power => "card_placeholder_power",
			_ => "card_placeholder_skill"
		};
		__result = Art.Get(fallback) ?? Art.Blank();
		return false;
	}
}

/// <summary>
/// Cards and powers explain the mod's own vocabulary (暗恋 / 释然 / 心酸 / 美妆 and the token
/// cards they refer to) with a hover bubble, exactly like the base game does for Weak.
/// </summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
internal static class PatchCardHoverTips
{
	private static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result)
	{
		if (__instance.Pool is not RokaCardPool)
		{
			return;
		}
		List<IHoverTip> tips = __result.ToList();
		Tips.Append(tips, SafeText(() => __instance.Description.GetFormattedText()));
		__result = tips;
	}

	internal static string? SafeText(Func<string> read)
	{
		try
		{
			return read();
		}
		catch (Exception)
		{
			return null;
		}
	}
}

[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.HoverTips), MethodType.Getter)]
internal static class PatchPowerHoverTips
{
	private static void Postfix(PowerModel __instance, ref IEnumerable<IHoverTip> __result)
	{
		if (__instance.GetType().Assembly != typeof(PatchPowerHoverTips).Assembly)
		{
			return;
		}
		List<IHoverTip> tips = __result.ToList();
		Tips.Append(tips, PatchCardHoverTips.SafeText(() => __instance.Description.GetFormattedText()));
		__result = tips;
	}
}

/// <summary>
/// The 暗恋/释然 icons in the power bar are left blank on purpose.
/// </summary>
[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.Icon), MethodType.Getter)]
internal static class PatchPowerIcon
{
	private static bool Prefix(PowerModel __instance, ref Texture2D __result)
	{
		if (__instance.GetType().Assembly != typeof(PatchPowerIcon).Assembly)
		{
			return true;
		}

		// A handful of powers ship with a picture (either the dedicated buff icon the author drew
		// or the head crop taken from that power's card art). The rest stay blank on purpose.
		Texture2D? art = Art.Get("icon_" + __instance.Id.Entry.ToLowerInvariant());
		__result = art ?? Art.Blank();
		return false;
	}
}

/// <summary>
/// The starter relic's icon comes from art\relic*.png. RelicModel.Icon and IconOutline are not
/// virtual (they load a resource path we do not ship), so both getters are replaced outright.
/// </summary>
internal static class RelicArt
{
	/// <summary>未寄出的信 -> relic*.png；不再会被寄出的信 -> relic_no_longer*.png。</summary>
	public static string Name(RelicModel model)
	{
		return model is NoLongerMailedLetter ? "relic_no_longer" : "relic";
	}
}

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.Icon), MethodType.Getter)]
internal static class PatchRelicIcon
{
	private static bool Prefix(RelicModel __instance, ref Texture2D __result)
	{
		if (__instance is not UnsentLetter)
		{
			return true;
		}
		__result = Art.Get(RelicArt.Name(__instance)) ?? Art.Blank();
		return false;
	}
}

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.IconOutline), MethodType.Getter)]
internal static class PatchRelicIconOutline
{
	private static bool Prefix(RelicModel __instance, ref Texture2D __result)
	{
		if (__instance is not UnsentLetter)
		{
			return true;
		}
		__result = Art.Get(RelicArt.Name(__instance) + "_outline") ?? Art.Blank();
		return false;
	}
}

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.BigIcon), MethodType.Getter)]
internal static class PatchRelicBigIcon
{
	private static bool Prefix(RelicModel __instance, ref Texture2D __result)
	{
		if (__instance is not UnsentLetter)
		{
			return true;
		}
		__result = Art.Get(RelicArt.Name(__instance)) ?? Art.Blank();
		return false;
	}
}

/// <summary>
/// Shop model: the merchant scene we ship is a plain Sprite2D, so skip the vanilla Spine boot-up
/// (which would wait forever for a skeleton that does not exist) and paint our body onto it.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter), "_Ready")]
internal static class PatchMerchantCharacterReady
{
	private static bool Prefix(MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter __instance)
	{
		if (__instance.GetChildCount() == 0 || __instance.GetChild(0) is not Sprite2D sprite)
		{
			return true;
		}
		Texture2D? texture = Art.Get(BodyArt.CurrentArt);
		if (texture == null)
		{
			return false;
		}
		sprite.Texture = texture;
		float height = texture.GetHeight();
		float scale = height > 0f ? 340f / height : 1f;
		sprite.Scale = new Vector2(scale, scale);
		sprite.Position = new Vector2(0f, -height * scale / 2f);
		return false;
	}
}

/// <summary>
/// Rest site: the vanilla scene is reused (it owns the hitbox, reticle and thought-bubble anchors), but
/// the borrowed Silent skeleton is hidden and our sitting sprite is planted on top of it.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter), nameof(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter.Create))]
internal static class PatchRestSiteCreate
{
	private static void Postfix(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter __result)
	{
		if (__result?.Player?.Character is not AyatsujiRoka)
		{
			return;
		}
		Texture2D? texture = Art.Get("rest");
		if (texture == null)
		{
			return;
		}
		foreach (Node child in __result.GetChildren())
		{
			if (child is Node2D visual && child.Name != "RokaRest")
			{
				visual.Visible = false;
			}
		}
		float height = texture.GetHeight();
		float scale = height > 0f ? 355f / height : 1f;
		Sprite2D sprite = new Sprite2D
		{
			Name = "RokaRest",
			Texture = texture,
			Scale = new Vector2(scale, scale),
			Position = new Vector2(26f, -height * scale * 0.5f - 16f)
		};
		__result.AddChild(sprite);
	}
}

/// <summary>
/// Give the in-combat body its texture (the scene itself is a plain Sprite2D, shipped in the pck).
/// </summary>
[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CreateVisuals))]
internal static class PatchCreateVisuals
{
	private static void Postfix(CharacterModel __instance, NCreatureVisuals __result)
	{
		if (!Redirect.Applies(__instance) || __result == null)
		{
			return;
		}
		// Picks 月读形态 automatically once the run has entered it (see BodyArt.CurrentArt), and the
		// dedicated chibi while the character select screen is the one building this preview.
		bool select = InCharacterSelect();
		BodyArt.Apply(__result, select ? 330f : 260f, select);
	}

	private static bool InCharacterSelect()
	{
		if (Engine.GetMainLoop() is not SceneTree tree)
		{
			return false;
		}
		return Contains(tree.Root, "NCharacterSelectScreen", 0);
	}

	private static bool Contains(Node node, string typeName, int depth)
	{
		if (depth > 12)
		{
			return false;
		}
		if (node.GetType().Name == typeName)
		{
			return true;
		}
		foreach (Node child in node.GetChildren())
		{
			if (Contains(child, typeName, depth + 1))
			{
				return true;
			}
		}
		return false;
	}
}

/// <summary>
/// Gives the summoned doll its texture, the same way the character body gets one.
/// </summary>
[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.CreateVisuals))]
internal static class PatchFoxDollVisuals
{
	private static void Postfix(MonsterModel __instance, NCreatureVisuals __result)
	{
		if (__instance is not FoxDollMonster || __result == null)
		{
			return;
		}
		Sprite2D? body = __result.GetNodeOrNull<Sprite2D>("%Visuals");
		Texture2D? texture = Art.Get("fox");
		if (body == null || texture == null)
		{
			return;
		}
		body.Texture = texture;
		float height = texture.GetHeight();
		float scale = height > 0f ? 150f / height : 1f;
		body.Scale = new Vector2(scale, scale);
		body.Position = new Vector2(0f, -height * scale / 2f);
	}
}

/// <summary>
/// The base game parks a pet 50 units to the right of its owner and 10 units lower, which is
/// close enough that the doll's health bar sits on top of Roka's. NCombatRoom.AddCreature is
/// where that placement happens for pets that are neither Osty nor Wuppy, so nudge ours out
/// once it has been placed.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
internal static class PatchFoxDollOffset
{
	private static void Postfix(NCombatRoom __instance, Creature creature)
	{
		if (creature.Monster is not FoxDollMonster)
		{
			return;
		}
		NCreature? node = __instance.GetCreatureNode(creature);
		if (node != null)
		{
			node.Position += new Vector2(160f, 45f);
		}
	}
}

/// <summary>
/// Commits every player's 美妆 carry once, when the combat closes. Patched onto the Hook aggregator rather
/// than onto the 美妆 power (a player whose power is already gone must still carry their stacks) and rather
/// than onto CombatManager.EndCombatInternal: measured on v0.115.0, the combat powers are already stripped by
/// the time EndCombatInternal returns, so a postfix there read 美妆 as 0 and wiped the carried value.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), nameof(MegaCrit.Sts2.Core.Hooks.Hook.AfterCombatEnd))]
internal static class PatchMakeupCarryCommit
{
	private static void Postfix(MegaCrit.Sts2.Core.Combat.ICombatState? combatState, ref System.Threading.Tasks.Task __result)
	{
		System.Threading.Tasks.Task inner = __result;
		__result = Chain(inner, combatState);
	}

	private static async System.Threading.Tasks.Task Chain(System.Threading.Tasks.Task inner, MegaCrit.Sts2.Core.Combat.ICombatState? combatState)
	{
		await inner;
#if ROKA_DEV_DRIVE
		Drive.Log($"commit: AfterCombatEnd players={combatState?.Players.Count.ToString() ?? "null"} makeup={(combatState == null ? "-" : string.Join(",", combatState.Players.Select(p => p.Character.Id.Entry + "=" + Fx.Makeup(p.Creature))))}");
#endif
		MakeupCarry.CommitAll(combatState);
	}
}

/// <summary>
/// Hands out each player's carried 美妆 (and its tiers/forms) at the start of every combat.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), nameof(MegaCrit.Sts2.Core.Hooks.Hook.BeforeCombatStart))]
internal static class PatchMakeupCarrySetup
{
	private static void Postfix(MegaCrit.Sts2.Core.Combat.ICombatState? combatState, ref System.Threading.Tasks.Task __result)
	{
#if ROKA_DEV_DRIVE
		Drive.Log($"carry: HOOK BeforeCombatStart fired state={(combatState == null ? "null" : combatState.Players.Count.ToString())}");
#endif
		System.Threading.Tasks.Task inner = __result;
		__result = Chain(inner, combatState);
	}

	private static async System.Threading.Tasks.Task Chain(System.Threading.Tasks.Task inner, MegaCrit.Sts2.Core.Combat.ICombatState? combatState)
	{
		await inner;
#if ROKA_DEV_DRIVE
		Drive.Log("carry: setup chain reached");
#endif
		if (combatState != null)
		{
			await MakeupCarry.SetUpCombat(combatState);
		}
	}
}

/// <summary>
/// Clears the per-run flags (暗恋是一个人的事情) when a new run starts, so they never leak between runs.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.NGame), nameof(MegaCrit.Sts2.Core.Nodes.NGame.StartNewSingleplayerRun))]
internal static class PatchResetRunFlags
{
	private static void Prefix()
	{
		RunFlags.Reset();
	}
}

/// <summary>
/// A multiplayer run never goes through <see cref="MegaCrit.Sts2.Core.Nodes.NGame.StartNewSingleplayerRun"/>,
/// so without these two patches the process-wide flags and the per-session carry mirror of a previous run
/// (绽放 / 月读 form, 美妆) leaked into the next co-op lobby, including the bootstrapper path that sets the
/// run up through <c>RunManager.SetUpNewMultiplayer</c> directly.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Runs.RunManager), nameof(MegaCrit.Sts2.Core.Runs.RunManager.SetUpNewMultiplayer))]
internal static class PatchResetRunFlagsMultiplayer
{
	private static void Prefix()
	{
		RunFlags.Reset();
	}
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Runs.RunManager), nameof(MegaCrit.Sts2.Core.Runs.RunManager.SetUpNewSingleplayer))]
internal static class PatchResetRunFlagsSingleplayer
{
	private static void Prefix()
	{
		RunFlags.Reset();
	}
}

/// <summary>
/// Loading a run restores the relic's carried 美妆 and the form powers, but <see cref="RunFlags"/> is a
/// static that is only written when a combat ends: feed it from the loaded players at once so the body art
/// used outside combat (merchant, select screens) already matches the saved form.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.NGame), nameof(MegaCrit.Sts2.Core.Nodes.NGame.LoadRun))]
internal static class PatchSyncRunFlagsOnLoad
{
	private static void Postfix(MegaCrit.Sts2.Core.Runs.RunState runState, ref System.Threading.Tasks.Task __result)
	{
		foreach (MegaCrit.Sts2.Core.Entities.Players.Player player in runState.Players)
		{
			if (!MakeupCarry.IsRoka(player))
			{
				continue;
			}
			(int makeup, bool tsukuyomi, bool blossom) = MakeupCarry.Read(player);
			RunFlags.Makeup = makeup;
			RunFlags.Tsukuyomi = tsukuyomi;
			RunFlags.Blossom = blossom;
		}
	}
}

/// <summary>
/// The vanilla progress manager switches over the seven built-in characters with a throwing default.
/// Winning an elite fight or a boss fight as 芦花 therefore threw
/// <c>ArgumentOutOfRangeException("character", …)</c> / <c>ArgumentException("Epoch with id '…'")</c>
/// in the middle of the victory flow, which left the game stuck on the combat screen forever.
/// 芦花 has no epochs of her own, so every character-progress epoch check is simply skipped for her.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Saves.Managers.ProgressSaveManager), "CheckFifteenElitesDefeatedEpoch")]
internal static class PatchEliteEpochCheck
{
	private static bool Prefix(MegaCrit.Sts2.Core.Entities.Players.Player localPlayer)
	{
		return localPlayer.Character is not AyatsujiRoka;
	}
}

/// <summary>详见 <see cref="PatchEliteEpochCheck"/>：15 boss 击杀的 epoch 检查同样会因未知角色抛异常。</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Saves.Managers.ProgressSaveManager), "CheckFifteenBossesDefeatedEpoch")]
internal static class PatchBossEpochCheck
{
	private static bool Prefix(MegaCrit.Sts2.Core.Entities.Players.Player localPlayer)
	{
		return localPlayer.Character is not AyatsujiRoka;
	}
}

/// <summary>
/// 详见 <see cref="PatchEliteEpochCheck"/>：这里按角色 entry 拼出 <c>&lt;ENTRY&gt;2_EPOCH</c> 之类的 id，
/// 芦花没有对应 epoch，`EpochModel.Get` 会抛 <c>ArgumentException</c>。
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Saves.Managers.ProgressSaveManager), "ObtainCharUnlockEpoch")]
internal static class PatchCharUnlockEpoch
{
	private static bool Prefix(MegaCrit.Sts2.Core.Entities.Players.Player localPlayer)
	{
		return localPlayer.Character is not AyatsujiRoka;
	}
}

/// <summary>
/// Fills in the character-select background once the scene has been added to the tree.
/// </summary>
[HarmonyPatch(typeof(GodotTreeExtensions), nameof(GodotTreeExtensions.AddChildSafely))]
internal static class PatchAddChildSafely
{
	private static void Postfix(Node parent, Node? child)
	{
#if ROKA_DEV_DRIVE
		if (Drive.Requested() && !Drive.Spawned)
		{
			SceneTree? tree2 = parent.GetTree();
			if (tree2 != null && tree2.Root.IsInsideTree() && parent.IsInsideTree())
			{
				Drive.Spawn(tree2.Root);
			}
		}
#endif
		if (child == null)
		{
			return;
		}
		TextureRect? bg = child.GetNodeOrNull<TextureRect>("%RokaBg");
		Texture2D? texture = Art.Get("select_bg");
		if (bg != null && texture != null)
		{
			bg.Texture = texture;
		}
	}
}

/// <summary>
/// The character-select button portrait is a CompressedTexture2D in the base game; ours cannot be one,
/// so the texture is swapped on every frame the button is alive.
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectButton), "_Process")]
internal static class PatchSelectButtonIcon
{
	private static void Postfix(NCharacterSelectButton __instance)
	{
		if (__instance.Character is not AyatsujiRoka)
		{
			return;
		}
		TextureRect? icon = __instance.GetNodeOrNull<TextureRect>("%Icon");
		Texture2D? texture = Art.Get("icon");
		if (icon != null && texture != null && icon.Texture != texture)
		{
			icon.Texture = texture;
		}
	}
}

/// <summary>
/// 古老牙齿 has no idea about 剪碎: its transformation table is a private dictionary of base-game cards.
/// The whole setup is therefore taken over when the deck still holds 释然, which is what 芦花 transcends.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth), nameof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth.SetupForPlayer))]
internal static class PatchArchaicToothSetup
{
	private static bool Prefix(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth __instance, MegaCrit.Sts2.Core.Entities.Players.Player player, ref bool __result)
	{
		CardModel? relief = player.Deck.Cards.FirstOrDefault(c => c is Relief);
		if (relief == null)
		{
			return true;
		}
		CardModel shred = player.RunState.CreateCard(ModelDb.Card<Shred>(), player);
		if (relief.IsUpgraded)
		{
			MegaCrit.Sts2.Core.Commands.CardCmd.Upgrade(shred);
		}
		__instance.SetupForTests(relief.ToSerializable(), shred.ToSerializable());
		__result = true;
		return false;
	}
}

/// <summary>
/// 古老牙齿 actually hands the transformed card over in AfterObtained, which looks the starter card up in the
/// vanilla-only table and would dereference null for 芦花 (释然 is not in it). Do the swap ourselves.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth), nameof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth.AfterObtained))]
internal static class PatchArchaicToothObtained
{
	private static bool Prefix(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth __instance)
	{
		if (__instance.Owner?.Character is not AyatsujiRoka)
		{
			return true;
		}
		CardModel? relief = __instance.Owner.Deck.Cards.FirstOrDefault(c => c is Relief);
		if (relief == null)
		{
			return false;
		}
		CardModel shred = __instance.Owner.RunState.CreateCard(ModelDb.Card<Shred>(), __instance.Owner);
		if (relief.IsUpgraded)
		{
			MegaCrit.Sts2.Core.Commands.CardCmd.Upgrade(shred);
		}
		TaskHelper.RunSafely(MegaCrit.Sts2.Core.Commands.CardCmd.Transform(relief, shred));
		return false;
	}
}

/// <summary>尘封魔典 must offer 追忆 to 芦花: the vanilla picker only skips vanilla's transform targets, so 剪碎 would win the roll.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.DustyTome), nameof(MegaCrit.Sts2.Core.Models.Relics.DustyTome.SetupForPlayer))]
internal static class PatchDustyTomeSetup
{
	private static bool Prefix(MegaCrit.Sts2.Core.Models.Relics.DustyTome __instance, MegaCrit.Sts2.Core.Entities.Players.Player player)
	{
		if (player.Character is not AyatsujiRoka)
		{
			return true;
		}
		List<CardModel> candidates = (from c in player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			where c.Rarity == CardRarity.Ancient && c is not Shred && c is not HungryStreamer
			select c).ToList();
		CardModel? picked = player.PlayerRng.Rewards.NextItem(candidates);
		__instance.AncientCard = picked?.Id;
		return false;
	}
}

/// <summary>Keeps 剪碎 out of 尘封魔典, which offers any ancient card that 古老牙齿 does not transform into.</summary>[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth), nameof(MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth.TranscendenceCards), MethodType.Getter)]
internal static class PatchArchaicToothCards
{
	private static void Postfix(ref List<CardModel> __result)
	{
		__result = __result.Concat(new CardModel[] { ModelDb.Card<Shred>() }).ToList();
	}
}

/// <summary>欧洛巴斯之触 refines the starter relic; 芦花's refinement is its own relic.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas), nameof(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas.GetUpgradedStarterRelic))]
internal static class PatchTouchOfOrobasRelic
{
	private static void Postfix(RelicModel starterRelic, ref RelicModel __result)
	{
		if (starterRelic is UnsentLetter letter)
		{
			// The refined relic is a brand-new model, so anything the old one was carrying (美妆 stacks and the
			// 月读 form) has to be handed over explicitly - otherwise picking up 欧洛巴斯之触 looked like it
			// wiped the 美妆 count.
			NoLongerMailedLetter upgraded = (NoLongerMailedLetter)ModelDb.Relic<NoLongerMailedLetter>().ToMutable();
			upgraded.CarriedMakeup = letter.CarriedMakeup;
			upgraded.InTsukuyomi = letter.InTsukuyomi;
			__result = upgraded;
		}
	}
}

/// <summary>
/// 欧洛巴斯之触 only keeps the ModelId of whatever GetUpgradedStarterRelic returned and then builds a fresh
/// relic from it, so the 美妆 / 月读 state copied above is thrown away. Swap the relic in ourselves instead,
/// carrying the old relic's save state across.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas), nameof(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas.AfterObtained))]
internal static class PatchTouchOfOrobasObtained
{
	private static bool Prefix(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas __instance, ref System.Threading.Tasks.Task __result)
	{
		if (__instance.Owner?.Character is not AyatsujiRoka)
		{
			return true;
		}
		UnsentLetter? letter = __instance.Owner.Relics.OfType<UnsentLetter>().FirstOrDefault();
		if (letter == null)
		{
			return true;
		}
		NoLongerMailedLetter upgraded = (NoLongerMailedLetter)ModelDb.Relic<NoLongerMailedLetter>().ToMutable();
		upgraded.CarriedMakeup = letter.CarriedMakeup;
		upgraded.InTsukuyomi = letter.InTsukuyomi;
		__result = MegaCrit.Sts2.Core.Commands.RelicCmd.Replace(letter, upgraded);
		return false;
	}
}

#if ROKA_DEV_DRIVE
/// <summary>Dev-only: trick the game into writing current_run.save for a self-driven run.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Runs.RunManager), nameof(MegaCrit.Sts2.Core.Runs.RunManager.ShouldSave), MethodType.Getter)]
internal static class PatchForceShouldSave
{
	private static bool Prefix(ref bool __result)
	{
		if (!Drive.Requested())
		{
			return true;
		}
		__result = true;
		return false;
	}
}
#endif

/// <summary>
/// "Once per turn" cards such as 翻找 are cleared here: the player's turn number is bumped once per player turn
/// (extra turns included), which is exactly the granularity those cards want.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Entities.Players.PlayerCombatState), nameof(MegaCrit.Sts2.Core.Entities.Players.PlayerCombatState.IncrementTurnNumber))]
internal static class PatchTurnNumberIncrement
{
	private static void Postfix()
	{
		TurnFlags.Reset();
	}
}

/// <summary>
/// 决战 is drawn with the ancient card layout (portrait spilling out of the frame) while staying a normal
/// 白卡, so it keeps showing up in card rewards. The whole ancient branch of NCard.Reload is re-applied
/// for that one entry: portraits, border, text background and the name banner, all taken from the model.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Cards.NCard), "Reload")]
internal static class PatchAncientLook
{
	private const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

	/// <summary>
	/// Cards whose artwork is painted tall for the ancient (full-bleed) frame, but which must keep
	/// their normal rarity so they still show up in card rewards.
	/// </summary>
	private static readonly System.Collections.Generic.HashSet<string> OutOfFrame = new System.Collections.Generic.HashSet<string>
	{
		"FINAL_BATTLE",
		"LOVER_SUMMON",
		"HEART_CUT",
		"IM_THE_ONE",
		"BESTIE_GIRLFRIEND",
		"FINAL_ROKA_FANTASY",
		"LOSER_FORM",
		"COMPANY",
		"CHILDHOOD_FRIEND"
	};

	private static TextureRect? Node(NCard card, string field)
	{
		return typeof(NCard).GetField(field, Private)?.GetValue(card) as TextureRect;
	}

	private static Texture2D? TextBackground(CardType type)
	{
		string suffix = type switch
		{
			CardType.Attack => "attack",
			CardType.Power => "power",
			_ => "skill"
		};
		return ResourceLoader.Load<Texture2D>(ImageHelper.GetImagePath("atlases/compressed_atlas.sprites/ancient_text_bg_" + suffix + ".tres"), null, ResourceLoader.CacheMode.Reuse);
	}

	private static void Postfix(NCard __instance)
	{
		CardModel? model = __instance.Model;
		if (model == null || model.Rarity == CardRarity.Ancient || !OutOfFrame.Contains(model.Id.Entry))
		{
			return;
		}

		TextureRect? portrait = Node(__instance, "_portrait");
		TextureRect? portraitBorder = Node(__instance, "_portraitBorder");
		TextureRect? frame = Node(__instance, "_frame");
		TextureRect? banner = Node(__instance, "_banner");
		TextureRect? ancientPortrait = Node(__instance, "_ancientPortrait");
		TextureRect? ancientBorder = Node(__instance, "_ancientBorder");
		TextureRect? ancientTextBg = Node(__instance, "_ancientTextBg");
		TextureRect? ancientBanner = Node(__instance, "_ancientBanner");
		if (ancientPortrait == null || ancientBorder == null || ancientTextBg == null)
		{
			return;
		}

		if (portrait != null)
		{
			portrait.Visible = false;
		}
		if (portraitBorder != null)
		{
			portraitBorder.Visible = false;
		}
		if (frame != null)
		{
			frame.Visible = false;
		}
		if (banner != null)
		{
			banner.Visible = false;
		}

		ancientPortrait.Texture = model.Portrait;
		ancientPortrait.Visible = true;
		ancientBorder.Texture = model.AncientBorder;
		ancientBorder.Visible = true;
		ancientTextBg.Texture = TextBackground(model.Type);
		ancientTextBg.Visible = true;
		if (ancientBanner != null)
		{
			ancientBanner.Visible = true;
		}
	}
}

/// <summary>
/// 活力 (赤牛 / VigorPower) is "your next 攻击牌 deals extra damage", but the base game hands the bonus to
/// *any* Move damage the owner deals whose card source matches, and only consumes the stacks from an
/// AttackCommand. Damage our powers deal (控制欲, 狐咬人, 失恋阵线联盟's reflection) goes through
/// CreatureCmd.Damage with no card behind it, so it collected the bonus and never paid for it. Restrict the
/// power to real card damage.
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.Powers.VigorPower), nameof(MegaCrit.Sts2.Core.Models.Powers.VigorPower.ModifyDamageAdditive))]
internal static class PatchVigorCardDamageOnly
{
	private static bool Prefix(
		Creature? target,
		decimal amount,
		MegaCrit.Sts2.Core.ValueProps.ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay,
		ref decimal __result)
	{
		if (cardSource != null)
		{
			return true;
		}
		__result = 0m;
		return false;
	}
}
