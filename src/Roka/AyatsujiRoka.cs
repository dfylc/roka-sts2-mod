using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using Roka.Cards;
using Roka.Relics;

namespace Roka;

/// <summary>
/// 绫紬芦花 (Ayatsuji Roka).
/// </summary>
public sealed class AyatsujiRoka : CharacterModel
{
	public override Color NameColor => new Color("E88AAE");

	/// <summary>
	/// The line the player draws on the map. CharacterModel defaults it to black, which made 芦花's pencil
	/// look like the base game's; every vanilla character overrides it with its own hue.
	/// </summary>
	public override Color MapDrawingColor => new Color("E88AAE");

	/// <summary>
	/// The arrow drawn from 芦花 to the enemy she is targeting (in co-op it is also what the other players
	/// see), and its outline. Also black by default - vanilla characters give it their own hue.
	/// </summary>
	public override Color RemoteTargetingLineColor => new Color("E88AAEFF");

	public override Color RemoteTargetingLineOutline => new Color("6E2F48FF");

	public override CharacterGender Gender => CharacterGender.Feminine;

	protected override CharacterModel? UnlocksAfterRunAs => null;

	public override int StartingHp => 75;

	public override int StartingGold => 99;

	public override CardPoolModel CardPool => ModelDb.CardPool<RokaCardPool>();

	public override RelicPoolModel RelicPool => ModelDb.RelicPool<RokaRelicPool>();

	// Shared (colourless) potions only: borrowing SilentPotionPool would also hand out Silent's
	// character-exclusive potions, which belong to her alone.
	public override PotionPoolModel PotionPool => ModelDb.PotionPool<SharedPotionPool>();

	public override IEnumerable<CardModel> StartingDeck => new CardModel[]
	{
		ModelDb.Card<StrikeRoka>(),
		ModelDb.Card<StrikeRoka>(),
		ModelDb.Card<StrikeRoka>(),
		ModelDb.Card<StrikeRoka>(),
		ModelDb.Card<DefendRoka>(),
		ModelDb.Card<DefendRoka>(),
		ModelDb.Card<DefendRoka>(),
		ModelDb.Card<DefendRoka>(),
		ModelDb.Card<SecretCrush>(),
		ModelDb.Card<Relief>()
	};

	// A character must start with at least one relic: the character select screen reads
	// StartingRelics[0] unconditionally and throws on an empty list.
	public override IReadOnlyList<RelicModel> StartingRelics => new RelicModel[]
	{
		ModelDb.Relic<UnsentLetter>()
	};

	public override float AttackAnimDelay => 0.15f;

	public override float CastAnimDelay => 0.15f;

	public override List<string> GetArchitectAttackVfx()
	{
		return new List<string> { "vfx/vfx_attack_slash" };
	}

	// Everything the base game would look up under "ayatsuji_roka" is redirected to the Silent assets
	// (via Harmony, see Patches.cs). These four getters are virtual, so they are overridden here.
	protected override string IconPath => SceneHelper.GetScenePath("ui/character_icons/silent_icon");

	protected override string CharacterSelectIconPath => ImageHelper.GetImagePath("packed/character_select/char_select_silent.png");

	protected override string CharacterSelectLockedIconPath => ImageHelper.GetImagePath("packed/character_select/char_select_silent_locked.png");

	protected override string MapMarkerPath => ImageHelper.GetImagePath("packed/map/icons/map_marker_silent.png");
}
