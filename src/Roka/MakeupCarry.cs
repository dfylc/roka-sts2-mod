using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Roka.Cards;
using Roka.Powers;
using Roka.Relics;

namespace Roka;

/// <summary>
/// 美妆 carry and the tier/evolution rules, for *every* player in the run.
///
/// 芦花 keeps the numbers on 未寄出的信 (a [SavedProperty] on a relic is part of the run save). In co-op the
/// other players can also pick up 打扮 cards, so the same numbers have to survive their combats too - but
/// they own no relic to hang them on, so they are mirrored in <see cref="Store"/> (keyed by player) and
/// re-applied when the next combat starts. Everything the tiers hand out (力量/敏捷/释然/暗恋 and the two
/// forms) lives on the creature as powers, so it works for any character; only the body art is 芦花's.
/// </summary>
internal static class MakeupCarry
{
	internal const int StrengthAt = 10;

	internal const int DexterityAt = 20;

	internal const int ReliefAt = 30;

	internal const int CrushAt = 40;

	internal const int TsukuyomiAt = 50;

	private struct State
	{
		public int Makeup;

		public bool Tsukuyomi;

		public bool Blossom;

		/// <summary>
		/// Whether this combat ever showed a live 美妆 power for the player. 美妆 removed because it was spent
		/// (the power goes away at 0) must commit 0 at the end of the fight, while "no 美妆 was ever visible"
		/// must leave the carried value alone - those two look identical from the stack count alone.
		/// </summary>
		public bool Touched;
	}

	private static readonly Dictionary<Player, State> Store = new();

	/// <summary>Set while the start-of-combat setup hands out stacks, so the gain does not re-enter evolution.</summary>
	private static bool _settingUp;

	internal static bool IsRoka(Player player)
	{
		return player.Character.Id.Entry == "AYATSUJI_ROKA";
	}

	internal static (int Makeup, bool Tsukuyomi, bool Blossom) Read(Player player)
	{
		// The in-memory mirror wins while it exists: it is the value this session actually played with, so a
		// combat that ended without the relic write (co-op ordering, a dropped hook) cannot roll it back.
		// It is never saved, so reloading still falls back to the relic and a mid-combat quit banks nothing.
		if (Store.TryGetValue(player, out State state))
		{
			return (state.Makeup, state.Tsukuyomi, state.Blossom);
		}
		UnsentLetter? relic = player.Relics.OfType<UnsentLetter>().FirstOrDefault();
		if (relic != null)
		{
			return (relic.CarriedMakeup, relic.InTsukuyomi, relic.InBlossom);
		}
		return (0, false, false);
	}

	internal static void Write(Player player, int makeup, bool tsukuyomi, bool blossom)
	{
		int stacks = makeup > 0 ? makeup : 0;
		Store[player] = new State
		{
			Makeup = stacks,
			Tsukuyomi = tsukuyomi,
			Blossom = blossom,
			Touched = false
		};
		player.Relics.OfType<UnsentLetter>().FirstOrDefault()?.StoreCarry(stacks, tsukuyomi, blossom);
		// The static flags only drive 芦花's own body art, so another player's form must not touch them.
		if (IsRoka(player))
		{
			RunFlags.Makeup = stacks;
			RunFlags.Tsukuyomi = tsukuyomi;
			RunFlags.Blossom = blossom;
		}
	}

	/// <summary>
	/// Session-only mirror of the current stacks, for players without the relic. The run save is not
	/// touched: 芦花 keeps her value in the relic (written when a fight ends), so quitting mid-combat still
	/// cannot bank inflated stacks.
	/// </summary>
	internal static void WriteLive(Player player, int makeup, bool tsukuyomi, bool blossom)
	{
		Store[player] = new State
		{
			Makeup = makeup > 0 ? makeup : 0,
			Tsukuyomi = tsukuyomi,
			Blossom = blossom,
			Touched = Store.TryGetValue(player, out State current) && current.Touched
		};
	}

	/// <summary>Copies the creature's live 美妆 and form into the session mirror (no save, no relic write).</summary>
	internal static void Mirror(Creature? creature)
	{
		if (creature?.Player is not Player player)
		{
			return;
		}
		(bool wasTsukuyomi, bool wasBlossom) = (false, false);
		if (Store.TryGetValue(player, out State previous))
		{
			wasTsukuyomi = previous.Tsukuyomi;
			wasBlossom = previous.Blossom;
		}
		int amount = Fx.Makeup(creature);
		if (amount <= 0 && creature.GetPower<MakeupPower>() == null)
		{
			// No 美妆 power at all: either the stacks were spent by an evolution (which writes explicitly)
			// or this client simply has no data for that player. Keep what we already knew.
			return;
		}
		Store[player] = new State
		{
			Makeup = amount > 0 ? amount : 0,
			Tsukuyomi = wasTsukuyomi || creature.HasPower<TsukuyomiPower>(),
			Blossom = wasBlossom || creature.HasPower<BlossomPower>(),
			Touched = true
		};
	}

	/// <summary>
	/// Authoritative end-of-combat commit for every player in the fight. Runs from the combat-end hook rather
	/// than from the 美妆 power, so the value survives even when that power is gone by the time combat ends.
	/// </summary>
	internal static void CommitAll(ICombatState? combatState)
	{
		if (combatState == null)
		{
			return;
		}
#if ROKA_DEV_DRIVE
		Drive.Log($"commit: CommitAll players={combatState.Players.Count}");
#endif
		foreach (Player player in combatState.Players.ToList())
		{
			Creature? creature = player.Creature;
			if (creature == null || creature.IsDead)
			{
#if ROKA_DEV_DRIVE
				Drive.Log($"commit: skip {player.Character.Id.Entry} creature={(creature == null ? "null" : "dead")}");
#endif
				continue;
			}
			int amount = Fx.Makeup(creature);
			bool live = creature.GetPower<MakeupPower>() != null;
			bool touched = Store.TryGetValue(player, out State seen) && seen.Touched;
#if ROKA_DEV_DRIVE
			Drive.Log($"commit: {player.Character.Id.Entry} amount={amount} live={live} touched={touched}");
#endif
			if (amount <= 0 && !live && !touched)
			{
				// Nothing to commit and no live 美妆 power: leave the carried value alone rather than
				// zeroing another player's stacks from a client that cannot see them.
				continue;
			}
			bool inTsukuyomi = creature.HasPower<TsukuyomiPower>();
			bool inBlossom = creature.HasPower<BlossomPower>();
			if (Store.TryGetValue(player, out State mirrored))
			{
				inTsukuyomi |= mirrored.Tsukuyomi;
				inBlossom |= mirrored.Blossom;
			}
			Write(player, amount, inTsukuyomi, inBlossom);
		}
	}

	internal static void Reset()
	{
		Store.Clear();
		_settingUp = false;
	}

	/// <summary>Re-applies the carried 美妆 and its tiered payout for every player at the start of a combat.</summary>
	internal static async Task SetUpCombat(ICombatState combatState)
	{
#if ROKA_DEV_DRIVE
		Drive.Log($"carry: SetUpCombat players={combatState.Players.Count}");
#endif
		_settingUp = true;
		try
		{
			foreach (Player player in combatState.Players.ToList())
			{
				await SetUpPlayer(combatState, player);
			}
		}
		finally
		{
			_settingUp = false;
		}
	}

	private static async Task SetUpPlayer(ICombatState combatState, Player player)
	{
		Creature creature = player.Creature;
		(int carried, bool inTsukuyomi, bool inBlossom) = Read(player);
		if (IsRoka(player))
		{
			// Keep the body-art fallback in step with this run (a loaded run never went through Reset).
			RunFlags.Makeup = carried;
			RunFlags.Tsukuyomi = inTsukuyomi;
			RunFlags.Blossom = inBlossom;
			BodyArt.Refresh(creature);
		}
		// A combat resumed from a save re-enters here with its powers already restored; handing the stacks
		// out again would let a player farm 美妆 by quitting and reloading mid-fight.
		if (Fx.Makeup(creature) > 0)
		{
			return;
		}
		// The commit at the end of this fight decides from what it sees in this fight.
		Store[player] = new State { Makeup = carried, Tsukuyomi = inTsukuyomi, Blossom = inBlossom, Touched = false };
		if (carried <= 0 && !inTsukuyomi && !inBlossom)
		{
			if (IsRoka(player))
			{
				// Another 芦花 may be in a form while this one is not; the body must follow this creature.
				BodyArt.Refresh(creature);
			}
			return;
		}
		PlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		if (carried > 0)
		{
			await Fx.GainMakeup(ctx, creature, carried, null);
		}
		// Same payout table the relic always used: one step for every full threshold, not one step once.
		int strength = carried / StrengthAt;
		int dexterity = carried / DexterityAt;
		int relief = carried / ReliefAt;
		int crush = carried / CrushAt;
		if (strength > 0)
		{
			await PowerCmd.Apply<StrengthPower>(ctx, creature, strength, creature, null);
		}
		if (dexterity > 0)
		{
			await PowerCmd.Apply<DexterityPower>(ctx, creature, dexterity, creature, null);
		}
		if (relief > 0)
		{
			foreach (Creature enemy in combatState.HittableEnemies.ToList())
			{
				await Fx.GainRelief(ctx, enemy, relief, null);
			}
		}
		if (crush > 0)
		{
			await Fx.GainCrush(ctx, creature, crush, null);
		}
		if (carried < TsukuyomiAt)
		{
			if (inBlossom)
			{
				await PowerCmd.Apply<BlossomPower>(ctx, creature, 1m, creature, null);
				await Fx.ConvertToHoulai(ctx, creature);
			}
			else if (inTsukuyomi)
			{
				await PowerCmd.Apply<TsukuyomiPower>(ctx, creature, 1m, creature, null);
			}
			if (IsRoka(player))
			{
				BodyArt.Refresh(creature);
			}
			return;
		}
		// The bar filled a second time while already in 月读: that evolves into 绽放形态, spending the stacks.
		if (inBlossom)
		{
			await WriteEvolution(ctx, player, carried, blossom: true);
			return;
		}
		await WriteEvolution(ctx, player, carried, blossom: inTsukuyomi);
	}

	private static async Task WriteEvolution(PlayerChoiceContext ctx, Player player, int stacks, bool blossom)
	{
		Creature creature = player.Creature;
		Write(player, 0, tsukuyomi: true, blossom);
		await Fx.SpendMakeup(ctx, creature, stacks, null);
		if (blossom)
		{
			await PowerCmd.Apply<BlossomPower>(ctx, creature, 1m, creature, null);
			await Fx.ConvertToHoulai(ctx, creature);
		}
		else
		{
			await PowerCmd.Apply<TsukuyomiPower>(ctx, creature, 1m, creature, null);
			await GrantStreamer(player);
		}
		if (IsRoka(player))
		{
			BodyArt.Refresh(creature);
		}
	}

	/// <summary>
	/// 月读 entered in the middle of a combat, which is the only way for characters that start a fight with
	/// no carried stacks (everyone but 芦花). Called after 美妆 is gained.
	/// </summary>
	internal static async Task TryEvolve(PlayerChoiceContext ctx, Creature creature)
	{
		if (_settingUp || creature.Player is not Player player || creature.IsDead)
		{
			return;
		}
		int stacks = Fx.Makeup(creature);
		if (stacks < TsukuyomiAt || creature.HasPower<BlossomPower>())
		{
			return;
		}
		(int carried, bool carriedTsukuyomi, bool carriedBlossom) = Read(player);
		bool inTsukuyomi = creature.HasPower<TsukuyomiPower>() || carriedTsukuyomi;
		bool inBlossom = creature.HasPower<BlossomPower>() || carriedBlossom;
		if (inBlossom)
		{
			return;
		}
		await WriteEvolution(ctx, player, stacks, blossom: inTsukuyomi);
	}

	private static async Task GrantStreamer(Player player)
	{
		if (!Settings.GrantStreamer)
		{
			return;
		}
		CardModel card = player.RunState.CreateCard(ModelDb.Card<HungryStreamer>(), player);
		if (card.IsUpgradable)
		{
			card.UpgradeInternal();
			card.FinalizeUpgradeInternal();
		}
		CardPileAddResult added = await CardPileCmd.Add(card, PileType.Deck);
		CardCmd.PreviewCardPileAdd(added, 2f);
	}
}
