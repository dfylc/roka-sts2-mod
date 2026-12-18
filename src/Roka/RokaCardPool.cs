using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Models;
using Roka.Cards;

namespace Roka;

/// <summary>
/// 绫紬芦花's card pool. It borrows Silent's energy colour and the pink card frame so that every
/// asset it points at already exists inside the base game.
///
/// The token and status cards live here too: every card model has to sit in some pool, otherwise
/// CardModel.Pool throws while the game builds card tooltips.
/// </summary>
public sealed class RokaCardPool : CardPoolModel
{
	public override string Title => "roka";

	public override string EnergyColorName => "silent";

	public override string CardFrameMaterialPath => "card_frame_pink";

	public override Color DeckEntryCardColor => new Color("E88AAE");

	public override Color EnergyOutlineColor => new Color("8E2E52");

	public override bool IsColorless => false;

	/// <summary>
	/// 暴力美学 is not part of the regular pool any more: it is only handed out when the run enters 月读形态,
	/// so it is kept in AllCards (a card model must belong to a pool or CardModel.Pool throws) but filtered
	/// out of every reward and shop offer.
	/// </summary>
	protected override IEnumerable<CardModel> FilterThroughEpochs(MegaCrit.Sts2.Core.Unlocks.UnlockState unlockState, IEnumerable<CardModel> cards)
	{
		return cards.Where(c => c is not HungryStreamer);
	}


	/// <summary>Resolve a card model without dying when another mod owns the same ModelId. ModelIds come from
	/// the type name, so a second mod with a card of the same name silently replaces ours; the plain
	/// ModelDb.Card&lt;T&gt;() then throws InvalidCastException and the whole mod fails to load (black screen).</summary>
	private static CardModel? Safe<T>() where T : CardModel
	{
		ModelId id = ModelDb.GetId<T>();
		AbstractModel? registered = ModelDb.GetByIdOrNull<AbstractModel>(id);
		if (registered is T typed)
		{
			return typed;
		}

		GD.PushWarning("[Roka] card entry '" + id.Entry + "' is already taken by "
			+ (registered?.GetType().FullName ?? "<none>") + "; our " + typeof(T).Name + " was skipped.");
		return null;
	}

	protected override CardModel[] GenerateAllCards()
	{
		var cards = new List<CardModel?>
		{
			// --- starting deck ---
			Safe<StrikeRoka>(),
			Safe<DefendRoka>(),
			Safe<SecretCrush>(),
			Safe<Relief>(),

			// --- white / common ---
			Safe<CriticalHit>(),
			Safe<HeartWall>(),
			Safe<Cosmetics>(),
			Safe<BarrageRoka>(),
			Safe<Relentless>(),
			Safe<Sorrow>(),
			Safe<GuardBreak>(),
			Safe<BeautySleep>(),
			Safe<Empathy>(),
			Safe<TryToForget>(),
			Safe<SmileMask>(),
			Safe<WhyMe>(),
			Safe<MakeupBag>(),
			Safe<LoveCounselor>(),
			Safe<LoveStory>(),
			Safe<Childish>(),
			Safe<TouchUp>(),
			Safe<EmotionalTrash>(),
			Safe<TwistedStrike>(),
			Safe<ForcedSmileRoka>(),
			Safe<LittleSurprise>(),
			Safe<Company>(),
			Safe<Teamwork>(),
			Safe<HideTogether>(),
			Safe<Search>(),
			Safe<EmotionMix>(),
			Safe<FoxCharge>(),
			Safe<FoxMischief>(),
			Safe<GuardFox>(),

			// --- blue / uncommon ---
			Safe<Worry>(),
			Safe<LeftPunch>(),
			Safe<RightPunch>(),
			Safe<GrowingPains>(),
			Safe<FinalBattle>(),
			Safe<Diary>(),
			Safe<LoveBrain>(),
			Safe<BestieGirlfriend>(),
			Safe<Longing>(),
			Safe<LetGo>(),
			Safe<TruthGame>(),
			Safe<Adventure>(),
			Safe<Heartbeat>(),
			Safe<HeartSurge>(),
			Safe<Mending>(),
			Safe<Bitter>(),
			Safe<MyFirstLove>(),
			Safe<FloweryFist>(),
			Safe<Charm>(),
			Safe<Unboxing>(),
			Safe<Bottles>(),
			Safe<CleanUp>(),
			Safe<Cleaning>(),
			Safe<FoxBite>(),
			Safe<FoxProtect>(),
			Safe<FoxHoarding>(),
			Safe<LoserStory>(),
			Safe<HungryStreamer>(),
			Safe<HeartBarrier>(),
			Safe<PartyGame>(),
			Safe<ControlFreak>(),
			Safe<HeartCut>(),
			Safe<TidyEmotions>(),
			Safe<IsntThatFine>(),

			// --- gold / rare ---
			Safe<OneSidedLove>(),
			Safe<UnstartedFirstLove>(),
			Safe<BeautyBlogger>(),
			Safe<DearLily>(),
			Safe<ChildhoodFriend>(),
			Safe<ImTheOne>(),
			Safe<LoserForm>(),
			Safe<RainySeason>(),
			Safe<SocialPrincess>(),
			Safe<AcceptThisPunch>(),
			Safe<FinalRokaFantasy>(),
			Safe<HeartbreakAlliance>(),
			Safe<BestFriend>(),
			Safe<ChaseLight>(),
			Safe<LoverSummon>(),
			Safe<NeverGiveUp>(),

			// --- ancient cards (out-of-frame): Archaic Tooth turns 释然 into 剪碎, Dusty Tome hands out
			//     绫紬芦花的追忆. 剪碎 is excluded from rewards by the base game (it is in Archaic Tooth's
			//     transformation table), so only the relic keeps it out of the pool.
			Safe<Shred>(),
			Safe<RokaMemory>(),

			// --- generated / status cards ---
			Safe<Foundation>(),
			Safe<MetamorphosisRoka>(),
			Safe<Blush>(),
			Safe<Palpitation>()
		};
		return cards.Where(c => c != null).Select(c => c!).ToArray();
	}
}
