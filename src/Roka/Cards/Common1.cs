using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>会心一击 - 白卡, 1c, deal 12 (16) damage.</summary>
public sealed class CriticalHit : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(12m, ValueProp.Move) };

	public CriticalHit() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(4m);
	}
}

/// <summary>心墙 - 白卡, 1c: block 6 (9), then 1 (2) 释然 on every enemy.</summary>
public sealed class HeartWall : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(6m, ValueProp.Move),
		new PowerVar<ReliefPower>(1m)
	};

	public HeartWall() : base(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.GainRelief(choiceContext, enemy, base.DynamicVars["ReliefPower"].BaseValue, this);
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>化妆品 - 白卡, 1c: gain 3 (4) 美妆. 打扮: leaves the deck once played.</summary>
public sealed class Cosmetics : OutfitCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<MakeupPower>(3m) };

	public Cosmetics() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task PlayOutfit(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainOutfitMakeup(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
	}
}

/// <summary>连续打击 - 白卡, 1c: 3 (5) damage, once more for each 暗恋 you have.</summary>
public sealed class BarrageRoka : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(3m, ValueProp.Move) };

	public BarrageRoka() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		int hits = 1 + Fx.Crush(base.Owner.Creature);
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue, hits);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
	}
}

/// <summary>穷追猛打 - 白卡, 1c: 3 (5) damage, once more for each 释然 on the target.</summary>
public sealed class Relentless : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(3m, ValueProp.Move) };

	public Relentless() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		int hits = 1 + Fx.Relief(cardPlay.Target);
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue, hits);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
	}
}

/// <summary>悲伤 - 白卡, 1c: apply 5 (7) 心酸.</summary>
public sealed class Sorrow : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<HeartachePower>(5m) };

	public Sorrow() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.GainHeartache(choiceContext, cardPlay.Target, base.DynamicVars["HeartachePower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["HeartachePower"].UpgradeValueBy(2m);
	}
}

/// <summary>破防 - 白卡, 1c: 6 (9) damage, twice if the target has 心酸.</summary>
public sealed class GuardBreak : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(6m, ValueProp.Move) };

	public GuardBreak() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		int hits = Fx.Heartache(cardPlay.Target) > 0 ? 2 : 1;
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue, hits);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>
/// 美容觉 - 白卡, 3c: gain 20 (30) block, then end your turn immediately.
/// </summary>
public sealed class BeautySleep : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(20m, ValueProp.Move) };

	public BeautySleep() : base(3, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		PlayerCmd.EndTurn(base.Owner, canBackOut: false);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(10m);
	}
}

/// <summary>共情 - 白卡, 1c: 9 (12) damage, then copy every debuff on the target to the other enemies.</summary>
public sealed class Empathy : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(9m, ValueProp.Move) };

	public Empathy() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		Creature target = cardPlay.Target;
		await Fx.Hit(choiceContext, this, cardPlay, target, base.DynamicVars.Damage.BaseValue);

		// Snapshot first: applying powers mutates every creature's power list.
		List<(ModelId id, decimal amount)> debuffs = target.Powers
			.Where(p => p.Type == PowerType.Debuff && p.Amount > 0)
			.Select(p => (p.Id, (decimal)p.Amount))
			.ToList();
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			if (enemy == target)
			{
				continue;
			}
			foreach ((ModelId id, decimal amount) in debuffs)
			{
				PowerModel canonical = ModelDb.GetById<PowerModel>(id);
				await PowerCmd.Apply(choiceContext, canonical.ToMutable(), enemy, amount, base.Owner.Creature, this);
			}
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>尝试遗忘 - 白卡, 2c: lose 1 暗恋, then gain 15 (20) block.</summary>
public sealed class TryToForget : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(15m, ValueProp.Move) };

	public TryToForget() : base(2, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.SpendCrush(choiceContext, base.Owner.Creature, 1m, this);
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(5m);
	}
}

/// <summary>微笑面具 - 白卡, 1c: 10 (13) block, then 1 释然 on yourself.</summary>
public sealed class SmileMask : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(10m, ValueProp.Move),
		new PowerVar<ReliefPower>(1m)
	};

	public SmileMask() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await Fx.GainRelief(choiceContext, base.Owner.Creature, base.DynamicVars["ReliefPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
	}
}

/// <summary>凭什么？ - 白卡, 0c: lose 1 (2) 释然.</summary>
public sealed class WhyMe : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<ReliefPower>(1m) };

	public WhyMe() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.SpendRelief(choiceContext, base.Owner.Creature, base.DynamicVars["ReliefPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>化妆包 - 白卡, 1c: gain 2 (3) 美妆, draw 2 (3) cards. 打扮: leaves the deck once played.</summary>
public sealed class MakeupBag : OutfitCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<MakeupPower>(2m),
		new CardsVar(2)
	};

	public MakeupBag() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override async Task PlayOutfit(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainOutfitMakeup(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, this);
		await Fx.Draw(choiceContext, this, base.DynamicVars.Cards.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
