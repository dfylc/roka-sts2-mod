using System.Linq;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>
/// 74 最芦幻想 - 金卡, 2c (1c upgraded) attack: hit all enemies once per stack of 暗恋 you have
/// (the stacks are NOT spent); each enemy takes damage equal to its OWN 释然 stacks.
/// </summary>
public sealed class FinalRokaFantasy : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(0m, ValueProp.Move)
	};

	public FinalRokaFantasy() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int stacks = Fx.Crush(base.Owner.Creature);
		if (stacks <= 0)
		{
			return;
		}
		for (int i = 0; i < stacks; i++)
		{
			List<Creature> targets = base.Owner.Creature.CombatState?.HittableEnemies?.ToList() ?? new List<Creature>();
			foreach (Creature enemy in targets)
			{
				decimal damage = Fx.Relief(enemy);
				if (damage > 0m && !enemy.IsDead)
				{
					await Fx.Hit(choiceContext, this, cardPlay, enemy, damage);
				}
			}
		}
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>
/// 75 失恋阵线联盟 - 金卡, 2c power: summon the fox doll, and while it is on the field the doll
/// reflects the damage it takes onto every enemy.
/// </summary>
public sealed class HeartbreakAlliance : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new SummonVar(5m)
	};

	public HeartbreakAlliance() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal summon = base.DynamicVars.Summon.BaseValue;
		await PowerCmd.Apply<HeartbreakAlliancePower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
		await FoxDoll.Summon(choiceContext, base.Owner, summon, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Summon.UpgradeValueBy(2m);
	}
}
