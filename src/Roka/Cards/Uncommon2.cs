using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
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

/// <summary>苦涩 - 蓝卡, 2c exhaust: double every enemy's 心酸. Upgrading drops the exhaust.</summary>
public sealed class Bitter : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DynamicVar("Times", 2m) };

	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	public Bitter() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int times = (int)base.DynamicVars["Times"].BaseValue;
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			decimal current = Fx.Heartache(enemy);
			if (current <= 0m)
			{
				continue;
			}
			await Fx.GainHeartache(choiceContext, enemy, current * (times - 1), this);
		}
	}

	protected override void OnUpgrade()
	{
		RemoveKeyword(CardKeyword.Exhaust);
	}
}

/// <summary>我的初恋一败涂地 - 蓝卡, 2c: 6 (8) 心酸 to all enemies, then tick 心酸 once.</summary>
public sealed class MyFirstLove : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<HeartachePower>(6m) };

	public MyFirstLove() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.ApplyToAllEnemies<HeartachePower>(choiceContext, this, base.DynamicVars["HeartachePower"].BaseValue);
		foreach (Creature enemy in Fx.Enemies(this).ToList())
		{
			await Fx.HeartacheTick(choiceContext, enemy, Fx.Heartache(enemy));
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["HeartachePower"].UpgradeValueBy(2m);
	}
}

/// <summary>花拳绣腿 - 蓝卡, 1c: 12 (16) damage, then 3 (4) 美妆. 打扮: leaves the deck once played.</summary>
public sealed class FloweryFist : OutfitCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(12m, ValueProp.Move),
		new PowerVar<MakeupPower>(3m)
	};

	public FloweryFist() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override async Task PlayOutfit(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue);
		await Fx.GainOutfitMakeup(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(4m);
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
	}
}

/// <summary>魅力 - 蓝卡, 1c: 3 (4) 美妆 and 12 (15) block. 打扮: leaves the deck once played.</summary>
public sealed class Charm : OutfitCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(12m, ValueProp.Move),
		new PowerVar<MakeupPower>(3m)
	};

	public Charm() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task PlayOutfit(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Block(choiceContext, this, cardPlay, base.DynamicVars.Block.BaseValue);
		await Fx.GainOutfitMakeup(choiceContext, base.Owner.Creature, base.DynamicVars["MakeupPower"].BaseValue, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(3m);
		base.DynamicVars["MakeupPower"].UpgradeValueBy(1m);
	}
}

/// <summary>开箱活动 - 蓝卡, 1c power: each turn either 1 美妆 or a random 脸红/心跳.</summary>
public sealed class Unboxing : CardModel
{
	public Unboxing() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<UnboxingPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}
}

/// <summary>瓶瓶罐罐 - 蓝卡, 2c: while you have 美妆, 3 (5) 易伤 and 3 (5) 虚弱 on all enemies. Exhaust.</summary>
public sealed class Bottles : CardModel
{
	/// <summary>Only playable while 美妆 is up, but the stacks are kept — the card no longer spends them.</summary>
	protected override bool IsPlayable => Fx.Makeup(base.Owner.Creature) > 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new List<CardKeyword> { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new PowerVar<VulnerablePower>(3m),
		new PowerVar<WeakPower>(3m)
	};

	public Bottles() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.ApplyToAllEnemies<VulnerablePower>(choiceContext, this, base.DynamicVars["VulnerablePower"].BaseValue);
		await Fx.ApplyToAllEnemies<WeakPower>(choiceContext, this, base.DynamicVars["WeakPower"].BaseValue);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["VulnerablePower"].UpgradeValueBy(2m);
		base.DynamicVars["WeakPower"].UpgradeValueBy(2m);
	}
}

/// <summary>打扫 - 蓝卡, 1c: play a chosen card from your hand, then exhaust it.</summary>
public sealed class CleanUp : CardModel
{
	public CleanUp() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		CardModel? chosen = (await CardSelectCmd.FromHand(choiceContext, base.Owner, new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1), null, this)).FirstOrDefault();
		if (chosen == null)
		{
			return;
		}
		// "无法打出" means the card carries 不可打出 (statuses/curses), not "you cannot afford it right now" — an
		// auto-play ignores energy, so 打扫 must still play expensive cards.
		if (chosen.Keywords.Contains(CardKeyword.Unplayable))
		{
			await CardCmd.Exhaust(choiceContext, chosen);
			return;
		}
		await CardCmd.AutoPlay(choiceContext, chosen, null);
		if (chosen.Pile != null && chosen.Pile.Type != PileType.Exhaust)
		{
			await CardCmd.Exhaust(choiceContext, chosen, causedByEthereal: false, skipVisuals: true);
		}
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}

/// <summary>清洁 - 蓝卡, 1c: 8 (10) damage, exhaust a card from your hand, hit once more per energy it cost.</summary>
public sealed class Cleaning : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(8m, ValueProp.Move) };

	public Cleaning() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		CardModel? chosen = (await CardSelectCmd.FromHand(choiceContext, base.Owner, new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1), null, this)).FirstOrDefault();
		int cost = chosen?.EnergyCost.GetWithModifiers(CostModifiers.All) ?? 0;
		if (chosen != null)
		{
			await CardCmd.Exhaust(choiceContext, chosen);
		}
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, base.DynamicVars.Damage.BaseValue, 1 + Math.Max(0, cost));
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
	}
}

/// <summary>狐，咬人 - 蓝卡, 1c power: at end of turn, all enemies take 7 (10) damage.</summary>
public sealed class FoxBite : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new DamageVar(7m, ValueProp.Move) };

	public FoxBite() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FoxBitePower>(choiceContext, base.Owner.Creature, base.DynamicVars.Damage.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>狐，保护 - 蓝卡, 1c (0c) power: at the start of your turn, gain block equal to half the doll's HP.</summary>
public sealed class FoxProtect : CardModel
{
	public FoxProtect() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FoxProtectPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}

/// <summary>狐，屯粮 - 蓝卡, 1c power: at end of turn, retain 2 (3) cards while the doll lives.</summary>
public sealed class FoxHoarding : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new CardsVar(2) };

	public FoxHoarding() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FoxHoardingPower>(choiceContext, base.Owner.Creature, base.DynamicVars.Cards.BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}

/// <summary>败犬故事会 - 蓝卡, 1c power: 1 (2) 释然 on all enemies each turn.</summary>
public sealed class LoserStory : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new PowerVar<ReliefPower>(1m) };

	public LoserStory() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<LoserStoryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["ReliefPower"].BaseValue, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["ReliefPower"].UpgradeValueBy(1m);
	}
}

/// <summary>想吃掉我的主播少女 (was 暴力美学) - 先古卡, 1c: 10 damage, plus 2 (3) per layer of 美妆.
/// Only ever handed out when the run enters 月读形态, so it is Ancient rarity and sits outside the pools.</summary>
public sealed class HungryStreamer : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new DamageVar(10m, ValueProp.Move),
		new DynamicVar("PerMakeup", 2m)
	};

	public HungryStreamer() : base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		decimal damage = Math.Min(base.DynamicVars.Damage.BaseValue + Fx.Makeup(base.Owner.Creature) * base.DynamicVars["PerMakeup"].BaseValue, 168m);
		await Fx.Hit(choiceContext, this, cardPlay, cardPlay.Target, damage);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["PerMakeup"].UpgradeValueBy(1m);
	}
}

/// <summary>心之壁 - 蓝卡, 1c: 2 (4) block, plus 3 (4) per layer of 暗恋.</summary>
public sealed class HeartBarrier : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar>
	{
		new BlockVar(2m, ValueProp.Move),
		new DynamicVar("PerCrush", 3m)
	};

	public HeartBarrier() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		decimal block = base.DynamicVars.Block.BaseValue + Fx.Crush(base.Owner.Creature) * base.DynamicVars["PerCrush"].BaseValue;
		await Fx.Block(choiceContext, this, cardPlay, block);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Block.UpgradeValueBy(2m);
		base.DynamicVars["PerCrush"].UpgradeValueBy(1m);
	}
}

/// <summary>派对游戏 - 蓝卡, 1c: draw 3 (4), then a random 脸红 or 心跳 into your hand.</summary>
public sealed class PartyGame : CardModel
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new List<DynamicVar> { new CardsVar(3) };

	public PartyGame() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await Fx.Draw(choiceContext, this, base.DynamicVars.Cards.BaseValue);
		await Fx.AddRandomStatus(choiceContext, base.Owner, base.CombatState, 1);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
