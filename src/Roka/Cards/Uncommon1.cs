using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>心事 - 蓝卡, 1c power: every turn, apply 2 (3) 心酸 to all enemies.</summary>
public sealed class Worry : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<HeartachePower>(2m) };

	public Worry() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<WorryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["HeartachePower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["HeartachePower"].UpgradeValueBy(1m);
	}
}

/// <summary>左拳伤害高 - 蓝卡, 2c: 18 (23) damage.</summary>
public sealed class LeftPunch : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(18m, ValueProp.Move) };

	public LeftPunch() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(5m);
	}
}

/// <summary>右拳高伤害 - 蓝卡, 2c: if the doll lives it deals 20 (25) damage.</summary>
public sealed class RightPunch : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(20m, ValueProp.Move) };

	public RightPunch() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		if (!FoxDoll.Alive(base.Owner))
		{
			return;
		}
		await FoxDoll.Attack(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(5m);
	}
}

/// <summary>生长痛 - 蓝卡, 1c power: losing 心酸 or gaining 释然 on an enemy costs you 5 (7) HP.</summary>
public sealed class GrowingPains : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new HpLossVar(5m) };

	public GrowingPains() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<GrowingPainsPower>(choiceContext, base.Owner.Creature, base.DynamicVars.HpLoss.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.HpLoss.UpgradeValueBy(2m);
	}
}

/// <summary>决战 - 蓝卡, 1c power: 2 (3) 释然 on every creature each turn.</summary>
public sealed class FinalBattle : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<ReliefPower>(2m) };

	public FinalBattle() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FinalBattlePower>(choiceContext, base.Owner.Creature, base.DynamicVars["ReliefPower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>日记 - 蓝卡, 1c: gain 3 (4) 暗恋.</summary>
public sealed class Diary : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<SecretCrushPower>(3m) };

	public Diary() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
	}
}

/// <summary>恋爱脑 - 蓝卡, 1c: 9 (12) block, then 1 (2) 暗恋.</summary>
public sealed class LoveBrain : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(9m, ValueProp.Move),
		new PowerVar<SecretCrushPower>(1m)
	};

	public LoveBrain() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
	}
}

/// <summary>怎样才能成为闺蜜的女友 - 蓝卡, 1c (0c): gain energy equal to half your 暗恋, at most 4.</summary>
public sealed class BestieGirlfriend : CardModel
{
	public BestieGirlfriend() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int half = Fx.Crush(base.Owner.Creature) / 2;
		int energy = Math.Min(half, 4);
		if (energy <= 0)
		{
			return;
		}
		await PlayerCmd.GainEnergy(energy, base.Owner);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>憧憬 - 蓝卡, 1c: draw 3 (4), then exhaust a card from your hand.</summary>
public sealed class Longing : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new CardsVar(3) };

	public Longing() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Draw(choiceContext, this, base.DynamicVars.Cards.BaseValue);
		await Fx.ExhaustChosen(choiceContext, base.Owner, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

/// <summary>断舍离 - 蓝卡, 1c (0c) power: if you have 美妆, you may exhaust a card each turn.</summary>
public sealed class LetGo : CardModel
{
	public LetGo() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<LetGoPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>真心话 - 蓝卡, 0c: 1 (2) 暗恋 on every creature, then 1 (2) 脸红 into your hand.</summary>
public sealed class TruthGame : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<SecretCrushPower>(1m),
		new CardsVar(1)
	};

	public TruthGame() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		foreach (Creature creature in Fx.EveryCreature(this).ToList())
		{
			await Fx.GainCrush(choiceContext, creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
		}
		await Fx.AddToken<Blush>(choiceContext, base.Owner, base.CombatState, (int)base.DynamicVars.Cards.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

/// <summary>大冒险 - 蓝卡, 0c: 1 (2) 释然 on every creature, then 1 (2) 心跳 into your hand.</summary>
public sealed class Adventure : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<ReliefPower>(1m),
		new CardsVar(1)
	};

	public Adventure() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		foreach (Creature creature in Fx.EveryCreature(this).ToList())
		{
			await Fx.GainRelief(choiceContext, creature, base.DynamicVars["ReliefPower"].BaseValue, this);
		}
		await Fx.AddToken<Palpitation>(choiceContext, base.Owner, base.CombatState, (int)base.DynamicVars.Cards.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

/// <summary>心动 - 蓝卡, 2c (1c) power: the first 暗恋/释然 change each turn draws a card.</summary>
public sealed class Heartbeat : CardModel
{
	public Heartbeat() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<HeartbeatPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>心潮澎湃 - 蓝卡, 1c power: gaining 暗恋 or giving 释然 gives 2 (3) block.</summary>
public sealed class HeartSurge : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(2m, ValueProp.Move) };

	public HeartSurge() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<HeartSurgePower>(choiceContext, base.Owner.Creature, base.DynamicVars.Block.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(1m);
	}
}

/// <summary>缝缝补补 - 蓝卡, 1c power: 召唤 3 (4) each turn.</summary>
public sealed class Mending : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new SummonVar(3m) };

	public Mending() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<MendingPower>(choiceContext, base.Owner.Creature, base.DynamicVars.Summon.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Summon.UpgradeValueBy(1m);
	}
}
