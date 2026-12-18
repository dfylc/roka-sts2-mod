using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
namespace Roka;

/// <summary>
/// Run-scoped switches set by cards that change how 暗恋 works for the rest of the run.
///
/// The base game has no place to hang per-run state on a modded model, so this lives in a static and is
/// cleared whenever a new run starts (see Patches.PatchStartRunResetsFlags).
/// </summary>
public static class RunFlags
{
	/// <summary>
	/// 美妆 carried between combats. The power itself dies with the combat, so the stack count is mirrored
	/// here at the end of every fight and re-applied when the next one starts.
	/// </summary>
	public static int Makeup { get; set; }

	/// <summary>月读状态: once entered it lasts for the rest of the run.</summary>
	public static bool Tsukuyomi { get; set; }

	/// <summary>绽放形态: the second evolution, reached by filling 美妆 again while in 月读. Also permanent.</summary>
	public static bool Blossom { get; set; }

	public static void Reset()
	{
		Makeup = 0;
		Tsukuyomi = false;
		Blossom = false;
		MakeupCarry.Reset();
	}
}

/// <summary>
/// Per-turn "once per turn" bookkeeping for cards such as 翻找, which the base game has no keyword for.
/// Entries are keyed by player and dropped as soon as the turn number moves on.
/// </summary>
public static class TurnFlags
{
	private static readonly Dictionary<(Player, ICombatState?), (int turn, HashSet<string> used)> Used = new();

	/// <summary>Returns true the first time it is called for this player/turn/key, false afterwards.</summary>
	public static bool OnceThisTurn(Player player, string key)
	{
		// Turn numbers restart at 1 every combat, so the combat instance has to be part of the key:
		// keyed by turn number alone, a card used on turn 3 of combat A would be blocked on turn 3 of combat B.
		ICombatState? combatState = player.Creature?.CombatState;
		int turn = player.PlayerCombatState?.TurnNumber ?? -1;
		(Player, ICombatState?) id = (player, combatState);
		if (!Used.TryGetValue(id, out (int turn, HashSet<string> used) entry) || entry.turn != turn)
		{
			entry = (turn, new HashSet<string>());
			Used[id] = entry;
		}
		return entry.used.Add(key);
	}

	public static void Reset()
	{
		Used.Clear();
	}
}
