using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using Roka.Relics;

namespace Roka;

/// <summary>
/// The relic pool for 绫紬芦花.
///
/// It is not just for flavour: RelicModel.Pool resolves itself by searching every relic pool for
/// one that contains the relic, using a throwing First(), so a relic that sits in no pool breaks
/// any code that touches relic.Pool (hover tips, dynamic descriptions, energy icon lookup).
/// </summary>
public sealed class RokaRelicPool : RelicPoolModel
{
	// Reuses the Silent colour so the energy icon already exists in the base game.
	public override string EnergyColorName => "silent";

	protected override IEnumerable<RelicModel> GenerateAllRelics()
	{
		return new RelicModel[]
		{
			ModelDb.Relic<UnsentLetter>(),
			ModelDb.Relic<NoLongerMailedLetter>()
		};
	}
}
