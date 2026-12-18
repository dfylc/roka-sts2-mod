using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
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

/// <summary>恋爱军师 - 白卡, 0c: 1 心酸 on yourself, gain 1 (2) energy.</summary>
public sealed class LoveCounselor : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<HeartachePower>(1m),
		new EnergyVar(1)
	};

	public LoveCounselor() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainHeartache(choiceContext, base.Owner.Creature, base.DynamicVars["HeartachePower"].BaseValue, this);
		await PlayerCmd.GainEnergy(base.DynamicVars.Energy.BaseValue, base.Owner);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Energy.UpgradeValueBy(1m);
	}
}

/// <summary>恋爱故事会 - 白卡, 1c: gain 2 (3) 暗恋, every enemy gains 1 暗恋.</summary>
public sealed class LoveStory : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<SecretCrushPower>(2m),
		new PowerVar<SecretCrushPower>("SecretCrushPowerEnemy", 1m)
	};

	public LoveStory() : base(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.GainCrush(choiceContext, enemy, base.DynamicVars["SecretCrushPowerEnemy"].BaseValue, this);
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["SecretCrushPower"].UpgradeValueBy(1m);
	}
}

/// <summary>幼稚 - 白卡, 1c: 7 (10) damage, then gain 1 暗恋.</summary>
public sealed class Childish : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(7m, ValueProp.Move),
		new PowerVar<SecretCrushPower>(1m)
	};

	public Childish() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		await Fx.GainCrush(choiceContext, base.Owner.Creature, base.DynamicVars["SecretCrushPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>补妆 - 白卡, 2c (1c) power: add a 粉底液 to your hand each turn.</summary>
public sealed class TouchUp : CardModel
{
	public TouchUp() : base(2, CardType.Power, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<TouchUpPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>情绪垃圾桶 - 白卡, 0c: 3 (5) 心酸 on every enemy.</summary>
public sealed class EmotionalTrash : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<HeartachePower>(3m) };

	public EmotionalTrash() : base(0, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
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
		base.DynamicVars["HeartachePower"].UpgradeValueBy(2m);
	}
}

/// <summary>扭曲一击 - 白卡, 1c: 6 (8) damage, then 3 (4) 心酸.</summary>
public sealed class TwistedStrike : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(6m, ValueProp.Move),
		new PowerVar<HeartachePower>(3m)
	};

	public TwistedStrike() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		await Fx.GainHeartache(choiceContext, cardPlay.Target, base.DynamicVars["HeartachePower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
		base.DynamicVars["HeartachePower"].UpgradeValueBy(1m);
	}
}

/// <summary>强颜欢笑 - 白卡, 1c: 3 心酸 on yourself, 13 (16) block.
/// The class name carries the Roka prefix because another workshop mod ("电棍otto") already registers a
/// card model with the bare name ForcedSmile; ModelIds are derived from the type name, so two mods using the
/// same name fight over one id and the loser is handed the other mod's instance (cast exception -> black screen).</summary>
public sealed class ForcedSmileRoka : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<HeartachePower>(3m),
		new BlockVar(13m, ValueProp.Move)
	};

	public ForcedSmileRoka() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainHeartache(choiceContext, base.Owner.Creature, base.DynamicVars["HeartachePower"].BaseValue, this);
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
	}
}

/// <summary>小惊喜 - 白卡, 1c (0c) power: a random point of strength / dexterity / 暗恋 / 美妆 each turn.</summary>
public sealed class LittleSurprise : CardModel
{
	public LittleSurprise() : base(1, CardType.Power, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<LittleSurprisePower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>陪伴 - 白卡, 1c: 召唤 5 (7).</summary>
public sealed class Company : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new SummonVar(5m) };

	public Company() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await FoxDoll.Summon(choiceContext, base.Owner, base.DynamicVars.Summon.BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Summon.UpgradeValueBy(2m);
	}
}

/// <summary>协同作战 - 白卡, 1c: 6 (9) damage; if the doll lives, it also hits a random enemy for the same.</summary>
public sealed class Teamwork : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(6m, ValueProp.Move) };

	public Teamwork() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		if (!FoxDoll.Alive(base.Owner))
		{
			return;
		}
		List<Creature> enemies = Fx.Enemies(this).ToList();
		if (enemies.Count == 0)
		{
			return;
		}
		Creature victim = enemies[Fx.Selection(base.Owner).NextInt(enemies.Count)];
		await FoxDoll.Attack(choiceContext, this, cardPlay, victim, base.DynamicVars.Damage.BaseValue);
	}

	protected override void OnUpgrade()
	{
		// 6 -> 9, and the doll's follow-up hit shares the same value.
		base.DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>共同隐蔽 - 白卡, 1c: block 9 (13) + the doll's HP; the doll stops taking hits this turn.</summary>
public sealed class HideTogether : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(9m, ValueProp.Move) };

	public HideTogether() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal block = base.DynamicVars.Block.BaseValue + FoxDoll.Hp(base.Owner);
		await Fx.Block(choiceContext, this, cardPlay, block);
		await PowerCmd.Apply<HidingTogetherPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(4m);
	}
}

/// <summary>翻找 - 白卡, 0c: if the doll lives, draw 2 (3). Once per turn.</summary>
public sealed class Search : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new CardsVar(2) };

	/// <summary>翻找 only works while the doll is alive, so it must not be playable (and wasted) without one.</summary>
	protected override bool IsPlayable => FoxDoll.Alive(base.Owner);

	public Search() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!FoxDoll.Alive(base.Owner) || !TurnFlags.OnceThisTurn(base.Owner, "SEARCH"))
		{
			return;
		}
		await Fx.Draw(choiceContext, this, base.DynamicVars.Cards.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

/// <summary>狐冲直撞 - 白卡, 1c: damage equal to the doll's HP (120% when upgraded).</summary>
public sealed class FoxCharge : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DynamicVar("Ratio", 100m),
		new DamageVar(0m, ValueProp.Move)
	};

	public FoxCharge() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		decimal damage = FoxDoll.Hp(base.Owner) * base.DynamicVars["Ratio"].BaseValue / 100m;
		if (damage <= 0m)
		{
			return;
		}
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, damage);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["Ratio"].UpgradeValueBy(20m);
	}
}

/// <summary>狐作非为 - 白卡, 1c: if the doll lives it deals 13 (17) damage.</summary>
public sealed class FoxMischief : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(13m, ValueProp.Move) };

	public FoxMischief() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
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
		base.DynamicVars.Damage.UpgradeValueBy(4m);
	}
}

/// <summary>守狐 - 白卡, 1c: if the doll lives, gain 8 (12) block and 召唤 2 (3).</summary>
public sealed class GuardFox : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(8m, ValueProp.Move),
		new SummonVar(2m)
	};

	public GuardFox() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!FoxDoll.Alive(base.Owner))
		{
			return;
		}
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await FoxDoll.Summon(choiceContext, base.Owner, base.DynamicVars.Summon.BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(4m);
		base.DynamicVars.Summon.UpgradeValueBy(1m);
	}
}
