using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using Roka.Cards;
using Roka.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka;

/// <summary>
/// Small wrappers over the game's command classes, so 67 cards stay readable.
///
/// Damage and block always resolve before buffs/debuffs are applied; every card honours that by calling
/// the helpers in that order.
/// </summary>
public static class Fx
{
	// ---------- damage / block ----------

	public static async Task Hit(PlayerChoiceContext ctx, CardModel card, CardPlay? play, Creature target, decimal damage, int hits = 1)
	{
		await DamageCmd.Attack(damage)
			.FromCard(card, play)
			.Targeting(target)
			.WithHitCount(hits)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(ctx);
	}

	public static async Task HitAll(PlayerChoiceContext ctx, CardModel card, CardPlay? play, decimal damage, int hits = 1)
	{
		ICombatState? state = card.CombatState;
		if (state == null)
		{
			return;
		}
		await DamageCmd.Attack(damage)
			.FromCard(card, play)
			.TargetingAllOpponents(state)
			.WithHitCount(hits)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(ctx);
	}

	public static async Task Block(PlayerChoiceContext ctx, CardModel card, CardPlay? play, decimal amount)
	{
		await CreatureCmd.GainBlock(card.Owner.Creature, amount, ValueProp.Move, play);
	}

	public static async Task BlockFor(PlayerChoiceContext ctx, Player player, decimal amount)
	{
		await CreatureCmd.GainBlock(player.Creature, amount, ValueProp.Move, null);
	}

	// ---------- the four mechanics ----------

	public static int Stacks<T>(Creature? creature) where T : PowerModel
	{
		return creature?.GetPowerAmount<T>() ?? 0;
	}

	/// <summary>
	/// 暗恋 as the cards see it. In 绽放形态 the stacks live on 后来 instead, and 后来 behaves exactly
	/// like 暗恋, so every reader counts both.
	/// </summary>
	public static int Crush(Creature? creature)
	{
		return Stacks<SecretCrushPower>(creature) + Stacks<HoulaiPower>(creature);
	}

	/// <summary>释然 as the cards see it (暗恋 and 释然 both become 后来 in 绽放形态).</summary>
	public static int Relief(Creature? creature)
	{
		return Stacks<ReliefPower>(creature) + Stacks<HoulaiPower>(creature);
	}

	/// <summary>暗恋 stacks only — used when converting at the 绽放形态 entry, never for card logic.</summary>
	private static int CrushRaw(Creature? creature)
	{
		return Stacks<SecretCrushPower>(creature);
	}

	/// <summary>释然 stacks only — used when converting at the 绽放形态 entry.</summary>
	private static int ReliefRaw(Creature? creature)
	{
		return Stacks<ReliefPower>(creature);
	}

	public static int Heartache(Creature? creature)
	{
		return Stacks<HeartachePower>(creature);
	}

	/// <summary>
	/// The debuffs the doll's 净化 may wipe, in its single canonical form. A negative stack of a buff-style power
	/// (力量/敏捷 dropped by something like 乐嘉之母) counts as a debuff in practice. While 绫紬芦花的追忆 is up the
	/// owner treats 心酸 and 释然 as boons, so those are never offered for purification — otherwise the relic would
	/// keep stripping the player's own upside.
	/// </summary>
	public static List<PowerModel> CleanableDebuffs(Creature? owner)
	{
		if (owner == null)
		{
			return new List<PowerModel>();
		}
		bool flipped = owner.HasPower<RokaMemoryPower>();
		return owner.Powers
			.Where(p => p.Type == PowerType.Debuff || (p is StrengthPower || p is DexterityPower))
			.Where(p => p.Type == PowerType.Debuff ? p.Amount > 0m : p.Amount < 0m)
			.Where(p => !(flipped && (p is HeartachePower || p is ReliefPower)))
			.ToList();
	}

	public static int Makeup(Creature? creature)
	{
		return Stacks<MakeupPower>(creature);
	}

	public static async Task GainCrush(PlayerChoiceContext ctx, Creature target, decimal amount, AbstractModel? source)
	{
		// 绽放形态: 暗恋 turns into 后来 on the player, which behaves exactly like 暗恋 did.
		if (amount > 0m && target.HasPower<BlossomPower>())
		{
			await GainHoulai(ctx, target, amount, source);
			return;
		}
		await PowerCmd.Apply<SecretCrushPower>(ctx, target, amount, Applier(source), source as CardModel);
	}

	public static async Task GainRelief(PlayerChoiceContext ctx, Creature target, decimal amount, AbstractModel? source)
	{
		if (amount > 0m && target.HasPower<BlossomPower>())
		{
			await GainHoulai(ctx, target, amount, source);
			return;
		}
		await PowerCmd.Apply<ReliefPower>(ctx, target, amount, Applier(source), source as CardModel);
	}

	public static async Task GainHoulai(PlayerChoiceContext ctx, Creature target, decimal amount, AbstractModel? source)
	{
		await PowerCmd.Apply<HoulaiPower>(ctx, target, amount, Applier(source), source as CardModel);
	}

	/// <summary>
	/// 绽放形态's entry: every existing 暗恋 and 释然 becomes 后来 (one stack for one stack).
	/// </summary>
	public static async Task ConvertToHoulai(PlayerChoiceContext ctx, Creature target)
	{
		int total = CrushRaw(target) + ReliefRaw(target);
		PowerModel? crush = target.GetPower<SecretCrushPower>();
		if (crush != null)
		{
			await PowerCmd.Remove(crush);
		}
		PowerModel? relief = target.GetPower<ReliefPower>();
		if (relief != null)
		{
			await PowerCmd.Remove(relief);
		}
		if (total > 0)
		{
			await GainHoulai(ctx, target, total, null);
		}
	}

	public static async Task GainHeartache(PlayerChoiceContext ctx, Creature target, decimal amount, AbstractModel? source)
	{
		await PowerCmd.Apply<HeartachePower>(ctx, target, amount, Applier(source), source as CardModel);
	}

	public static async Task GainMakeup(PlayerChoiceContext ctx, Creature target, decimal amount, AbstractModel? source)
	{
		await PowerCmd.Apply<MakeupPower>(ctx, target, amount, Applier(source), source as CardModel);
		MakeupCarry.Mirror(target);
		if (amount > 0m)
		{
			await MakeupCarry.TryEvolve(ctx, target);
		}
	}

	/// <summary>
	/// 美妆 gained from a 打扮 card. In 月读形态 every 打扮 pays double, which is why the 打扮 cards go
	/// through here instead of calling <see cref="GainMakeup"/> with their printed number.
	/// </summary>
	public static async Task GainOutfitMakeup(PlayerChoiceContext ctx, Creature owner, decimal amount, AbstractModel? source)
	{
		// The form lives on the creature (月读/绽放 powers), which is part of the synced combat state. The
		// static RunFlags is process-wide, so in co-op it would double the *other* player's 打扮 as well.
		bool inForm = owner.HasPower<TsukuyomiPower>() || owner.HasPower<BlossomPower>();
		decimal total = inForm ? amount * 2m : amount;
		await GainMakeup(ctx, owner, total, source);
	}

	private static Creature? Applier(AbstractModel? source)
	{
		// Powers and relics apply stacks too (决战 / 败犬故事会 / 不曾开始的初恋 / 追忆 / 重寄的信); 心潮澎湃 and
		// 心动 decide "we applied 释然 to the enemy" from this applier, so a non-card source must still name
		// its owner instead of falling back to null.
		return source switch
		{
			CardModel card => card.Owner?.Creature,
			PowerModel power => power.Owner,
			RelicModel relic => relic.Owner?.Creature,
			_ => null
		};
	}

	/// <summary>Remove up to <paramref name="amount"/> stacks, never going below zero.</summary>
	public static async Task Spend<T>(PlayerChoiceContext ctx, Creature target, decimal amount, CardModel? source) where T : PowerModel
	{
		PowerModel? power = target.GetPower<T>();
		if (power == null || amount <= 0m)
		{
			return;
		}
		decimal spend = System.Math.Min(amount, power.Amount);
		if (spend <= 0m)
		{
			return;
		}
		await PowerCmd.ModifyAmount(ctx, power, -spend, source?.Owner?.Creature, source);
	}

	public static async Task SpendCrush(PlayerChoiceContext ctx, Creature target, decimal amount, CardModel? source)
	{
		// 绽放形态: the player's 暗恋 pool is 后来 now, so the cost is paid out of it.
		if (target.HasPower<BlossomPower>())
		{
			await Spend<HoulaiPower>(ctx, target, amount, source);
			return;
		}
		await Spend<SecretCrushPower>(ctx, target, amount, source);
	}

	public static async Task SpendRelief(PlayerChoiceContext ctx, Creature target, decimal amount, CardModel? source)
	{
		if (target.HasPower<BlossomPower>())
		{
			await Spend<HoulaiPower>(ctx, target, amount, source);
			return;
		}
		await Spend<ReliefPower>(ctx, target, amount, source);
	}

	public static async Task SpendMakeup(PlayerChoiceContext ctx, Creature target, decimal amount, CardModel? source)
	{
		await Spend<MakeupPower>(ctx, target, amount, source);
	}

	/// <summary>One tick of 心酸 damage. Unblockable and unpowered, like poison.</summary>
	public static async Task HeartacheTick(PlayerChoiceContext ctx, Creature target, decimal amount)
	{
		if (amount <= 0m || target.IsDead)
		{
			return;
		}
		// 绽放形态: "你将免疫心酸的伤害" - the stacks stay, they just stop hurting.
		if (target.HasPower<BlossomPower>())
		{
			return;
		}
		await HeartacheHit(ctx, target, amount);
		// 梅雨季 asks for one extra settle of the same 心酸 damage per stacked copy.
		int extra = RainySeasonStacks(target);
		for (int i = 0; i < extra && !target.IsDead; i++)
		{
			await HeartacheHit(ctx, target, amount);
		}
	}

	private static async Task HeartacheHit(PlayerChoiceContext ctx, Creature target, decimal amount)
	{
		await CreatureCmd.Damage(ctx, target, amount, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, (Creature?)null, (CardModel?)null, (CardPlay?)null);
	}

	private static int RainySeasonStacks(Creature creature)
	{
		return creature.CombatState?.Players.Sum(player => Stacks<RainySeasonPower>(player.Creature)) ?? 0;
	}

	// ---------- damage from powers (能力牌) ----------

	private static int _powerDamageDepth;

	/// <summary>
	/// True while a damage call started by one of our powers (控制欲 / 狐，咬人 / 失恋阵线联盟) is resolving.
	/// 暗恋 and 释然 deliberately ignore this damage: power cards do not get their attack bonus or penalty.
	/// </summary>
	internal static bool InPowerDamage => _powerDamageDepth > 0;

	public static async Task PowerDamage(PlayerChoiceContext ctx, Creature target, decimal amount, Creature dealer)
	{
		_powerDamageDepth++;
		try
		{
			await CreatureCmd.Damage(ctx, target, amount, ValueProp.Move, dealer, (CardModel?)null, (CardPlay?)null);
		}
		finally
		{
			_powerDamageDepth--;
		}
	}

	// ---------- target lists ----------

	public static List<Creature> Enemies(this CardModel card)
	{
		return card.CombatState?.HittableEnemies.ToList() ?? new List<Creature>();
	}

	/// <summary>Every living creature in the fight, allies included (场上所有单位).</summary>
	public static List<Creature> EveryCreature(this CardModel card)
	{
		ICombatState? state = card.CombatState;
		if (state == null)
		{
			return new List<Creature>();
		}
		return state.Creatures.Where(c => c.IsAlive).ToList();
	}

	// ---------- cards ----------

	public static async Task Draw(PlayerChoiceContext ctx, CardModel card, decimal count)
	{
		await CardPileCmd.Draw(ctx, count, card.Owner);
	}

	/// <summary>Put a token card (粉底液/脸红/心跳) into the player's hand.</summary>
	public static async Task AddToken<T>(PlayerChoiceContext ctx, Player owner, ICombatState? state, int count) where T : CardModel
	{
		if (state == null || count <= 0 || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}
		List<CardModel> cards = new List<CardModel>();
		for (int i = 0; i < count; i++)
		{
			cards.Add(state.CreateCard<T>(owner));
		}
		await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, owner);
	}

	public static async Task ApplyToAllEnemies<T>(PlayerChoiceContext ctx, CardModel card, decimal amount) where T : PowerModel
	{
		foreach (Creature enemy in card.Enemies())
		{
			await PowerCmd.Apply<T>(ctx, enemy, amount, card.Owner?.Creature, card);
		}
	}

	public static async Task ApplyToAllCreatures<T>(PlayerChoiceContext ctx, CardModel card, decimal amount) where T : PowerModel
	{
		foreach (Creature creature in card.EveryCreature())
		{
			await PowerCmd.Apply<T>(ctx, creature, amount, card.Owner?.Creature, card);
		}
	}

	/// <summary>Best-effort exhaust of a chosen card from hand; returns the chosen card when one was picked.</summary>
	public static async Task<CardModel?> ExhaustChosen(PlayerChoiceContext ctx, Player owner, AbstractModel source, Func<CardModel, bool>? filter = null, bool optional = false)
	{
		CardSelectorPrefs prefs = optional
			? new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, 1)
			: new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1);
		IEnumerable<CardModel> picked = await CardSelectCmd.FromHand(
			context: ctx,
			player: owner,
			prefs: prefs,
			filter: filter,
			source: source);
		CardModel? chosen = picked.FirstOrDefault();
		if (chosen != null)
		{
			await CardCmd.Exhaust(ctx, chosen);
		}
		return chosen;
	}

	/// <summary>
	/// Which card a combat effect generates. Multiplayer runs a lockstep simulation and compares a
	/// checksum of the combat state after every action (ChecksumTracker), so a roll that only exists on
	/// one client shows up as a state divergence and the host drops that client. Every roll that can
	/// change the state therefore has to come from the run's own RNG set, never from a local Random.
	/// </summary>
	public static Rng Cards(Player owner)
	{
		return owner.RunState.Rng.CombatCardGeneration;
	}

	/// <summary>Random choice among things already on the field (targets, debuffs). Lockstep-safe.</summary>
	public static Rng Selection(Player owner)
	{
		return owner.RunState.Rng.CombatCardSelection;
	}

	/// <summary>
	/// Per-player stream for things that are rolled by that player alone (card rewards). Reward screens
	/// are not part of the shared combat simulation, so drawing from the run-wide set there would consume
	/// rolls on one client only and diverge the combat RNG later.
	/// </summary>
	public static Rng Rewards(Player owner)
	{
		return owner.PlayerRng.Rewards;
	}

	/// <summary>Puts a random 脸红 or 心跳 into the player's hand.</summary>
	public static async Task AddRandomStatus(PlayerChoiceContext ctx, Player owner, ICombatState? state, int count)
	{
		foreach (int _ in Enumerable.Range(0, count))
		{
			if (Cards(owner).NextBool())
			{
				await AddToken<Blush>(ctx, owner, state, 1);
			}
			else
			{
				await AddToken<Palpitation>(ctx, owner, state, 1);
			}
		}
	}

	/// <summary>Puts a random 脸红 or 心跳 into an arbitrary combat pile (used by 情绪调配).</summary>
	public static async Task AddRandomStatusToPile(PlayerChoiceContext ctx, Player owner, ICombatState? state, PileType pile, int count)
	{
		if (state == null || count <= 0 || CombatManager.Instance.IsOverOrEnding)
		{
			return;
		}
		List<CardModel> cards = new List<CardModel>();
		for (int i = 0; i < count; i++)
		{
			cards.Add(Cards(owner).NextBool() ? state.CreateCard<Blush>(owner) : state.CreateCard<Palpitation>(owner));
		}
		await CardPileCmd.AddGeneratedCardsToCombat(cards, pile, owner);
	}

}
