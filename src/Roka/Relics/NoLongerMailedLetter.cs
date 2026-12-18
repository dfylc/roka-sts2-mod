using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Roka.Powers;

namespace Roka.Relics;

/// <summary>
/// 不再会被寄出的信 - what 未寄出的信 becomes when 欧洛巴斯之触 refines it.
///
/// It keeps every mechanic of the base relic (美妆 carry-over and its tiered payout, the extra 打扮 card
/// reward, the enemy-turn debuff soothing, and the summon-per-exhausted-card) and simply strengthens the
/// numbers: 3 stacks of 暗恋 instead of 2, one 释然 on every enemy at combat start, and a doll that comes
/// in at 5 with another 2 every enemy turn.
/// </summary>
public sealed class NoLongerMailedLetter : UnsentLetter
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<SecretCrushPower>(3m),
		new SummonVar(5m)
	};

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		Player player = base.Owner;
		if (side == CombatSide.Enemy)
		{
			Flash();
			await FoxDoll.Summon(choiceContext, player, 2m, this);
			return;
		}
		if (!participants.Contains(player.Creature))
		{
			return;
		}
		Flash();
		if (player.PlayerCombatState != null && !ReferenceEquals(_stagedCombat, combatState))
		{
			_stagedCombat = combatState;
			if (Fx.Crush(player.Creature) <= 0)
			{
				await Fx.GainCrush(choiceContext, player.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, null);
			}
			foreach (Creature enemy in combatState.HittableEnemies)
			{
				await Fx.GainRelief(choiceContext, enemy, 1m, this);
			}
			// 美妆 carry + tiers now run for every player from MakeupCarry (BeforeCombatStart).
			// 战斗开始时，召唤5 (the per-turn summon is the enemy-side 召唤2 above).
			await FoxDoll.Summon(choiceContext, player, base.DynamicVars.Summon.BaseValue, this);
		}
	}
}
