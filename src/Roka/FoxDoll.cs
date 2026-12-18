using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Roka.Powers;

namespace Roka;

/// <summary>
/// 小狐狸玩偶 - 绫紬芦花's summon.
///
/// Modelled on the base game's Osty pet (see OstyCmd/Monster): a 1 HP ally creature that is owned by
/// the player, so it sits on the player's side of the combat and can be healed/grown by 召唤.
/// </summary>
public sealed class FoxDollMonster : MonsterModel
{
	public override int MinInitialHp => 1;

	public override int MaxInitialHp => 1;

	// Points at the scene shipped in the mod's pck. Its Sprite2D is filled in at runtime from
	// art\fox.png, see PatchFoxDollVisuals.
	protected override string VisualsPath => SceneHelper.GetScenePath("creature_visuals/fox_doll");

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		// The doll never acts on its own: every effect it has is driven by cards or powers.
		MoveState idle = new MoveState("NOTHING_MOVE", _ => Task.CompletedTask);
		idle.FollowUpState = idle;
		return new MonsterMoveStateMachine(new List<MonsterState> { idle }, idle);
	}
}

/// <summary>
/// Everything the rest of the mod needs to know about the doll.
/// </summary>
public static class FoxDoll
{
	/// <summary>
	/// The doll creature for this player, or null when it has never been summoned this combat.
	///
	/// A fallen doll stays on the field as a corpse, and the pet list drops it the moment it is removed
	/// from combat, so look the creature up on the field as well as in the pet list. OstyCmd.Summon does
	/// the same thing, and without it a dead doll would be summoned as a brand new second doll.
	/// </summary>
	public static Creature? Of(Player? owner)
	{
		if (owner == null)
		{
			return null;
		}
		Creature? pet = owner.PlayerCombatState?.GetPet<FoxDollMonster>();
		if (pet != null)
		{
			return pet;
		}
		return owner.Creature.CombatState?.Allies.FirstOrDefault((Creature c) => c.Monster is FoxDollMonster && c.PetOwner == owner);
	}

	public static bool Alive(Player? owner)
	{
		return Of(owner)?.IsAlive ?? false;
	}

	/// <summary>Current HP of the doll, or 0 when there is no living doll.</summary>
	public static decimal Hp(Player? owner)
	{
		Creature? doll = Of(owner);
		if (doll == null || !doll.IsAlive)
		{
			return 0m;
		}
		return doll.CurrentHp;
	}

	/// <summary>
	/// 召唤 X: raise the doll's max HP by X (and heal it by the same amount), summoning it the first time.
	/// </summary>
	public static async Task Summon(PlayerChoiceContext choiceContext, Player owner, decimal amount, AbstractModel? source = null)
	{
		if (amount <= 0m)
		{
			return;
		}
		await SummonInternal(choiceContext, owner, amount);
		// 控制欲: "每当你召唤时，对所有敌人造成等量伤害" - the summon is the trigger, no matter where it came
		// from (card, relic, power), so the notification lives here rather than in the cards.
		foreach (ControlPower control in owner.Creature.Powers.OfType<ControlPower>().ToList())
		{
			await control.OnSummoned(choiceContext, amount);
		}
	}

	private static async Task SummonInternal(PlayerChoiceContext choiceContext, Player owner, decimal amount)
	{
		Creature? doll = Of(owner);
		if (doll != null && doll.IsAlive)
		{
			await CreatureCmd.GainMaxHp(doll, amount);
			await CreatureCmd.Heal(doll, amount, playAnim: false);
			return;
		}
		// A doll that already exists but died is revived rather than replaced, so its bond stays.
		if (doll != null)
		{
			owner.PlayerCombatState.AddPetInternal(doll);
			await CreatureCmd.SetMaxHp(doll, amount);
			// playAnim has to stay on: that is what runs the revive animation and makes the health bar
			// visible again. OstyCmd.Summon passes isReviving for exactly this reason.
			await CreatureCmd.Heal(doll, amount, playAnim: true);
			if (!doll.HasPower<FoxDollGuardPower>())
			{
				await PowerCmd.Apply<FoxDollGuardPower>(choiceContext, doll, 1m, null, null);
			}
			ReviveVisual(doll);
			return;
		}
		Creature fresh = await PlayerCmd.AddPet<FoxDollMonster>(owner);
		await CreatureCmd.SetMaxHp(fresh, amount);
		await CreatureCmd.Heal(fresh, amount, playAnim: false);
		await PowerCmd.Apply<FoxDollGuardPower>(choiceContext, fresh, 1m, null, null);
	}

	/// <summary>
	/// Rebuilds the doll's presentation after a revive. A creature with no Spine skeleton gets no death
	/// animation trigger, so the game leaves the node dimmed and its health bar hidden; ask the node to
	/// revive and clear any tint left on the visuals.
	/// </summary>
	private static void ReviveVisual(Creature doll)
	{
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(doll);
		if (node == null)
		{
			return;
		}
		node.StartReviveAnim();
		Untint(node.Visuals);
	}

	private static void Untint(Node node)
	{
		if (node is CanvasItem canvasItem)
		{
			canvasItem.Modulate = Colors.White;
			canvasItem.SelfModulate = Colors.White;
		}
		foreach (Node child in node.GetChildren())
		{
			Untint(child);
		}
	}

	/// <summary>Make the doll hit like a card would, credited to the player so 暗恋/释然 still apply.</summary>
	public static async Task Attack(PlayerChoiceContext choiceContext, CardModel card, CardPlay? cardPlay, Creature target, decimal damage)
	{
		await DamageCmd.Attack(damage)
			.FromCard(card, cardPlay)
			.Targeting(target)
			.WithNoAttackerAnim()
			.Execute(choiceContext);
	}

	public static async Task AttackAll(PlayerChoiceContext choiceContext, CardModel card, CardPlay? cardPlay, IEnumerable<Creature> targets, decimal damage)
	{
		await DamageCmd.Attack(damage)
			.FromCard(card, cardPlay)
			.TargetingAllOpponents(card.CombatState!)
			.WithNoAttackerAnim()
			.Execute(choiceContext);
	}
}

/// <summary>
/// Makes the doll absorb damage aimed at its owner.
///
/// This mirrors the base game's DieForYouPower, with one deliberate difference: the base version only
/// redirects powered attacks, while 芦花's doll also eats curse/status damage and debuff ticks such as 心酸.
/// </summary>
public sealed class FoxDollGuardPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldPlayVfx => false;

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
	{
		if (target != base.Owner.PetOwner?.Creature)
		{
			return target;
		}
		if (base.Owner.IsDead)
		{
			return target;
		}
		// 共同隐蔽: the doll steps aside this turn, so nothing is absorbed.
		Creature? master = base.Owner.PetOwner?.Creature;
		if (master != null && master.HasPower<HidingTogetherPower>())
		{
			return target;
		}
		return base.Owner;
	}

	public override bool ShouldAllowHitting(Creature creature)
	{
		return creature.IsAlive;
	}

	public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
	{
		if (creature != base.Owner)
		{
			return true;
		}
		return false;
	}

	public override bool ShouldPowerBeRemovedAfterOwnerDeath()
	{
		return false;
	}
}

/// <summary>
/// 共同隐蔽's second half: for this turn the doll no longer absorbs damage aimed at 芦花.
/// It is played on your own turn but the hits that matter land on the enemy turn, so the flag has to
/// survive until that turn ends (dropping it at the end of the player turn made it do nothing).
/// </summary>
public sealed class HidingTogetherPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			await PowerCmd.Remove(this);
		}
	}
}
