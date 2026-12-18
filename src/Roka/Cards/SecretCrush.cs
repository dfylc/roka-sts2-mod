using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>暗恋 - gain 1 stack of Secret Crush.</summary>
public sealed class SecretCrush : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<SecretCrushPower>(1m) };

	public SecretCrush() : base(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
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
