using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using Roka.Cards;
using Roka.Powers;

namespace Roka.Relics;

/// <summary>
/// 未寄出的信 - 绫紬芦花's starter relic.
///
/// When combat begins: 2 stacks of 暗恋, the 美妆 you carried in from the last fight, and the tiered payout
/// that 美妆 stacks buy (力量 / 敏捷 / 全体释然 / 暗恋, and 月读形态 at 50). A doll is summoned at the start of
/// every one of your turns, and when the enemy side finishes its turn while the doll is still alive it soothes
/// one random debuff off you. Combat card rewards always include one 打扮 card.
///
/// The relic also has to exist for a structural reason: the character select screen reads
/// StartingRelics[0] unconditionally, so a character with an empty relic list throws there.
/// </summary>
public class UnsentLetter : RelicModel
{
	/// <summary>
	/// The combat this relic has already set up (初动暗恋 + 召唤). Per relic, not static: two 芦花 in one co-op
	/// game each own a copy, and a shared field made the second player skip their whole opening.
	/// </summary>
	protected ICombatState? _stagedCombat;

	private const int StrengthAt = 10;

	private const int DexterityAt = 20;

	private const int ReliefAt = 30;

	private const int CrushAt = 40;

	private const int TsukuyomiAt = 50;

	public override RelicRarity Rarity => RelicRarity.Starter;

	// The icon is a PNG shipped next to the DLL and loaded at runtime, so Icon/IconOutline/BigIcon
	// are patched for this type (see Patches.cs) instead of pointing at a missing resource path.

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<SecretCrushPower>(2m),
		new SummonVar(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<SecretCrushPower>(null),
		HoverTipFactory.FromPower<MakeupPower>(null),
		Tips.FoxDollTip()
	};

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		Player player = base.Owner;
		// 敌方回合开始时，召唤1：the doll is kept alive (or brought back) every enemy turn.
		if (side == CombatSide.Enemy)
		{
			Flash();
			await FoxDoll.Summon(choiceContext, player, base.DynamicVars.Summon.BaseValue, this);
			return;
		}
		if (!participants.Contains(player.Creature))
		{
			return;
		}
		Flash();
		// First player turn of a fight. TurnNumber is not usable here: it keeps counting across combats,
		// so the combat instance itself is what tells us whether this fight has been set up already.
		if (player.PlayerCombatState != null && !ReferenceEquals(_stagedCombat, combatState))
		{
			_stagedCombat = combatState;
			// A combat resumed from a save re-runs this hook with its powers restored, so the opening stacks
			// are only handed out when the player has none (same reason as the 美妆 guard below).
			if (Fx.Crush(base.Owner.Creature) <= 0)
			{
				await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, null);
			}
			// 美妆 carry + tiers are handled for every player by MakeupCarry at BeforeCombatStart.
			// 战斗开始时，召唤1 (the per-turn summons are on the enemy side only).
			await FoxDoll.Summon(choiceContext, player, base.DynamicVars.Summon.BaseValue, this);
		}
	}

	/// <summary>
	/// 美妆 survives between combats, so it is re-applied here and then pays out in tiers. At 50 stacks the run
	/// enters 月读形态: the stacks are spent, the form is kept for the rest of the run and 暴力美学+ is handed over.
	/// </summary>
	/// <summary>
	/// 美妆 carried into the next combat. Saved with the run through the relic, so both a mid-combat save
	/// and a full restart keep the real number instead of a session-only mirror.
	/// </summary>
	[SavedProperty]
	public int CarriedMakeup { get; set; }

	/// <summary>月读形态 lasts for the rest of the run, so it is saved the same way.</summary>
	[SavedProperty]
	public bool InTsukuyomi { get; set; }

	/// <summary>绽放形态 - the second evolution - is permanent too.</summary>
	[SavedProperty]
	public bool InBlossom { get; set; }

	/// <summary>Writes the carried stacks back to the relic (called when a combat ends).</summary>
	internal void StoreCarry(int makeup, bool tsukuyomi, bool blossom)
	{
#if ROKA_DEV_DRIVE
		Drive.Log($"letter: StoreCarry makeup={makeup} tsuk={tsukuyomi} blossom={blossom} inst={GetHashCode()}");
#endif
		CarriedMakeup = makeup > 0 ? makeup : 0;
		InTsukuyomi = tsukuyomi;
		InBlossom = blossom;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Enemy)
		{
			return;
		}
		// Mod Config switch: the doll's default 净化 can be turned off. Only this relic-granted path is gated;
		// 失恋阵线联盟 (HeartbreakAlliancePower) runs its own purification on the player turn end and stays active.
		if (!Settings.FoxDollPurify)
		{
			return;
		}
		Player player = base.Owner;
		if (!FoxDoll.Alive(player))
		{
			return;
		}
		// "Purify one debuff" = wipe that debuff completely; see Fx.CleanableDebuffs for the exact rules
		// (negative 力量/敏捷 count, 心酸/释然 are off the table while 追忆 flips them into boons).
		List<PowerModel> debuffs = Fx.CleanableDebuffs(base.Owner.Creature);
		if (debuffs.Count == 0)
		{
			return;
		}
		Flash();
		PowerModel chosen = debuffs[Fx.Selection(base.Owner).NextInt(debuffs.Count)];
		await PowerCmd.Remove(chosen);
	}

	/// <summary>每当你消耗一张卡，召唤 1（不再会被寄出的信继承同样的机制）。</summary>
	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != base.Owner || base.Owner.Creature is not { IsAlive: true })
		{
			return;
		}
		Flash();
		await FoxDoll.Summon(choiceContext, base.Owner, 1m, this);
	}

	/// <summary>
	/// Adds a whole extra card reward slot (the way 转经轮 does) rather than squeezing one more option into the
	/// normal three-card pick (which is what 吃不完的糖 does). The extra slot holds exactly one 打扮 card, so
	/// every fight reliably hands out one more 美妆 source.
	/// </summary>
	public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
	{
		if (base.Owner != player)
		{
			return false;
		}
		if (room == null)
		{
			return false;
		}
		if (room.RoomType != RoomType.Monster && room.RoomType != RoomType.Elite && room.RoomType != RoomType.Boss)
		{
			return false;
		}
		CardModel canonical = Fx.Rewards(player).NextInt(4) switch
		{
			0 => ModelDb.Card<Cosmetics>(),
			1 => ModelDb.Card<MakeupBag>(),
			2 => ModelDb.Card<FloweryFist>(),
			_ => ModelDb.Card<Charm>()
		};
		CardModel card = player.RunState.CreateCard(canonical, player);
		// 月读形态 upgrades every extra 打扮 reward, so the fight keeps feeding the 美妆 engine. Read it off
		// this player (the relic's own saved flag, or the power mid-combat) rather than the run-wide flag:
		// with two 芦花 in a co-op game the run-wide one is last-writer-wins and upgraded both players' rewards.
		bool inTsukuyomi = InTsukuyomi || base.Owner.Creature?.HasPower<TsukuyomiPower>() == true;
		if (inTsukuyomi && card.IsUpgradable)
		{
			card.UpgradeInternal();
			card.FinalizeUpgradeInternal();
		}
		CardCreationOptions rerollOptions = CardCreationOptions.ForRoom(player, room.RoomType).WithFlags(CardCreationFlags.IsFromCombat);
		rewards.Add(new CardReward(new CardModel[1] { card }, CardCreationSource.Encounter, player, rerollOptions));
		return true;
	}
}
