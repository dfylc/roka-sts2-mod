using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Roka.Cards;

/// <summary>
/// 打扮 - a card that leaves your deck for good once it has been played.
///
/// Implemented as a base class rather than a keyword because the base game's keyword enum is closed; the
/// word still shows up in the card text and <see cref="Roka.Tips"/> adds the hover tip for it.
/// The deck copy is dropped through <see cref="CardModel.DeckVersion"/>, the same way vanilla DeprecatedCard does it.
/// </summary>
public abstract class OutfitCard : CardModel
{
	protected OutfitCard(int canonicalEnergyCost, CardType type, CardRarity rarity, TargetType targetType)
		: base(canonicalEnergyCost, type, rarity, targetType)
	{
	}

	/// <summary>What the card actually does. Runs before the deck copy is removed.</summary>
	protected abstract Task PlayOutfit(PlayerChoiceContext choiceContext, CardPlay cardPlay);

	/// <summary>
	/// 打扮 cards do not go to the discard pile after being played: they are pulled out of the combat
	/// entirely (<see cref="PileType.None"/> is the same route duplicated cards take), so they cannot be
	/// shuffled back and played a second time in the same fight.
	/// </summary>
	protected override CardLocation GetResultLocationForCardPlay()
	{
		return new CardLocation(base.Owner, PileType.None, CardPilePosition.Bottom);
	}

	protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PlayOutfit(choiceContext, cardPlay);
		if (base.DeckVersion == null)
		{
			return;
		}
		try
		{
			if (base.DeckVersion.Pile?.Type == PileType.Deck)
			{
				await CardPileCmd.RemoveFromDeck(base.DeckVersion);
			}
			base.DeckVersion = null;
		}
		catch (Exception ex)
		{
			Godot.GD.PushWarning($"[Roka] 打扮 could not remove deck copy: {ex.Message}");
		}
	}
}
