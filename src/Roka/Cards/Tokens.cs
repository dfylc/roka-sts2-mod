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
using Roka.Powers;

namespace Roka.Cards;

/// <summary>
/// 粉底液 - the token 补妆 keeps feeding you: 0c, gain 1 美妆 (2 when upgraded). Exhausts itself like a Shiv.
/// </summary>
public sealed class Foundation : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<MakeupPower>(1m) };

	public Foundation() : base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.GainMakeup(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
	}
}

/// <summary>
/// 脸红 (Blush) - status card. Unplayable; when it is exhausted you gain 1 暗恋 and every enemy loses 1.
/// </summary>
public sealed class Blush : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Unplayable, CardKeyword.Retain };

	public override int MaxUpgradeLevel => 0;

	public Blush() : base(-1, CardType.Status, CardRarity.Status, TargetType.None)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Task.CompletedTask;
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card != this || base.CombatState == null)
		{
			return;
		}
		await Fx.GainCrush(choiceContext, base.Owner.Creature, 1m, this);
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.Spend<SecretCrushPower>(choiceContext, enemy, 1m, this);
		}
	}
}

/// <summary>
/// 心跳 (Palpitation) - status card. Unplayable; when it is exhausted you lose 1 释然 and every enemy gains 1.
/// </summary>
public sealed class Palpitation : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Unplayable, CardKeyword.Retain };

	public override int MaxUpgradeLevel => 0;

	public Palpitation() : base(-1, CardType.Status, CardRarity.Status, TargetType.None)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Task.CompletedTask;
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card != this || base.CombatState == null)
		{
			return;
		}
		await Fx.SpendRelief(choiceContext, base.Owner.Creature, 1m, this);
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.GainRelief(choiceContext, enemy, 1m, this);
		}
	}
}
