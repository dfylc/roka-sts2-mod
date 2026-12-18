using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>控制欲 - 蓝卡, 1c power: every 召唤 deals 2 (3) damage to all enemies.</summary>
public sealed class ControlFreak : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(2m, ValueProp.Move) };

	public ControlFreak() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<ControlPower>(choiceContext, base.Owner.Creature, base.DynamicVars.Damage.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(1m);
	}
}

/// <summary>追光 - 金卡, 1c skill: block equal to the total 心酸 on all enemies. Exhaust, no longer exhausting when upgraded.</summary>
public sealed class ChaseLight : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	public ChaseLight() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal total = Fx.Enemies(this).Sum(enemy => (decimal)Fx.Heartache(enemy));
		if (total <= 0m)
		{
			return;
		}
		await Fx.Block(choiceContext, this, cardPlay, total);
	}

	protected override void OnUpgrade()
	{
		RemoveKeyword(CardKeyword.Exhaust);
	}
}

/// <summary>我怎么能成为你的恋人，不行不行！（也不是不行） - 金卡, 2c (1c) power: every card you play 召唤 1.</summary>
public sealed class LoverSummon : CardModel
{
	public LoverSummon() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<LoverSummonPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>绝不认输 - 金卡, 3c skill: drop to 1 HP, get everything back when the fight ends. Retain when upgraded.</summary>
public sealed class NeverGiveUp : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	public NeverGiveUp() : base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<NeverGiveUpPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
		if (base.Owner.Creature.CurrentHp > 1m)
		{
			await CreatureCmd.SetCurrentHp(base.Owner.Creature, 1m);
		}
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}

/// <summary>
/// 蜕变 - the token 绽放形态 feeds you every turn: 0c attack that sweeps everything at once and eats a card
/// out of your hand. Shiv-like: it exhausts itself.
/// </summary>
public sealed class MetamorphosisRoka : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(3m, ValueProp.Move),
		new PowerVar<HeartachePower>(1m),
		new BlockVar(3m, ValueProp.Move),
		new SummonVar(1m)
	};

	public MetamorphosisRoka() : base(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.HitAll(choiceContext, this, cardPlay, base.DynamicVars.Damage.BaseValue);
		await Fx.ApplyToAllEnemies<HeartachePower>(choiceContext, this, base.DynamicVars["HeartachePower"].BaseValue);
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await FoxDoll.Summon(choiceContext, base.Owner, base.DynamicVars.Summon.BaseValue, this);
		await Fx.Draw(choiceContext, this, 1m);
		await Fx.ExhaustChosen(choiceContext, base.Owner, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
		base.DynamicVars["HeartachePower"].UpgradeValueBy(1m);
		base.DynamicVars.Block.UpgradeValueBy(2m);
		base.DynamicVars.Summon.UpgradeValueBy(1m);
	}
}
