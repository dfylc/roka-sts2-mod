using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Roka.Powers;

/// <summary>
/// 美妆 (Makeup) - buff on the owner. Stacks carry over between combats (see <see cref="RunFlags.Makeup"/>).
///
/// On its own the stack does nothing: it only pays out at the start of a combat (see UnsentLetter) and,
/// in 月读形态, by being spent for energy each turn.
/// </summary>
public sealed class MakeupPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		bool inForm = base.Owner.HasPower<TsukuyomiPower>() || base.Owner.HasPower<BlossomPower>();
		if (player != base.Owner.Player)
		{
			return;
		}
		// Keep the session mirror current: it is what the next combat restores from, and it never reaches
		// the save, so quitting mid-combat still banks nothing.
		MakeupCarry.Mirror(base.Owner);
		if (base.Amount <= 0 || !inForm)
		{
			return;
		}
		Flash();
		await PlayerCmd.GainEnergy(1m, player);
		await PowerCmd.Decrement(this);
	}

	/// <summary>
	/// Commits the stack count for the next combat, and it is the *only* writer of the carried value:
	/// mirroring every change live would let a player farm stacks by quitting mid-combat (the mirror would
	/// keep the inflated count while the save still holds the old one). The value itself lives on the relic,
	/// which is part of the run save.
	/// </summary>
	public override Task AfterCombatEnd(CombatRoom room)
	{
		// The durable commit happens once for the whole fight in PatchMakeupCarryCommit; keeping it out of
		// every 美妆 power means a player whose power is already gone still carries their stacks forward.
		MakeupCarry.Mirror(base.Owner);
		return Task.CompletedTask;
	}
}
