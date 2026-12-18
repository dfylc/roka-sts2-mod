using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>
/// 76 剪碎 - 先古卡 (CardRarity.Ancient renders out of frame), 1c attack:
/// 20 (25) damage, 7 (10) 心酸, 2 (3) 释然. Comes from Archaic Tooth turning 释然 into it.
/// </summary>
public sealed class Shred : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(20m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move),
		new PowerVar<HeartachePower>(5m),
		new PowerVar<ReliefPower>(2m)
	};

	public Shred() : base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		await Fx.GainHeartache(choiceContext, cardPlay.Target, base.DynamicVars["HeartachePower"].BaseValue, this);
		await Fx.GainRelief(choiceContext, cardPlay.Target, base.DynamicVars["ReliefPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(5m);
		base.DynamicVars["HeartachePower"].UpgradeValueBy(2m);
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>
/// 77 绫紬芦花的追忆 - 先古卡 ability, 1c: gain 1 暗恋 / 美妆 / 心酸 / 释然 every turn,
/// with 释然 inverted and 心酸 turning into block (handled by the two powers).
/// Upgraded: Innate.
/// </summary>
public sealed class RokaMemory : CardModel
{
	public RokaMemory() : base(1, CardType.Power, CardRarity.Ancient, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<RokaMemoryPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}
}
