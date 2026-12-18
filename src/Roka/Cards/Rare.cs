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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>暗恋是一个人的事情 - 金卡, 1c power: 暗恋 stops reducing damage taken, and its damage bonus grows.</summary>
public sealed class OneSidedLove : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DynamicVar("Bonus", 5m) };

	public OneSidedLove() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<OneSidedLovePower>(choiceContext, base.Owner.Creature, base.DynamicVars["Bonus"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["Bonus"].UpgradeValueBy(5m);
	}
}

/// <summary>不曾开始的初恋 - 金卡, 1c (0c) power: each turn enemies lose 1 心酸 and gain 1 释然.</summary>
public sealed class UnstartedFirstLove : CardModel
{
	public UnstartedFirstLove() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<UnstartedFirstLovePower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>美妆博主 - 金卡, 1c power: 1 (2) 美妆 each turn.</summary>
public sealed class BeautyBlogger : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<MakeupPower>(1m) };

	public BeautyBlogger() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<BeautyBloggerPower>(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
	}
}

/// <summary>敬启百合 - 金卡, 1c: block, damage all enemies, then 暗恋 and 释然.</summary>
public sealed class DearLily : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(10m, ValueProp.Move),
		new DamageVar(10m, ValueProp.Move),
		new PowerVar<SecretCrushPower>(1m),
		new PowerVar<ReliefPower>(1m)
	};

	public DearLily() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await Fx.HitAll(choiceContext, this, cardPlay, base.DynamicVars.Damage.BaseValue);
		await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
		await Fx.ApplyToAllEnemies<ReliefPower>(choiceContext, this, base.DynamicVars["ReliefPower"].BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
		base.DynamicVars.Damage.UpgradeValueBy(3m);
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>青梅不及天降 - 金卡, 1c: apply 6 (9) 心酸 to ALL enemies.</summary>
public sealed class ChildhoodFriend : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<HeartachePower>(6m) };

	public ChildhoodFriend() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.GainHeartache(choiceContext, enemy, base.DynamicVars["HeartachePower"].BaseValue, this);
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["HeartachePower"].UpgradeValueBy(3m);
	}
}

/// <summary>什么？我才是天降？ - 金卡, 2c: 25 (30) damage to all enemies, then 1 释然 on yourself.</summary>
public sealed class ImTheOne : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(25m, ValueProp.Move),
		new PowerVar<ReliefPower>(1m)
	};

	public ImTheOne() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.HitAll(choiceContext, this, cardPlay, base.DynamicVars.Damage.BaseValue);
		await Fx.GainRelief(choiceContext, base.Owner.Creature, base.DynamicVars["ReliefPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(5m);
	}
}

/// <summary>败犬形态 - 金卡, 3c power: 2 (3) 暗恋 for yourself and 2 (3) 释然 for all enemies each turn.</summary>
public sealed class LoserForm : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<SecretCrushPower>(1m),
		new PowerVar<ReliefPower>(1m)
	};

	public LoserForm() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		// One layer count drives both halves, matching the card text (2/2 base, 3/3 upgraded).
		await PowerCmd.Apply<LoserFormPower>(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}
