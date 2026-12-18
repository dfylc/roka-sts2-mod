using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using Roka.Cards;
using Roka.Powers;

namespace Roka;

/// <summary>
/// Explains the mod's own vocabulary the way the base game explains Weak or Vulnerable.
///
/// The cards, powers and the relic all talk about 暗恋 / 释然 / 心酸 / 美妆 and refer to the
/// token and status cards by name, but a player reading a card has no way to look those up.
/// Rather than hand-annotating 70-odd cards (and forgetting one whenever the text changes),
/// we scan the rendered description for the term names and append the matching bubble.
/// Both languages are listed because the text we scan is already localised.
/// </summary>
public static class Tips
{
	private static readonly (string Needle, Func<IHoverTip> Build)[] Terms =
	{
		("暗恋", () => HoverTipFactory.FromPower<SecretCrushPower>(null)),
		("Secret Crush", () => HoverTipFactory.FromPower<SecretCrushPower>(null)),
		("释然", () => HoverTipFactory.FromPower<ReliefPower>(null)),
		("Relief", () => HoverTipFactory.FromPower<ReliefPower>(null)),
		("心酸", () => HoverTipFactory.FromPower<HeartachePower>(null)),
		("Heartache", () => HoverTipFactory.FromPower<HeartachePower>(null)),
		("美妆", () => HoverTipFactory.FromPower<MakeupPower>(null)),
		("Makeup", () => HoverTipFactory.FromPower<MakeupPower>(null)),
		("打扮", () => OutfitTip()),
		("Outfit", () => OutfitTip()),
		("月读", () => HoverTipFactory.FromPower<TsukuyomiPower>(null)),
		("Tsukuyomi", () => HoverTipFactory.FromPower<TsukuyomiPower>(null)),
		("绽放", () => HoverTipFactory.FromPower<BlossomPower>(null)),
		("Blossom", () => HoverTipFactory.FromPower<BlossomPower>(null)),
		("后来", () => HoverTipFactory.FromPower<HoulaiPower>(null)),
		("Afterwards", () => HoverTipFactory.FromPower<HoulaiPower>(null)),
		("粉底液", () => HoverTipFactory.FromCard<Foundation>()),
		("Foundation", () => HoverTipFactory.FromCard<Foundation>()),
		("脸红", () => HoverTipFactory.FromCard<Blush>()),
		("Blush", () => HoverTipFactory.FromCard<Blush>()),
		("心跳", () => HoverTipFactory.FromCard<Palpitation>()),
		("Palpitation", () => HoverTipFactory.FromCard<Palpitation>()),
		("小狐狸玩偶", () => FoxDollTip()),
		("Fox Doll", () => FoxDollTip()),
		("人工制品", () => HoverTipFactory.FromPower<ArtifactPower>(null)),
		("Artifact", () => HoverTipFactory.FromPower<ArtifactPower>(null)),
		("梅雨季", () => HoverTipFactory.FromPower<RainySeasonPower>(null)),
		("Rainy Season", () => HoverTipFactory.FromPower<RainySeasonPower>(null)),
	};

	/// <summary>
	/// The doll is a summoned monster rather than a power, so it has no factory of its own; its
	/// explanation lives in the powers table under a keyword entry.
	/// </summary>
	public static IHoverTip FoxDollTip()
	{
		return new HoverTip(new LocString("powers", "FOX_DOLL_KEYWORD.title"), new LocString("powers", "FOX_DOLL_KEYWORD.description"));
	}

	/// <summary>打扮 has no engine keyword, so its explanation is a powers-table keyword entry too.</summary>
	public static IHoverTip OutfitTip()
	{
		return new HoverTip(new LocString("powers", "OUTFIT_KEYWORD.title"), new LocString("powers", "OUTFIT_KEYWORD.description"));
	}

	/// <summary>
	/// Appends a bubble for every term the description mentions. Already-present tips are kept as
	/// they are, so a card that spells out its own power var does not show the same bubble twice.
	/// </summary>
	public static List<IHoverTip> Append(List<IHoverTip> tips, string? description)
	{
		if (string.IsNullOrEmpty(description))
		{
			return tips;
		}
		foreach ((string needle, Func<IHoverTip> build) in Terms)
		{
			if (!description.Contains(needle, StringComparison.Ordinal))
			{
				continue;
			}
			IHoverTip tip;
			try
			{
				tip = build();
			}
			catch (Exception)
			{
				// A missing model must never break card rendering.
				continue;
			}
			if (tips.Any(existing => existing.Id == tip.Id))
			{
				continue;
			}
			tips.Add(tip);
		}
		return tips;
	}
}
