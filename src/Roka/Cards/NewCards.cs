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

/// <summary>情绪调配 - 白卡, 1c attack: 15 (20) damage, then a random 脸红 or 心跳 goes to the discard pile.</summary>
public sealed class EmotionMix : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(15m, ValueProp.Move) };

	public EmotionMix() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		await Fx.AddRandomStatusToPile(choiceContext, base.Owner, base.CombatState, PileType.Discard, 1);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(5m);
	}
}

/// <summary>整理情绪 - 蓝卡, 1c skill: exhaust every status and curse in hand, 5 (7) block for each.</summary>
public sealed class TidyEmotions : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(6m, ValueProp.Move) };

	public TidyEmotions() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int cleared = 0;
		List<CardModel> junk = base.Owner.PlayerCombatState.Hand.Cards
			.Where(card => card != this && (card.Type == CardType.Status || card.Type == CardType.Curse))
			.ToList();
		foreach (CardModel card in junk)
		{
			await CardCmd.Exhaust(choiceContext, card);
			cleared++;
		}
		if (cleared > 0)
		{
			await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue * cleared);
		}
	}

	protected override void OnUpgrade()
	{
		// 整理情绪+: block stays at 6, the upgrade adds Retain.
		AddKeyword(CardKeyword.Retain);
	}
}

/// <summary>梅雨季 - 金卡, 2c (1c) power: every 心酸 tick deals an extra instance of the same damage.</summary>
public sealed class RainySeason : CardModel
{
	public RainySeason() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<RainySeasonPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>不也挺好的吗？ - 蓝卡, 1c skill, exhaust: gain 1 (2) 人工制品.</summary>
public sealed class IsntThatFine : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<ArtifactPower>(1m) };

	public IsntThatFine() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<ArtifactPower>(choiceContext, base.Owner.Creature, base.DynamicVars["ArtifactPower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["ArtifactPower"].UpgradeValueBy(1m);
	}
}

/// <summary>社恐公主 - 金卡, 1c skill: 15 (20) block, then a 脸红 and a 心跳 into your hand.</summary>
public sealed class SocialPrincess : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new BlockVar(15m, ValueProp.Move) };

	public SocialPrincess() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await Fx.AddToken<Blush>(choiceContext, base.Owner, base.CombatState, 1);
		await Fx.AddToken<Palpitation>(choiceContext, base.Owner, base.CombatState, 1);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(5m);
	}
}

/// <summary>请接受我这一拳 - 金卡, 3c attack: 35 (42) damage.</summary>
public sealed class AcceptThisPunch : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(35m, ValueProp.Move) };

	public AcceptThisPunch() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(7m);
	}
}
