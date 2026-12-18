#if ROKA_DEV_DRIVE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using Roka.Cards;
using Roka.Powers;

namespace Roka;

/// <summary>
/// Development-only autopilot: starts a run as 绫紬芦花 without touching the menus, walks it into a
/// combat and writes screenshots of every screen. Enabled with the --roka-drive command line argument,
/// so it stays completely dormant during normal play.
///
/// It is deliberately a plain static class: Godot never dispatches _Ready to nodes this mod creates at
/// runtime, so the coroutine is kicked off through a deferred Callable and waits on the scene tree
/// instead of on a node of its own.
/// </summary>
public static class Drive
{
	private const string arg = "--roka-drive";

	private const string baseDir = "D:/sts2mod-tools/drive/";

	private static bool _started;

	public static bool Spawned => _started;

	private static bool _requested;

	public static bool Requested()
	{
		// ModEntry, the NGame patch and the tree patch all ask this question during startup, so the
		// answer is latched: the first call consumes the marker file and later calls must not flip to
		// "no" just because the marker is already gone.
		if (_requested)
		{
			return true;
		}
		// A marker file keeps the dev drive independent of command line arguments: launching through
		// Steam (which is the only way to avoid the Steamworks connection error) cannot pass arguments,
		// and a normal player's launch simply has no marker.
		if (File.Exists(baseDir + "RUN"))
		{
			// Burn the marker immediately: if this launch is the player's own run (a stale marker left behind by a
			// previous test), the drive must not hijack the next launch as well.
			try
			{
				File.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			_requested = true;
			return true;
		}
		foreach (string a in OS.GetCmdlineArgs())
		{
			if (a == arg)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Runs one damage figure through the real damage pipeline so 暗恋/释然 can be checked numerically.
	/// </summary>
	private static void Probe(string label, Player me, Creature? target, Creature? dealer, decimal amount)
	{
		ICombatState combat = me.Creature.CombatState!;
		decimal result = MegaCrit.Sts2.Core.Hooks.Hook.ModifyDamage(
			combat.RunState, combat, target, dealer, amount, ValueProp.Move,
			null, null, MegaCrit.Sts2.Core.Hooks.ModifyDamageHookType.All,
			MegaCrit.Sts2.Core.Entities.Cards.CardPreviewMode.None,
			out IEnumerable<AbstractModel> modifiers);
		string mods = string.Join(",", modifiers.Select(m => m.Id.Entry));
		Log($"{label}: {amount} -> {result} [{mods}]");
	}

	/// <summary>Prints the player's powers so a turn-start effect can be checked from the log.</summary>
	private static void DumpPowers(string label, Player? player)
	{
		if (player == null)
		{
			Log(label + ": no player");
			return;
		}
		string powers = string.Join(", ", player.Creature.Powers.Select(p => p.Id.Entry + "=" + p.Amount));
		Log($"{label}: energy={player.PlayerCombatState?.Energy} powers=[{powers}]");
	}

	/// <summary>
	/// Writes to its own file so the drive never depends on the shared godot.log (several instances
	/// and other mods write there).
	/// </summary>
	public static void St(string message)
	{
		try
		{
			Directory.CreateDirectory(baseDir);
			File.AppendAllText(baseDir + "drive.log", "[" + DateTime.Now.ToString("HH:mm:ss") + "] pid=" + OS.GetProcessId() + " " + message + "\n");
		}
		catch (Exception)
		{
		}
	}

	public static void Spawn(Node host)
	{
		if (_started || !Requested())
		{
			return;
		}
		_started = true;
		try
		{
			St("spawn: starting coroutine on " + host.GetPath());
			Task running = Run(host);
			St("spawn: coroutine object created, status=" + running.Status);
			TaskHelper.RunSafely(running);
			St("spawn: coroutine handed to TaskHelper");
		}
		catch (Exception ex)
		{
			St("spawn failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	internal static void Log(string message)
	{
		GD.Print("[RokaDrive] " + message);
		St(message);
	}

	/// <summary>
	/// Autoplays the cards currently in hand so their OnPlay code actually runs; every
	/// card is wrapped separately so one broken card cannot hide the rest.
	/// </summary>
	/// <summary>
	/// Diagnostic: injects one card through the console and lets the game itself play it, so a new
	/// card's effect can be checked without a human at the keyboard.
	/// </summary>
	private static async Task PlayOne(string entry)
	{
		await ConsoleCmd("energy 9");
		await ConsoleCmd("card " + entry);
		await Task.Delay(500);
		Player? player = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
		CardModel? card = player?.PlayerCombatState?.Hand.Cards.FirstOrDefault(c => c.Id.Entry == entry);
		if (player == null || card == null)
		{
			Log("play5: " + entry + " not in hand");
			return;
		}
		try
		{
			Creature? enemy = player.Creature.CombatState?.HittableEnemies.FirstOrDefault();
			TaskHelper.RunSafely(CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, enemy));
			Log("play5: queued " + entry);
		}
		catch (Exception ex)
		{
			Log("play5: " + entry + " threw " + ex.GetType().Name + ": " + ex.Message);
		}
		await Task.Delay(2600);
	}

	private static void PlayTest(Node host)
	{
		try
		{
			Player? player = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			PlayerCombatState? playerState = player?.PlayerCombatState;
			if (player == null || playerState == null)
			{
				Log("play test: no player combat state");
				return;
			}

			Creature? enemy = player.Creature.CombatState?.HittableEnemies.FirstOrDefault();
			foreach (CardModel card in playerState.Hand.Cards.ToList())
			{
				string entry = card.Id.Entry;
				try
				{
					TaskHelper.RunSafely(CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, enemy));
					Log("play test: queued " + entry);
				}
				catch (Exception ex)
				{
					Log("play test: " + entry + " threw " + ex.GetType().Name + ": " + ex.Message);
				}
			}
		}
		catch (Exception ex)
		{
			Log("play test failed: " + ex.Message);
		}
	}

	/// <summary>
	/// Diagnostic: parks the real mouse cursor over the first hand card we find and grabs a shot,
	/// so the keyword bubbles can be checked the way a player sees them.
	/// </summary>
	/// <summary>
	/// A card node is a bare Control whose artwork lives in child nodes, so its own rect is
	/// empty. The biggest visible child rect is the card face, which is what the mouse has to hit.
	/// </summary>
	private static Rect2 LargestRect(Node node)
	{
		Rect2 best = node is Control control ? control.GetGlobalRect() : default;
		foreach (Node child in node.GetChildren())
		{
			Rect2 rect = LargestRect(child);
			if (rect.Size.X * rect.Size.Y > best.Size.X * best.Size.Y)
			{
				best = rect;
			}
		}
		return best;
	}

	private static async Task AuditUpgradeKeyword(string entry, Player? me)
	{
		try
		{
			if (me?.PlayerCombatState == null)
			{
				Log($"audit3: no combat for {entry}");
				return;
			}
			await ConsoleCmd("card " + entry);
			await Task.Delay(200);
			CardModel? card = me.PlayerCombatState.Hand.Cards.FirstOrDefault(c => c.Id.Entry == entry);
			if (card == null)
			{
				Log($"audit3: {entry} not in hand");
				return;
			}
			Log($"audit3: {entry} before upgrade keywords=[{string.Join(",", card.Keywords)}]");
			int index = me.PlayerCombatState.Hand.Cards.ToList().IndexOf(card);
			await ConsoleCmd("upgrade " + index);
			await Task.Delay(200);
			CardModel? after = me.PlayerCombatState.Hand.Cards.FirstOrDefault(c => c.Id.Entry == entry);
			Log($"audit3: {entry} after upgrade keywords=[{string.Join(",", after == null ? "-" : string.Join(",", after.Keywords))}] upgraded={after?.IsUpgraded}");
		}
		catch (Exception ex)
		{
			Log($"audit3: {entry} threw {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static async Task HoverShot(Node host, string label)
	{
		try
		{
			MegaCrit.Sts2.Core.Nodes.Cards.NCard? target = All<MegaCrit.Sts2.Core.Nodes.Cards.NCard>(host)
				.Where(card => card.Model != null && card.IsVisibleInTree())
				.FirstOrDefault(card => card.Model!.HoverTips.Any(tip => tip.Id.StartsWith("POWER.") || tip.Id.StartsWith("CARD.")));
			if (target == null)
			{
				Log("hover: no card node found");
				return;
			}
			Rect2 rect = LargestRect(target);
			Vector2 centre = rect.Position + rect.Size * 0.5f;
			Log($"hover: {target.Model!.Id.Entry} at {centre} size={rect.Size}");
			// The mouse warp is unreliable in a headless run, so ask the game to draw the very
			// bubble set the card would show on hover. That proves the tips exist and render.
			MegaCrit.Sts2.Core.Nodes.HoverTips.NHoverTipSet? tips = MegaCrit.Sts2.Core.Nodes.HoverTips.NHoverTipSet.CreateAndShow(target, target.Model!.HoverTips);
			Log("hover: tip set " + (tips == null ? "null" : "shown"));
			Input.WarpMouse(centre);
			await Wait(host, 2.0);
			Shot(host, label);
		}
		catch (Exception ex)
		{
			Log("hover failed: " + ex.Message);
		}
	}

	/// <summary>
	/// Diagnostic: prints the hover bubbles attached to a handful of our cards, so the
	/// keyword explanations can be verified without a mouse.
	/// </summary>
	private static void DumpTips()
	{
		try
		{
			foreach (MegaCrit.Sts2.Core.Models.CardModel card in MegaCrit.Sts2.Core.Models.ModelDb.CardPool<Roka.RokaCardPool>().AllCards)
			{
				string ids = string.Join(",", card.HoverTips.Select(t => t.Id));
				Log($"tips: {card.Id.Entry} -> {ids}");
			}
		}
		catch (Exception ex)
		{
			Log("tips dump failed: " + ex.Message);
		}
	}

	/// <summary>
	/// Diagnostic: prints where the ally-side creatures ended up and how wide their bounds are,
	/// so the fox doll offset can be tuned against real numbers instead of guesses.
	/// </summary>
	private static void DumpAllyLayout()
	{
		try
		{
			MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom? room = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance;
			if (room == null)
			{
				Log("layout: no combat room");
				return;
			}
			foreach (MegaCrit.Sts2.Core.Nodes.Combat.NCreature node in room.CreatureNodes)
			{
				if (!node.Entity.IsPlayer && node.Entity.PetOwner == null)
				{
					continue;
				}
				string kind = node.Entity.Monster == null ? "player" : node.Entity.Monster.GetType().Name;
				Log($"layout: {kind} pos={node.Position} bounds={node.Visuals.Bounds.Size} scale={node.Visuals.Scale}");
			}
		}
		catch (Exception ex)
		{
			Log("layout dump failed: " + ex.Message);
		}
	}

	/// <summary>
	/// Diagnostic: prints the path and text of every visible label that shows a latin
	/// placeholder, used to hunt down stray debug text drawn over the battlefield.
	/// </summary>
	private static void DumpTextNodes(Node host)
	{
		int visited = 0;
		int labels = 0;
		try
		{
			Walk(host);
		}
		catch (Exception ex)
		{
			Log("text dump failed: " + ex.Message);
		}

		Log("text dump visited=" + visited + " labels=" + labels);

		WalkAll(host.GetNodeOrNull("Game/RootSceneContainer/Run/RoomContainer/CombatRoom/CombatSceneContainer/AllyContainer") ?? host);

		void WalkAll(Node node)
		{
			foreach (Node child in node.GetChildren())
			{
				Log("node " + child.GetPath() + " [" + child.GetClass() + " / " + child.GetType().Name + "]");
				WalkAll(child);
			}
		}

		void Walk(Node node)
		{
			foreach (Node child in node.GetChildren())
			{
				visited++;
				if (child is Label or RichTextLabel)
				{
					labels++;
					string text = child.Get("text").AsString();
					if (!string.IsNullOrWhiteSpace(text) && child is CanvasItem canvasItem && canvasItem.IsVisibleInTree())
					{
						Log("label " + child.GetPath() + " = '" + text.Replace("\n", "\\n") + "'");
					}
				}

				Walk(child);
			}
		}
	}

	private static async Task Frame(Node host)
	{
		SceneTree? tree = host.GetTree();
		if (tree != null)
		{
			await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
		}
	}

	private static async Task Wait(Node host, double seconds)
	{
		ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000.0);
		while (Time.GetTicksMsec() < until)
		{
			await Frame(host);
		}
	}

	private static void Shot(Node host, string label)
	{		try
		{
			Directory.CreateDirectory(baseDir);
			Image image = host.GetViewport().GetTexture().GetImage();
			string path = baseDir + label + ".png";
			Error err = image.SavePng(path);
			Log("shot " + label + " -> " + err + " " + image.GetWidth() + "x" + image.GetHeight());
		}
		catch (Exception ex)
		{
			Log("shot failed: " + ex.Message);
		}
	}

	private static async Task ConsoleCmd(string line)
	{
		try
		{
			DevConsole console = new DevConsole(shouldAllowDebugCommands: true);
			MegaCrit.Sts2.Core.DevConsole.CmdResult result = console.ProcessCommand(line);
			if (result.task != null)
			{
				await result.task;
			}
			Log("console '" + line + "' -> success=" + result.success + " msg=" + result.msg);
		}
		catch (Exception ex)
		{
			Log("console '" + line + "' failed: " + ex.Message);
		}
	}

	private static async Task Run(Node host)
	{
		try
		{
			await RunInner(host);
		}
		catch (Exception ex)
		{
			// A drive that dies must not leave the game hanging with the mods folder locked, otherwise the
			// next build cannot be copied in and the run has to be closed by hand.
			Log("EXCEPTION " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace);
			try
			{
				Shot(host, "99_crash");
				await Wait(host, 1.0);
			}
			catch (Exception)
			{
			}
			host.GetTree().Quit();
		}
	}

	private static async Task CharSelect(Node host)
	{
		try
		{
			MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NMainMenuSubmenuStack? stack = Find<MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NMainMenuSubmenuStack>(host);
			int polls = 0;
			while (stack == null && polls++ < 1200)
			{
				await Frame(host);
				stack = Find<MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NMainMenuSubmenuStack>(host);
			}
			Log("submenu stack = " + (stack == null ? "null after " + polls + " frames" : "found after " + polls + " frames"));
			if (stack == null)
			{
				return;
			}
			MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect.NCharacterSelectScreen screen = stack.GetSubmenuType<MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect.NCharacterSelectScreen>();
			screen.InitializeSingleplayer();
			stack.Push(screen);
			await Wait(host, 4.0);
			SelectOurs(host);
			await Wait(host, 4.0);
			Shot(host, "07_charselect");
		}
		catch (Exception ex)
		{
			Log("charselect failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static void Dismiss(Key key)
	{
		try
		{
			InputEventKey ev = new InputEventKey
			{
				Keycode = key,
				PhysicalKeycode = key,
				Pressed = true
			};
			Input.ParseInputEvent(ev);
			InputEventKey up = new InputEventKey
			{
				Keycode = key,
				PhysicalKeycode = key,
				Pressed = false
			};
			Input.ParseInputEvent(up);
		}
		catch (Exception ex)
		{
			Log("dismiss failed: " + ex.Message);
		}
	}

	private static void SelectOurs(Node host)
	{
		try
		{
			foreach (MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect.NCharacterSelectButton b in All<MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect.NCharacterSelectButton>(host))
			{
				if (b.Character is AyatsujiRoka)
				{
					Log("selecting our character button");
					b.Select();
					return;
				}
			}
			Log("our character button not found");
		}
		catch (Exception ex)
		{
			Log("select ours failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	/// <summary>
	/// Builds the current room's reward list the same way the game does at the end of a fight, so the relic's
	/// reward hook can be checked without clearing the room.
	/// </summary>
	private static async Task ProbeRewards(string label)
	{
		try
		{
			RunState? rs = RunManager.Instance.DebugOnlyGetState();
			Player? p = rs?.Players.FirstOrDefault();
			AbstractRoom? room = rs?.CurrentRoom;
			Log($"rewards: room={room?.GetType().Name} type={room?.RoomType}");
			if (rs == null || p == null || room == null)
			{
				return;
			}
			List<Reward> extra = new List<Reward>();
			bool hook = Hook.ModifyRewards(rs, p, extra, room).Any();
			Log($"rewards: hook added {extra.Count} anyHook={hook} -> {string.Join(",", extra.Select(r => r.GetType().Name))}");
			RewardsSet set = new RewardsSet(p);
			set.WithRewardsFromRoom(room);
			await set.GenerateWithoutOffering();
			Log($"rewards: set has {set.Rewards.Count} -> {string.Join(",", set.Rewards.Select(r => r.GetType().Name))}");
			foreach (Reward r in set.Rewards)
			{
				if (r is CardReward cr)
				{
					Log($"rewards: card reward cards={string.Join(",", cr.Cards.Select(c => c.Id.Entry))}");
				}
			}
		}
		catch (Exception ex)
		{
			Log("rewards: probe threw " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static List<T> All<T>(Node node) where T : Node
	{
		List<T> found = new List<T>();
		foreach (Node child in node.GetChildren())
		{
			if (child is T hit)
			{
				found.Add(hit);
			}
			found.AddRange(All<T>(child));
		}
		return found;
	}

	private static T? Find<T>(Node node) where T : Node
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is T hit)
			{
				return hit;
			}
			T? deeper = Find<T>(child);
			if (deeper != null)
			{
				return deeper;
			}
		}
		return null;
	}

	/// <summary>
	/// Plain-text description of every card, both unupgraded and upgraded, exactly as the tooltip
	/// renders it. Used to sync the wording back into the design doc.
	/// </summary>
	private static void DumpDescriptions()
	{
		foreach (CardModel card in ModelDb.CardPool<RokaCardPool>().AllCards)
		{
			CardModel copy = card.ToMutable();
			copy.UpgradeInternal();
			copy.FinalizeUpgradeInternal();
			Log("desc: " + card.Id.Entry + " ||| " + card.Title
				+ " ||| " + render(card) + " ||| " + render(copy));
		}

		static string render(CardModel model)
		{
			string text = model.Description.GetFormattedText();
			return text.Replace("\r", string.Empty).Replace("\n", "／");
		}
	}

	/// <summary>
	/// One line per card in our pool: entry, cost (base/upgraded), type, rarity and every dynamic var,
	/// so the numbers can be diffed against the design doc without reading the source.
	/// </summary>
	private static void DumpCardTable()
	{
		try
		{
			foreach (CardModel card in ModelDb.CardPool<RokaCardPool>().AllCards)
			{
				try
				{
					string line = $"cd: {card.Id.Entry} | {card.Title} | {card.Type} | {card.Rarity} | cost={card.EnergyCost.Canonical} | {VarText(card)}";
					CardModel up = card.ToMutable();
					up.UpgradeInternal();
					up.FinalizeUpgradeInternal();
					line += $" || up: cost={up.EnergyCost.Canonical} | {VarText(up)}";
					Log(line);
				}
				catch (Exception ex)
				{
					Log("cd: " + card.Id.Entry + " threw " + ex.GetType().Name + ": " + ex.Message);
				}
			}
			Log("cd: total=" + ModelDb.CardPool<RokaCardPool>().AllCards.ToList().Count.ToString());
		}
		catch (Exception ex)
		{
			Log("cd: failed " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static string VarText(CardModel card)
	{
		return string.Join(",", card.DynamicVars.Values.Select(v => v.Name + "=" + v.BaseValue.ToString("0.##")).ToList());
	}

	private static async Task ContinueSavedRun(Node host)
	{
		// Loads current_run.save and reports whether the carried 美妆 survived a real restart.
		try
		{
			if (!MegaCrit.Sts2.Core.Saves.SaveManager.Instance.IsProfileInitialized)
			{
				MegaCrit.Sts2.Core.Saves.SaveManager.Instance.InitProfileId();
			}
			Log($"mload: profile={MegaCrit.Sts2.Core.Saves.SaveManager.Instance.CurrentProfileId}");
			MegaCrit.Sts2.Core.Saves.ReadSaveResult<MegaCrit.Sts2.Core.Saves.SerializableRun> res =
				MegaCrit.Sts2.Core.Saves.SaveManager.Instance.LoadRunSave();
			if (res.SaveData == null)
			{
				Log($"mload: no save data ({res.Status})");
			}
			else
			{
				MegaCrit.Sts2.Core.Runs.RunState rs = MegaCrit.Sts2.Core.Runs.RunState.FromSerializable(res.SaveData);
				foreach (MegaCrit.Sts2.Core.Saves.Runs.SerializableRelic sr in res.SaveData.Players[0].Relics)
				{
					string ints = "none";
					if (sr.Props != null && sr.Props.ints != null)
					{
						ints = string.Join(",", sr.Props.ints.Select(i => i.name + "=" + i.value));
					}
					Log($"mload: save relic {sr.Id} ints={ints}");
				}
				Roka.Relics.UnsentLetter? manual = (Roka.Relics.UnsentLetter)MegaCrit.Sts2.Core.Models.RelicModel.FromSerializable(res.SaveData.Players[0].Relics[0]);
				Log($"mload: manual fill carried={manual.CarriedMakeup} tsuku={manual.InTsukuyomi}");
				Roka.Relics.UnsentLetter? rl = rs.Players[0].Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				Log($"mload: from save relicCarried={rl?.CarriedMakeup} tsuku={rl?.InTsukuyomi} relics={rs.Players[0].Relics.Count}");
				await MegaCrit.Sts2.Core.Runs.RunManager.Instance.SetUpSavedSingleplayer(rs, res.SaveData);
				// Same visual handoff the main-menu button performs; skipping it made LoadRun bail out to the menu.
				Player menuPlayer = rs.Players[0];
				try
				{
					MegaCrit.Sts2.Core.Commands.SfxCmd.Play(menuPlayer.Character.CharacterTransitionSfx);
				}
				catch (Exception ex)
				{
					Log("mload: sfx failed " + ex.GetType().Name);
				}
				await MegaCrit.Sts2.Core.Nodes.NGame.Instance!.Transition.FadeOut(0.8f, menuPlayer.Character.CharacterSelectTransitionPath, null);
				MegaCrit.Sts2.Core.Nodes.NGame.Instance!.ReactionContainer.InitializeNetworking(new MegaCrit.Sts2.Core.Multiplayer.NetSingleplayerGameService());
				await MegaCrit.Sts2.Core.Nodes.NGame.Instance!.LoadRun(rs, res.SaveData.PreFinishedRoom);
				await MegaCrit.Sts2.Core.Nodes.NGame.Instance!.Transition.FadeIn(0.8f, "res://materials/transitions/fade_transition_mat.tres", null);
				await Wait(host, 6.0);
				Player? mp = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				Roka.Relics.UnsentLetter? live = mp?.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				Log($"mload: after load relicCarried={live?.CarriedMakeup} tsuku={live?.InTsukuyomi} inCombat={mp?.Creature?.CombatState != null} makeup={(mp?.Creature == null ? -1 : Fx.Makeup(mp.Creature))}");
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 4.0);
				Player? mp2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (mp2?.Creature?.CombatState != null)
				{
					Log($"mload: next combat makeup={Fx.Makeup(mp2.Creature)} (expect 8)");
				}
			}
		}
		catch (Exception ex)
		{
			Log("mload failed " + ex.GetType().Name + ": " + ex.Message);
		}
		Shot(host, "64_mload");
		Log("mload: done");
	}

	/// <summary>Playability of a canonical card, for probes: the protected IsPlayable is not reachable here.</summary>
	private static string CanStartPlay(CardModel card, Player owner)
	{
		try
		{
			CardModel? copy = card.ToMutable();
			if (copy == null)
			{
				return "?";
			}
			copy.Owner = owner;
			return copy.CanPlay(out UnplayableReason reason, out AbstractModel? blocker) ? "True" : "False(" + reason + ")";
		}
		catch (Exception ex)
		{
			return "ERR:" + ex.GetType().Name;
		}
	}

	private static async Task RunInner(Node host)
	{
		Log("waiting for game");
		int guard = 0;
		while (NGame.Instance == null && guard++ < 6000)
		{
			await Frame(host);
			if (guard % 60 == 0)
			{
				St("still waiting, frames=" + guard);
			}
		}
		Log("game found after " + guard + " frames");
		await Wait(host, 10.0);
		Shot(host, "00_menu");
		if (File.Exists(baseDir + "NOCVC"))
		{
			// Verifies the mod on a machine that does NOT run CrossVersionCompat: the patch inventory has to
			// bind on its own, and a full combat has to run through the reward screen afterwards.
			try
			{
				System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance
					| System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
				int total = 0;
				foreach (System.Reflection.MethodBase mb in new HarmonyLib.Harmony("roka.ayatsujiroka").GetPatchedMethods())
				{
					total++;
					if (mb.Name.Contains("EndCombat") || mb.Name.Contains("CombatStart"))
					{
						Log($"nocvc: patched {mb.DeclaringType?.Name}.{mb.Name}({mb.GetParameters().Length})");
					}
				}
				Log($"nocvc: patched methods total={total}");
				foreach (System.Reflection.MethodInfo mi in typeof(MegaCrit.Sts2.Core.Combat.CombatManager).GetMethods(flags))
				{
					if (mi.Name != "EndCombatInternal")
					{
						continue;
					}
					HarmonyLib.Patches? info = HarmonyLib.Harmony.GetPatchInfo(mi);
					Log($"nocvc: EndCombatInternal({mi.GetParameters().Length}) postfixes={info?.Postfixes.Count ?? -1} owners={(info == null ? "-" : string.Join(",", info.Owners))}");
				}

				await CharSelect(host);
				Player ncPlayer = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(ncPlayer, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				Log("nocvc: run started, deck=" + ncPlayer.Deck.Cards.Count + " relics=" + ncPlayer.Relics.Count);

				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 4.0);
				await ConsoleCmd("energy 9");
				PlayTest(host);
				await Wait(host, 6.0);
				Player? ncMe = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				Log($"nocvc: after plays hp={ncMe?.Creature?.CurrentHp} hand={ncMe?.PlayerCombatState?.Hand.Cards.Count}");
				Shot(host, "B0_nocvc_fight");
				await ConsoleCmd("kill all");
				await Wait(host, 9.0);
				await ProbeRewards("nocvc/first");
				Shot(host, "B1_nocvc_rewards");

				await ConsoleCmd("fight BYRDONIS_ELITE");
				await Wait(host, 8.0);
				await ConsoleCmd("kill all");
				await Wait(host, 10.0);
				await ProbeRewards("nocvc/elite");
				Player? ncAfter = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
				Log($"nocvc: after elite gold={ncAfter?.Gold} hp={ncAfter?.Creature?.CurrentHp}");
				Shot(host, "B2_nocvc_elite");
				Log("nocvc: done");
			}
			catch (Exception ex)
			{
				Log("nocvc failed: " + ex.GetType().Name + ": " + ex.Message);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "PATCHCHK"))
		{
			try
			{
				System.Reflection.MethodBase before = HarmonyLib.AccessTools.Method(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "BeforeCombatStart");
				System.Reflection.MethodBase after = HarmonyLib.AccessTools.Method(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "AfterCombatEnd");
				Log($"patchchk: before={before?.Name} postfixes={HarmonyLib.Harmony.GetPatchInfo(before)?.Postfixes.Count ?? -1}");
				Log($"patchchk: after={after?.Name} postfixes={HarmonyLib.Harmony.GetPatchInfo(after)?.Postfixes.Count ?? -1}");
				int n = 0;
				foreach (System.Reflection.MethodBase mb in new HarmonyLib.Harmony("roka.patchchk").GetPatchedMethods()) { if (mb.Name.Contains("CombatStart") || mb.Name.Contains("CombatEnd")) { Log("patchchk: patched " + mb.DeclaringType?.Name + "." + mb.Name); n++; } }
				Log($"patchchk: combat-related patched methods={n}");
			}
			catch (Exception ex) { Log("patchchk failed: " + ex.Message); }
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "CARRY3"))
		{
			// Reproduces the co-op report: stacks gained in a fight whose end-of-combat hook never ran.
			try
			{
				await CharSelect(host);
				await Wait(host, 2.0);
				Player c3 = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(c3, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 6.0);
				Player? cd3 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (cd3?.Creature != null)
				{
					BlockingPlayerChoiceContext cx = new BlockingPlayerChoiceContext();
					await Fx.GainMakeup(cx, cd3.Creature, 8m, null);
					Log($"carry3: combat A makeup={Fx.Makeup(cd3.Creature)} mirror={MakeupCarry.Read(cd3)} relic={cd3.Relics.OfType<Relics.UnsentLetter>().FirstOrDefault()?.CarriedMakeup}");
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 7.0);
					Player? cd3b = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
					Log($"carry3: combat B makeup={Fx.Makeup(cd3b.Creature)} (expect 8, arrived without an end-of-combat hook)");
					Log("carry3: done");
				}
			}
			catch (Exception ex)
			{
				Log("carry3 failed: " + ex);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			return;
		}
		if (File.Exists(baseDir + "CARRY"))
		{
			// 美妆 carry + evolution for any character: the co-op fix.
			try
			{
				await CharSelect(host);
				await Wait(host, 2.0);
				Player carryPlayer = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(carryPlayer, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 5.0);
				Player? meC = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (meC?.Creature?.CombatState != null)
				{
					Log($"carry: isRoka={MakeupCarry.IsRoka(meC)} start makeup={Fx.Makeup(meC.Creature)}");
					BlockingPlayerChoiceContext cctx = new BlockingPlayerChoiceContext();
					await Fx.GainMakeup(cctx, meC.Creature, 50m, null);
					Log($"carry: after 50 -> makeup={Fx.Makeup(meC.Creature)} tsuk={meC.Creature.HasPower<TsukuyomiPower>()} read={MakeupCarry.Read(meC)}");
					await Fx.GainMakeup(cctx, meC.Creature, 50m, null);
					Log($"carry: after 50 again -> makeup={Fx.Makeup(meC.Creature)} blossom={meC.Creature.HasPower<BlossomPower>()} houlai={meC.Creature.GetPowerAmount<HoulaiPower>()} read={MakeupCarry.Read(meC)}");
					// Tiers are applied at the start of a real combat, so seed the carry and jump once more.
					MakeupCarry.Write(meC, 33, true, false);
					Log($"carry: seeded 33/tsuk -> {MakeupCarry.Read(meC)}");
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 7.0);
					Player? meC2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
					if (meC2?.Creature != null)
					{
						Log($"carry: combat B makeup={Fx.Makeup(meC2.Creature)} str={meC2.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>()} dex={meC2.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.DexterityPower>()} crush={Fx.Crush(meC2.Creature)} relief={Fx.Relief(meC2.Creature)} tsuk={meC2.Creature.HasPower<TsukuyomiPower>()} (expect 33/3/1/0/1/True)");
					}
					// Reload with a full bar while already in 月读: the next combat start must evolve, not re-enter.
					MakeupCarry.Write(meC2 ?? meC, 55, true, false);
					Log($"carry: seeded 55/tsuk -> {MakeupCarry.Read(meC2 ?? meC)}");
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 7.0);
					Player? meC3 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
					if (meC3?.Creature != null)
					{
						Log($"carry: combat C makeup={Fx.Makeup(meC3.Creature)} blossom={meC3.Creature.HasPower<BlossomPower>()} houlai={Fx.Crush(meC3.Creature)} read={MakeupCarry.Read(meC3)} (expect 0/True/x/(0,True,True))");
					}
					Log("carry: done");
				}
			}
			catch (Exception ex)
			{
				Log("carry failed: " + ex);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			return;
		}
		if (File.Exists(baseDir + "CARRY2"))
		{
			// A vanilla character: store-only carry (no relic) + mid-combat 月读.
			try
			{
				await CharSelect(host);
				await Wait(host, 2.0);
				Player sil = Player.CreateForNewRun(ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Silent>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(sil, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 6.0);
				ICombatState? cs = CombatManager.Instance?.DebugOnlyGetState();
				Player? silP = cs?.Players.FirstOrDefault();
				if (silP?.Creature != null && cs != null)
				{
					Log($"carry2: isRoka={MakeupCarry.IsRoka(silP)} hasLetter={silP.Relics.OfType<Relics.UnsentLetter>().Any()} makeup={Fx.Makeup(silP.Creature)}");
					MakeupCarry.WriteLive(silP, 33, false, false);
					Log($"carry2: store seeded -> read={MakeupCarry.Read(silP)}");
					await MakeupCarry.SetUpCombat(cs);
					Log($"carry2: after SetUpCombat makeup={Fx.Makeup(silP.Creature)} str={silP.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>()} dex={silP.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.DexterityPower>()} crush={Fx.Crush(silP.Creature)} (expect 33/3/1/0)");
					BlockingPlayerChoiceContext c2 = new BlockingPlayerChoiceContext();
					await Fx.GainMakeup(c2, silP.Creature, 17m, null);
					Log($"carry2: 33+17 -> makeup={Fx.Makeup(silP.Creature)} tsuk={silP.Creature.HasPower<TsukuyomiPower>()} read={MakeupCarry.Read(silP)} (expect 0 / True)");
					await Fx.GainMakeup(c2, silP.Creature, 50m, null);
					Log($"carry2: +50 -> makeup={Fx.Makeup(silP.Creature)} blossom={silP.Creature.HasPower<BlossomPower>()} read={MakeupCarry.Read(silP)} (expect 0 / True,True)");
					Log("carry2: done");
				}
			}
			catch (Exception ex)
			{
				Log("carry2 failed: " + ex);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			return;
		}
		if (File.Exists(baseDir + "BAL"))
		{
			try
			{
				// The character-select screen has to exist before a run can be created, exactly like SWITCH.
				await CharSelect(host);
				await Wait(host, 2.0);
				foreach (string entry in new string[] { "HEART_SURGE", "BOTTLES", "RELIEF", "FOX_BITE", "FOX_PROTECT", "LET_GO", "CONTROL_FREAK", "BEST_FRIEND" })
				{
					CardModel? c = ModelDb.CardPool<RokaCardPool>().AllCards.FirstOrDefault(x => x.Id.Entry == entry);
					CardModel? u = c?.ToMutable();
					u?.UpgradeInternal();
					u?.FinalizeUpgradeInternal();
					Log($"bal: {entry} cost={c?.EnergyCost.Canonical}/up={u?.EnergyCost.GetWithModifiers(CostModifiers.Local)} rarity={c?.Rarity} keywords={string.Join("+", c?.Keywords.Select(k => k.ToString()) ?? new string[0])}");
				}

				// The probe needs a live combat, so start a throwaway run first.
				Player balPlayer = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(balPlayer, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 5.0);
				Player? meP = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (meP?.Creature?.CombatState != null)
				{
					BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();

					// 1) 心潮澎湃: gaining 暗恋 must give block, losing it must not.
					await PowerCmd.Apply<HeartSurgePower>(ctx, meP.Creature, 2m, meP.Creature, null);
					decimal b0 = meP.Creature.Block;
					await Fx.GainCrush(ctx, meP.Creature, 1m, null);
					Log($"bal: heartsurge gain crush block {b0} -> {meP.Creature.Block} (expect +2)");
					b0 = meP.Creature.Block;
					await Fx.SpendCrush(ctx, meP.Creature, 1m, null);
					Log($"bal: heartsurge lose crush block {b0} -> {meP.Creature.Block} (expect unchanged)");
					b0 = meP.Creature.Block;
					Creature? foe0 = meP.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (foe0 != null)
					{
						// Go through PowerCmd so the applier is the player — that is what 心潮澎湃 reacts to.
						await PowerCmd.Apply<ReliefPower>(ctx, foe0, 1m, meP.Creature, null);
					}
					Log($"bal: heartsurge give relief block {b0} -> {meP.Creature.Block} (expect +2)");

					// 1b) 释然 applied by a power source (not a card) must still count for 心潮澎湃 via Applier().
					if (foe0 != null)
					{
						await PowerCmd.Apply<FinalBattlePower>(ctx, meP.Creature, 1m, meP.Creature, null);
						PowerModel? srcPow = meP.Creature.GetPower<FinalBattlePower>();
						if (srcPow != null)
						{
							b0 = meP.Creature.Block;
							await Fx.GainRelief(ctx, foe0, 1m, srcPow);
							Log($"bal: heartsurge power-sourced relief block {b0} -> {meP.Creature.Block} (expect +2)");
						}
					}

					// 4/5) 狐，咬人 / 狐，保护 scale off fixed numbers now.
					await PowerCmd.Apply<FoxBitePower>(ctx, meP.Creature, 7m, meP.Creature, null);
					await PowerCmd.Apply<FoxProtectPower>(ctx, meP.Creature, 1m, meP.Creature, null);
					Log($"bal: foxbite amount={Fx.Stacks<FoxBitePower>(meP.Creature)} foxprotect={Fx.Stacks<FoxProtectPower>(meP.Creature)} dollHp={FoxDoll.Hp(meP)}");

					// 7) 控制欲: flat damage per summon, not equal to the summon size.
					await PowerCmd.Apply<ControlPower>(ctx, meP.Creature, 2m, meP.Creature, null);
					await Wait(host, 0.5);

					// 2) 瓶瓶罐罐: gated on 美妆, and playing it must not spend any.
					CardModel bottles = meP.RunState.CreateCard<Roka.Cards.Bottles>(meP);
					System.Reflection.PropertyInfo? playable = typeof(CardModel).GetProperty(
						"IsPlayable",
						System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
					Log($"bal: bottles playable(no makeup)={playable?.GetValue(bottles)} makeup={Fx.Makeup(meP.Creature)} (expect False/0)");
					await Fx.GainMakeup(ctx, meP.Creature, 3m, null);
					Log($"bal: bottles playable(with makeup)={playable?.GetValue(bottles)} makeup={Fx.Makeup(meP.Creature)} (expect True/3)");
					Log($"bal: bottles kept its makeup cost var={ModelDb.CardPool<RokaCardPool>().AllCards.First(x => x.Id.Entry == "BOTTLES").DynamicVars.ContainsKey("Cost")} (expect False)");

					// 7) 控制欲: a 3-doll summon must still deal only the flat 2 per stack.
					Creature? foeC = meP.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (foeC != null)
					{
						decimal hp0 = foeC.CurrentHp;
						await FoxDoll.Summon(ctx, meP, 3m, null);
						await Wait(host, 0.5);
						Log($"bal: control x1 summon3 enemy {hp0} -> {foeC.CurrentHp} (expect -2, not -6)");
					}

					// 青梅不及天降: 7 (10) 心酸 on every enemy.
					CardModel cf = meP.RunState.CreateCard<Roka.Cards.ChildhoodFriend>(meP);
					CardModel cfU = meP.RunState.CreateCard<Roka.Cards.ChildhoodFriend>(meP);
					cfU.UpgradeInternal();
					cfU.FinalizeUpgradeInternal();
					Log($"bal: childhood friend base={cf.DynamicVars["HeartachePower"].BaseValue} up={cfU.DynamicVars["HeartachePower"].BaseValue} target={cf.TargetType}");

					// balance round 1.7.16: 暗恋/释然 3%, cost/vars of the retuned cards.
					CardModel crushCard = meP.RunState.CreateCard<Roka.Cards.SecretCrush>(meP);
					CardModel crushUp = meP.RunState.CreateCard<Roka.Cards.SecretCrush>(meP);
					crushUp.UpgradeInternal(); crushUp.FinalizeUpgradeInternal();
					Log($"bal: SECRET_CRUSH cost={crushCard.EnergyCost.Canonical} crush={crushCard.DynamicVars["SecretCrushPower"].BaseValue} upCrush={crushUp.DynamicVars["SecretCrushPower"].BaseValue}");
					Log($"bal: PCT crush={Roka.Powers.SecretCrushPower.PctPerStack} houlai={Roka.Powers.HoulaiPower.PctPerStack}");
					Roka.Cards.HeartWall hw = meP.RunState.CreateCard<Roka.Cards.HeartWall>(meP);
					Roka.Cards.HeartWall hwU = meP.RunState.CreateCard<Roka.Cards.HeartWall>(meP);
					hwU.UpgradeInternal(); hwU.FinalizeUpgradeInternal();
					Log($"bal: HEART_WALL block={hw.DynamicVars.Block.BaseValue} up={hwU.DynamicVars.Block.BaseValue} relief={hw.DynamicVars["ReliefPower"].BaseValue} upRelief={hwU.DynamicVars["ReliefPower"].BaseValue}");
					Roka.Cards.SmileMask sm = meP.RunState.CreateCard<Roka.Cards.SmileMask>(meP);
					Roka.Cards.SmileMask smU = meP.RunState.CreateCard<Roka.Cards.SmileMask>(meP);
					smU.UpgradeInternal(); smU.FinalizeUpgradeInternal();
					Log($"bal: SMILE_MASK block={sm.DynamicVars.Block.BaseValue} up={smU.DynamicVars.Block.BaseValue}");
					Roka.Cards.LoveBrain lb = meP.RunState.CreateCard<Roka.Cards.LoveBrain>(meP);
					Roka.Cards.LoveBrain lbU = meP.RunState.CreateCard<Roka.Cards.LoveBrain>(meP);
					lbU.UpgradeInternal(); lbU.FinalizeUpgradeInternal();
					Log($"bal: LOVE_BRAIN block={lb.DynamicVars.Block.BaseValue} up={lbU.DynamicVars.Block.BaseValue} crush={lb.DynamicVars["SecretCrushPower"].BaseValue} upCrush={lbU.DynamicVars["SecretCrushPower"].BaseValue}");
					Roka.Cards.GuardFox gf = meP.RunState.CreateCard<Roka.Cards.GuardFox>(meP);
					Roka.Cards.GuardFox gfU = meP.RunState.CreateCard<Roka.Cards.GuardFox>(meP);
					gfU.UpgradeInternal(); gfU.FinalizeUpgradeInternal();
					Log($"bal: GUARD_FOX block={gf.DynamicVars.Block.BaseValue} up={gfU.DynamicVars.Block.BaseValue} summon={gf.DynamicVars.Summon.BaseValue} upSummon={gfU.DynamicVars.Summon.BaseValue}");
					Roka.Cards.FinalBattle fb = meP.RunState.CreateCard<Roka.Cards.FinalBattle>(meP);
					Roka.Cards.FinalBattle fbU = meP.RunState.CreateCard<Roka.Cards.FinalBattle>(meP);
					fbU.UpgradeInternal(); fbU.FinalizeUpgradeInternal();
					Log($"bal: FINAL_BATTLE relief={fb.DynamicVars["ReliefPower"].BaseValue} upRelief={fbU.DynamicVars["ReliefPower"].BaseValue}");

					// multi-芦花: 失恋阵线联盟 must only feed off *your* doll (a second 芦花's doll is its own).
					Creature? foeM = meP.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (foeM != null)
					{
						await PowerCmd.Apply<HeartbreakAlliancePower>(ctx, meP.Creature, 1m, meP.Creature, null);
						await FoxDoll.Summon(ctx, meP, 6m, null);
						await Wait(host, 0.5);
						Creature? ownDoll = FoxDoll.Of(meP);
						Log($"multi: doll={(ownDoll == null ? "null" : ownDoll.CurrentHp.ToString())} alliance={Fx.Stacks<HeartbreakAlliancePower>(meP.Creature)} ownerMatch={ownDoll != null && ownDoll.PetOwner == meP}");
						if (ownDoll != null)
						{
							HeartbreakAlliancePower? alliance = meP.Creature.GetPower<HeartbreakAlliancePower>();
							if (alliance != null)
							{
								// Invoke the hook directly: a doll "taking 3 damage" is just a DamageResult, and this
								// isolates the owner guard from the engine's damage pipeline.
								decimal h0 = foeM.CurrentHp;
								await alliance.AfterCurrentHpChanged(ownDoll, -3m);
								await Wait(host, 0.6);
								Log($"multi: own doll hit 3 -> enemy {h0} -> {foeM.CurrentHp} (expect -3)");
								// Pretend this doll belongs to the other 芦花: the pet-owner setter refuses to touch a
								// pet, so the backing field is cleared directly.
								typeof(Creature).GetField("_petOwner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(ownDoll, null);
								decimal h1 = foeM.CurrentHp;
								await alliance.AfterCurrentHpChanged(ownDoll, -4m);
								await Wait(host, 0.6);
								Log($"multi: foreign doll hit 4 -> enemy {h1} -> {foeM.CurrentHp} (expect unchanged)");
							}
						}
					}

					// 3) 释然 no longer eats 暗恋.
					int crushBefore = Fx.Crush(meP.Creature);
					Log($"bal: relief crush before={crushBefore} (card no longer has a CrushCost var: {!ModelDb.CardPool<RokaCardPool>().AllCards.First(x => x.Id.Entry == "RELIEF").DynamicVars.ContainsKey("CrushCost")})");
				}
			}
			catch (Exception ex)
			{
				Log("bal failed: " + ex.GetType().Name + ": " + ex.Message);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "FIX3"))
		{
			// 1.7.20 regression probes: 活力 must ignore power damage, 失恋阵线联盟 must reflect a lethal hit,
			// and 美妆 spent down to zero must not be refunded by the next combat.
			try
			{
				await CharSelect(host);
				await Wait(host, 2.0);
				Player fixPlayer = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
				await NGame.Instance.StartNewSingleplayerRun(fixPlayer, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
				await Wait(host, 6.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 5.0);
				Player? meF = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (meF?.Creature?.CombatState != null)
				{
					BlockingPlayerChoiceContext ctxF = new BlockingPlayerChoiceContext();

					// (1) 赤牛/活力: 8 stacks of Vigor must not touch 控制欲 damage, and must survive it.
					await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.VigorPower>(ctxF, meF.Creature, 8m, meF.Creature, null);
					await PowerCmd.Apply<ControlPower>(ctxF, meF.Creature, 2m, meF.Creature, null);
					Creature? foeV = meF.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (foeV != null)
					{
						decimal hpV = foeV.CurrentHp;
						await FoxDoll.Summon(ctxF, meF, 1m, null);
						await Wait(host, 0.6);
						Log($"fix3: vigor {Fx.Stacks<MegaCrit.Sts2.Core.Models.Powers.VigorPower>(meF.Creature)} control hit {hpV} -> {foeV.CurrentHp} (expect -2, vigor still 8)");
					}

					// (1b) …while a real 攻击牌 still cashes 活力 in and spends it.
					Creature? foeS = meF.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (foeS != null)
					{
						decimal hpS = foeS.CurrentHp;
						await ConsoleCmd("card STRIKE_ROKA");
						await Wait(host, 0.8);
						CardModel? strike = PileType.Hand.GetPile(meF).Cards.FirstOrDefault(c => c.Id.Entry == "STRIKE_ROKA");
						if (strike != null)
						{
							await CardCmd.AutoPlay(ctxF, strike, foeS);
						}
						await Wait(host, 1.0);
						Log($"fix3: vigor {Fx.Stacks<MegaCrit.Sts2.Core.Models.Powers.VigorPower>(meF.Creature)} strike 6+8 hit {hpS} -> {foeS.CurrentHp} (expect -14, vigor 0)");
					}

					// (2) 失恋阵线联盟: a doll killed in one blow still reflects.
					await PowerCmd.Apply<HeartbreakAlliancePower>(ctxF, meF.Creature, 1m, meF.Creature, null);
					await FoxDoll.Summon(ctxF, meF, 12m, null);
					await Wait(host, 0.6);
					Creature? dollF = FoxDoll.Of(meF);
					Creature? foeL = meF.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (dollF != null && foeL != null)
					{
						decimal hpL = foeL.CurrentHp;
						// One hit for far more than the doll's HP: the engine skips AfterDamageReceived for a
						// target that dies, which is exactly the case that used to lose the reflection.
						await CreatureCmd.Damage(ctxF, dollF, dollF.CurrentHp + 40m, ValueProp.Move, foeL, null, null);
						await Wait(host, 1.2);
						Log($"fix3: alliance lethal doll hp={dollF.CurrentHp} enemy {hpL} -> {foeL.CurrentHp} (expect a hit of doll max hp)");
					}
					else
					{
						Log($"fix3: alliance lethal skipped doll={dollF != null} enemy={foeL != null}");
					}

					// (3) 美妆 carry: 5 stacks spent down to 0 must commit 0, not 5.
					MakeupCarry.WriteLive(meF, 5, false, false);
					await Fx.GainMakeup(ctxF, meF.Creature, 5m, null);
					MakeupCarry.CommitAll(meF.Creature.CombatState);
					Log($"fix3: carry kept {MakeupCarry.Read(meF).Makeup} (expect 5)");
					await Fx.SpendMakeup(ctxF, meF.Creature, 5m, null);
					MakeupCarry.CommitAll(meF.Creature.CombatState);
					Log($"fix3: carry after spending all {MakeupCarry.Read(meF).Makeup} (expect 0)");

					// (4) Power damage ignores 暗恋 / 释然: 5 stacks each must leave a 10-point power hit at exactly 10.
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
					Player? meP4 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
					Creature? foeP = meP4?.Creature.CombatState?.HittableEnemies.FirstOrDefault();
					if (meP4?.Creature != null && foeP != null)
					{
						await PowerCmd.Apply<SecretCrushPower>(ctxF, meP4.Creature, 5m, meP4.Creature, null);
						await PowerCmd.Apply<ReliefPower>(ctxF, foeP, 5m, meP4.Creature, null);
						Log($"fix3: power probe crush={Fx.Stacks<SecretCrushPower>(meP4.Creature)} relief={Fx.Stacks<ReliefPower>(foeP)} hp={foeP.CurrentHp}");
						decimal hpP = foeP.CurrentHp;
						await Fx.PowerDamage(ctxF, foeP, 10m, meP4.Creature);
						await Wait(host, 0.6);
						Log($"fix3: power hit {hpP} -> {foeP.CurrentHp} (expect -10)");
						decimal hpP2 = foeP.CurrentHp;
						await CreatureCmd.Damage(ctxF, foeP, 10m, ValueProp.Move, meP4.Creature, null, null);
						await Wait(host, 0.6);
						Log($"fix3: plain move hit same stacks {hpP2} -> {foeP.CurrentHp} (expect more than 10)");
					}
				}
			}
			catch (Exception ex)
			{
				Log("fix3 failed: " + ex.GetType().Name + ": " + ex.Message);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SWITCH"))
		{
			// Mod-config probe: the streamer toggle now lives on the BaseLib Mod Config page.
			try
			{
				await CharSelect(host);
				await Wait(host, 1.0);
				object? cfg = BaseLib.Config.ModConfigRegistry.Get("roka");
				Log("switch: config registered=" + (cfg != null) + " type=" + (cfg?.GetType().Name ?? "-"));
				Roka.Settings.GrantStreamer = false;
				Log("switch: after set false setting=" + Roka.Settings.GrantStreamer);
				Roka.Settings.GrantStreamer = true;
				Log("switch: after set true setting=" + Roka.Settings.GrantStreamer);
				Roka.Settings.FoxDollPurify = false;
				Log("switch: fox purify after set false=" + Roka.Settings.FoxDollPurify);
				Roka.Settings.FoxDollPurify = true;
				Log("switch: fox purify after set true=" + Roka.Settings.FoxDollPurify);
				Shot(host, "A0_switch_on");
			}
			catch (Exception ex)
			{
				Log("switch failed: " + ex.GetType().Name + ": " + ex.Message);
			}
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "MLOAD"))
		{
			// Loading a save must not be preceded by starting a run: that would overwrite the save on disk.
			await ContinueSavedRun(host);
			return;
		}
		await CharSelect(host);

		Player player;
		try
		{
			player = Player.CreateForNewRun(ModelDb.Character<AyatsujiRoka>(), new UnlockState(SaveManager.Instance.Progress), 1UL);
		}
		catch (Exception ex)
		{
			Log("cannot create player: " + ex);
			return;
		}
		Log("player character = " + player.Character.Id);

		RunState state;
		try
		{
			state = await NGame.Instance.StartNewSingleplayerRun(player, false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), "ROKATEST", GameMode.Standard, false, 0, null);
		}
		catch (Exception ex)
		{
			Log("cannot start run: " + ex);
			return;
		}
		Log("run started = " + (state != null));
		await Wait(host, 6.0);
		Shot(host, "01_run_start");
		await Wait(host, 3.0);
		Shot(host, "02_map");

		try
		{
			await RunManager.Instance.EnterRoomDebug(RoomType.Monster);
			Log("entered debug combat");
		}
		catch (Exception ex)
		{
			Log("combat failed: " + ex.Message);
		}
		await Wait(host, 8.0);
		Shot(host, "03_combat");
		if (File.Exists(baseDir + "RELIC2"))
		{
			await Wait(host, 1.0);
			Player? rp = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (rp?.Creature?.CombatState != null)
			{
				await ConsoleCmd("relic NO_LONGER_MAILED_LETTER");
				await Wait(host, 1.5);
				DumpPowers("relic2: after relic", rp);
				foreach (Creature e2 in rp.Creature.CombatState.HittableEnemies)
				{
					Log($"relic2: e2 {e2.Name} hp={e2.CurrentHp}/{e2.MaxHp} relief={Roka.Fx.Relief(e2)}");
				}
				MegaCrit.Sts2.Core.Models.RelicModel? plain = rp.Relics.FirstOrDefault(r => r is Roka.Relics.UnsentLetter && r is not Roka.Relics.NoLongerMailedLetter);
				Roka.Relics.NoLongerMailedLetter? strong = rp.Relics.OfType<Roka.Relics.NoLongerMailedLetter>().FirstOrDefault();
				if (plain != null && strong != null)
				{
					await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(plain);
					await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(strong);
					await Wait(host, 0.5);
					MegaCrit.Sts2.Core.Models.RelicModel fresh = ModelDb.Relic<Roka.Relics.NoLongerMailedLetter>().ToMutable();
					await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(fresh, rp);
					Log("relic2: swapped base letter for NoLongerMailedLetter");
					foreach (MegaCrit.Sts2.Core.Models.RelicModel r in rp.Relics)
					{
						Log($"relic2: relic {r.Id.Entry}");
					}
					await Wait(host, 1.0);
				}
				// Hooks are collected when a combat starts, so the swap only shows up in a fresh fight.
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 6.0);
				Player? rp2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (rp2?.Creature?.CombatState != null)
				{
					DumpPowers("relic2: fresh combat", rp2);
					foreach (Creature e3 in rp2.Creature.CombatState.HittableEnemies)
					{
						Log($"relic2: fresh enemy {e3.Name} relief={Roka.Fx.Relief(e3)}");
					}
					Creature? doll0 = rp2.Creature.CombatState.Allies.FirstOrDefault(c => c.Monster is Roka.FoxDollMonster);
					Log($"relic2: fresh doll={(doll0 == null ? "none" : doll0.CurrentHp + "/" + doll0.MaxHp)}");
					PlayerCmd.EndTurn(rp2, canBackOut: false);
					await Wait(host, 6.0);
					Creature? doll1 = rp2.Creature.CombatState?.Allies.FirstOrDefault(c => c.Monster is Roka.FoxDollMonster);
					Log($"relic2: after enemy turn doll={(doll1 == null ? "none" : doll1.CurrentHp + "/" + doll1.MaxHp)}");
				}
				Log("relic2: done");
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "MEMPROBE"))
		{
			await Wait(host, 1.0);
			Player? mp = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (mp?.Creature?.CombatState != null)
			{
				Creature? foe = mp.Creature.CombatState.HittableEnemies.FirstOrDefault();
				await ConsoleCmd("power RELIEF_POWER 3 0");
				DumpPowers("mem: before", mp);
				Probe("mem/plain deal", mp, foe, mp.Creature, 10m);
				Probe("mem/plain take", mp, mp.Creature, foe, 10m);
				await ConsoleCmd("power ROKA_MEMORY_POWER 1 0");
				DumpPowers("mem: memory on", mp);
				Probe("mem/memory deal", mp, foe, mp.Creature, 10m);
				Probe("mem/memory take", mp, mp.Creature, foe, 10m);
				await ConsoleCmd("power HEARTACHE_POWER 5 0");
				Log($"mem: heartache hp={mp.Creature.CurrentHp} block={mp.Creature.Block}");
				Roka.Powers.HeartachePower? ache = mp.Creature.Powers.OfType<Roka.Powers.HeartachePower>().FirstOrDefault();
				if (ache != null)
				{
					await ache.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Player, Array.Empty<Creature>());
					Log($"mem: after heartache tick hp={mp.Creature.CurrentHp} block={mp.Creature.Block} (expect block 5, hp unchanged)");
				}
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "ARCH"))
		{
			await Wait(host, 1.0);
			// Every ancient, every visit count: an empty pool makes the event dereference a null dialogue.
			MegaCrit.Sts2.Core.Models.ModelId rokaId = ModelDb.Character<AyatsujiRoka>().Id;
			foreach (MegaCrit.Sts2.Core.Models.EventModel ev in ModelDb.AllEvents.Concat(ModelDb.AllAncients))
			{
				MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet? set =
					(ev as MegaCrit.Sts2.Core.Models.AncientEventModel)?.DialogueSet
					?? (ev as MegaCrit.Sts2.Core.Models.Events.TheArchitect)?.DialogueSet;
				if (set == null)
				{
					continue;
				}
				string counts = string.Empty;
				foreach (int visits in new int[] { 0, 1, 2, 3, 5 })
				{
					int n = set.GetValidDialogues(rokaId, visits, visits, false).Count();
					counts += $" v{visits}={n}";
				}
				bool hasOurs = set.CharacterDialogues.ContainsKey("AYATSUJI_ROKA");
				Log($"arch: {ev.Id.Entry}{counts} agnostic={set.AgnosticDialogues.Count} ours={hasOurs}");
				if (!hasOurs && set.AgnosticDialogues.Count == 0)
				{
					Log($"arch: WARN {ev.Id.Entry} has neither 芦花 scripts nor agnostic lines");
				}
			}
			await ConsoleCmd("event THE_ARCHITECT");
			// The architect is not in ModelDb.AllEvents, so the console cannot reach it: enter its room directly.
			try
			{
				MegaCrit.Sts2.Core.Models.Events.TheArchitect arch = ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>();
				string counts = string.Empty;
				foreach (int visits in new int[] { 0, 1, 2, 3, 5 })
				{
					int n = arch.DialogueSet.GetValidDialogues(rokaId, visits, visits, false).Count();
					counts += $" v{visits}={n}";
				}
				Log($"arch: THE_ARCHITECT{counts}");
				await RunManager.Instance.EnterRoom(new MegaCrit.Sts2.Core.Rooms.EventRoom(arch));
			}
			catch (Exception ex)
			{
				Log("arch: architect room failed: " + ex.GetType().Name + " " + ex.Message);
			}
			await Wait(host, 8.0);
			Shot(host, "70_architect");
			Log("arch: architect event opened");
			await Wait(host, 3.0);
			Log("arch: still alive");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "ANCIENT"))
		{
			await Wait(host, 1.0);
			Log($"ancient: shred={ModelDb.Card<Shred>().Rarity} memory={ModelDb.Card<RokaMemory>().Rarity}");
			MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobas = ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>();
			Log($"ancient: orobas(unsent) -> {orobas.GetUpgradedStarterRelic(ModelDb.Relic<Roka.Relics.UnsentLetter>()).GetType().Name}");
			Log($"ancient: orobas(other) -> {orobas.GetUpgradedStarterRelic(ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.BurningBlood>()).GetType().Name}");
			Player? an = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (an != null)
			{
				MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth tooth = (MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth>().ToMutable();
				bool ok = tooth.SetupForPlayer(an);
				Log($"ancient: tooth setup={ok} ancientCard={tooth.DynamicVars["AncientCard"]}");
			}
			foreach (MegaCrit.Sts2.Core.Models.AncientEventModel ancient in ModelDb.AllAncients)
			{
				LogAncientDialogue(ancient.Id.Entry, ancient.DialogueSet);
			}
			try
			{
				MegaCrit.Sts2.Core.Models.EventModel architect = ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>();
				System.Reflection.PropertyInfo? pi = architect.GetType().GetProperty("DialogueSet");
				if (pi?.GetValue(architect) is MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet set)
				{
					LogAncientDialogue("THE_ARCHITECT", set);
				}
			}
			catch (Exception ex)
			{
				Log("ancient: architect failed " + ex.Message);
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "CARDDUMP"))
		{
			DumpCardTable();
			DumpDescriptions();
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "CARDLIB"))
		{
			// Reproduces 暂停 → 百科大全 → 卡牌总览 by pushing the library straight onto the run stack.
			MegaCrit.Sts2.Core.Nodes.Screens.NRunSubmenuStack? stack =
				All<MegaCrit.Sts2.Core.Nodes.Screens.NRunSubmenuStack>(host).FirstOrDefault();
			if (stack == null)
			{
				Log("cardlib: no run submenu stack found");
			}
			else
			{
				try
				{
					// Initialize first: the pause menu does this, and without it OnSubmenuOpened picks Ironclad.
					MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary.NCardLibrary lib =
						stack.GetSubmenuType<MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary.NCardLibrary>();
					lib.Initialize(RunManager.Instance.DebugOnlyGetState());
					stack.Push(lib);
					Log("cardlib: pushed " + lib.GetType().Name);
					await Wait(host, 8.0);
					Shot(host, "40_cardlib");
					int cards = All<MegaCrit.Sts2.Core.Nodes.Cards.NCard>(lib).Count;
					Log("cardlib: card nodes=" + cards);
					await Wait(host, 4.0);
					Shot(host, "41_cardlib_after");
					Log("cardlib: still alive");
				}
				catch (Exception ex)
				{
					Log("cardlib: threw " + ex.GetType().Name + ": " + ex.Message);
				}
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SHOP"))
		{
			Log("shop: entering shop room");
			await RunManager.Instance.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.Shop);
			await Wait(host, 7.0);
			Shot(host, "50_shop");
			Log("shop: shot taken");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "QUICK"))
		{
			// Fast visual pass: fill the hand with one of every artwork and quit.
			await ConsoleCmd("energy 9");
			foreach (string entry in new[]
			{
				"BLUSH", "PALPITATION", "SHRED", "ROKA_MEMORY", "FINAL_ROKA_FANTASY",
				"HEARTBREAK_ALLIANCE", "COSMETICS", "MAKEUP_BAG", "FLOWER_FIST", "CHARM"
			})
			{
				await ConsoleCmd("card " + entry);
			}
			await ConsoleCmd("power MAKEUP_POWER 3 0");
			await ConsoleCmd("power SECRET_CRUSH_POWER 2 0");
			await ConsoleCmd("power RELIEF_POWER 1 0");
			await ConsoleCmd("power ROKA_MEMORY_POWER 1 0");
			await Wait(host, 3.0);
			Shot(host, "30_quick_hand");
			await ConsoleCmd("card STRIKE_ROKA");
			await Wait(host, 1.5);
			Shot(host, "31_quick_hand2");
			Log("quick: done");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "HOARD2"))
		{
			// Same retain API the selection feeds, applied directly: proves the end-of-turn flush honours it.
			await Wait(host, 1.0);
			Player? me10 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me10?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
			}
			me10 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me10?.PlayerCombatState != null)
			{
				List<CardModel> hand = me10.PlayerCombatState.Hand.Cards.ToList();
				Log($"hoard2: hand before={hand.Count}");
				foreach (CardModel c in hand.Take(2))
				{
					CardCmd.ApplySingleTurnRetain(c);
					Log($"hoard2: retained {c.Id.Entry}");
				}
				PlayerCmd.EndTurn(me10, canBackOut: false);
				await Wait(host, 4.0);
				int after = me10.PlayerCombatState?.Hand.Cards.Count ?? -1;
				Log($"hoard2: hand after flush={after} (expect 2)");
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SWEEP"))
		{
			await Wait(host, 2.0);
			await ConsoleCmd("fight CULTISTS_NORMAL");
			await Wait(host, 4.0);
			Player? meW = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meW?.Creature?.CombatState == null)
			{
				Log("sweep: no combat");
				host.GetTree().Quit();
				return;
			}
			int okCount = 0;
			int failCount = 0;
			foreach (CardModel proto in ModelDb.CardPool<RokaCardPool>().AllCards.ToList())
			{
				CardModel card = meW.Creature.CombatState.CreateCard(proto, meW);
				CardModel up = meW.Creature.CombatState.CreateCard(proto, meW);
				if (up.IsUpgradable)
				{
					up.UpgradeInternal();
					up.FinalizeUpgradeInternal();
				}
				string desc;
				try
				{
					desc = card.Description.GetFormattedText().Replace("\r", string.Empty);
				}
				catch (Exception ex2)
				{
					desc = "DESC-ERROR " + ex2.Message;
				}
				if (desc.Contains("LOC") || desc.Contains("Missing") || desc.Contains("["))
				{
					Log($"sweep: {proto.Id.Entry} suspicious-desc={desc}");
				}
				Creature? target = meW.Creature.CombatState.HittableEnemies.FirstOrDefault();
				try
				{
					await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, target);
					okCount++;
				}
				catch (Exception ex)
				{
					failCount++;
					Log($"sweep: {proto.Id.Entry} PLAY-FAIL {ex.GetType().Name}: {ex.Message}");
				}
				await Wait(host, 0.35);
			}
			Log($"sweep: done ok={okCount} fail={failCount}");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "ICONS"))
		{
			await Wait(host, 1.0);
			Player? meI = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meI != null)
			{
				if (meI.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
				}
				string[] powersI = new string[]
				{
					"FINAL_BATTLE_POWER", "FOX_BITE_POWER", "FOX_DOLL_GUARD_POWER", "FOX_HOARDING_POWER",
					"FOX_PROTECT_POWER", "GROWING_PAINS_POWER", "HEARTACHE_POWER", "HEARTBEAT_POWER",
					"HEARTBREAK_ALLIANCE_POWER", "HEART_SURGE_POWER", "HIDING_TOGETHER_POWER", "LET_GO_POWER",
					"LITTLE_SURPRISE_POWER", "LOSER_STORY_POWER", "MENDING_POWER", "RAINY_SEASON_POWER",
					"TOUCH_UP_POWER", "TSUKUYOMI_POWER", "UNBOXING_POWER", "UNSTARTED_FIRST_LOVE_POWER",
					"WORRY_POWER"
				};
				foreach (string entryI in powersI)
				{
					await ConsoleCmd("power " + entryI + " 1 0");
					await Wait(host, 0.25);
				}
				Log($"icons: applied powers count={meI.Creature.Powers.Count}");
				await Wait(host, 1.5);
				Shot(host, "90_icons_powers");
				await Wait(host, 0.5);
				try
				{
					Directory.Delete(baseDir + "RUN");
				}
				catch (Exception)
				{
				}
				await Wait(host, 0.5);
				host.GetTree().Quit();
			}
			return;
		}
		if (File.Exists(baseDir + "LOOK"))
		{
			// Dev-only: puts 决战 into the hand so its ancient-style frame can be eyeballed in a screenshot.
			await Wait(host, 1.0);
			Player? meL = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meL != null)
			{
				if (meL.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
				}
				// Clear the starting hand first so 决战 ends up as the only card and is drawn large and centred.
				await ConsoleCmd("energy 9");
				PlayTest(host);
				await Wait(host, 4.0);
				await ConsoleCmd("card FINAL_BATTLE");
				await ConsoleCmd("card HUNGRY_STREAMER");
				await ConsoleCmd("card LOVER_SUMMON");
				await ConsoleCmd("card NEVER_GIVE_UP");
				await ConsoleCmd("card METAMORPHOSIS_ROKA");
				await Wait(host, 2.0);
				Shot(host, "93_final_card");
				MegaCrit.Sts2.Core.Nodes.Cards.NCard? node = All<MegaCrit.Sts2.Core.Nodes.Cards.NCard>(host)
					.FirstOrDefault(c => c.Model != null && c.Model.Id.Entry == "FINAL_BATTLE" && c.IsVisibleInTree());
				if (node != null)
				{
					Rect2 r = LargestRect(node);
					Log($"look: card node at {r.Position} size={r.Size}");
					// Dev-only: shrink and lift the node so the whole card fits the frame for inspection.
					foreach (MegaCrit.Sts2.Core.Nodes.Cards.NCard each in All<MegaCrit.Sts2.Core.Nodes.Cards.NCard>(host))
					{
						if (each.Model == null || !each.IsVisibleInTree())
						{
							continue;
						}
						each.Scale = new Vector2(0.55f, 0.55f);
						each.Position = new Vector2(each.Position.X, each.Position.Y - 500f);
					}
					await Wait(host, 1.5);
					Shot(host, "94_final_card_zoom");
				}
				Log("look: hand=" + string.Join(",", meL.PlayerCombatState!.Hand.Cards.Select(c => c.Id.Entry)));
				try
				{
					Directory.Delete(baseDir + "RUN");
				}
				catch (Exception)
				{
				}
				await Wait(host, 0.5);
				host.GetTree().Quit();
			}
			return;
		}
		if (File.Exists(baseDir + "STACK2"))
		{
			// 叠加验证：每一个「每回合/每次触发」类能力，打第二张时效果要翻倍。
			await Wait(host, 1.0);
			Player? meS2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meS2 != null)
			{
				if (meS2.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 6.0);
				}
				ICombatState? stS2 = meS2.Creature.CombatState;
				BlockingPlayerChoiceContext ctxS2 = new BlockingPlayerChoiceContext();
				if (stS2 != null)
				{
					// ---- 梅雨季：两层 -> 心酸多结算两次 ----
					await PowerCmd.Apply<RainySeasonPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<RainySeasonPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					int rainy = Fx.Stacks<RainySeasonPower>(meS2.Creature);
					Creature? foeS2 = stS2.HittableEnemies.FirstOrDefault();
					if (foeS2 != null)
					{
						decimal hp0 = foeS2.CurrentHp;
						await Fx.HeartacheTick(ctxS2, foeS2, 5m);
						await Wait(host, 1.0);
						Log($"stack2: rainy season x{rainy} tick 5 -> hp {hp0} -> {foeS2.CurrentHp} (expect -15)");
					}
					await PowerCmd.Remove<RainySeasonPower>(meS2.Creature);

					// ---- 狐，咬人：两层 -> 伤害翻倍 ----
					await PowerCmd.Apply<FoxBitePower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<FoxBitePower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					Log($"stack2: fox bite amount={Fx.Stacks<FoxBitePower>(meS2.Creature)} dollHp={FoxDoll.Hp(meS2)}");
					await PowerCmd.Remove<FoxBitePower>(meS2.Creature);

					// ---- 开箱活动：两层 -> 美妆 +2、手牌 +2 ----
					int mk0 = Fx.Makeup(meS2.Creature);
					int hd0 = CardPile.GetCards(meS2, PileType.Hand).Count();
					await PowerCmd.Apply<UnboxingPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<UnboxingPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					UnboxingPower? ub2 = meS2.Creature.GetPower<UnboxingPower>();
					if (ub2 != null)
					{
						await ub2.AfterPlayerTurnStart(ctxS2, meS2);
					}
					await Wait(host, 1.0);
					Log($"stack2: unboxing x{Fx.Stacks<UnboxingPower>(meS2.Creature)} makeup {mk0} -> {Fx.Makeup(meS2.Creature)} (expect +2) hand {hd0} -> {CardPile.GetCards(meS2, PileType.Hand).Count()} (expect +2)");
					await PowerCmd.Remove<UnboxingPower>(meS2.Creature);

					// ---- 心如刀割：两层 -> 每张消耗 +4 心酸 ----
					await PowerCmd.Apply<HeartCutPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<HeartCutPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					int hc0 = stS2.HittableEnemies.Sum(f => Fx.Heartache(f));
					CardModel? fodder2 = stS2.CreateCard<Roka.Cards.Cosmetics>(meS2);
					await CardCmd.Exhaust(ctxS2, fodder2);
					await Wait(host, 1.0);
					Log($"stack2: heartcut x{Fx.Stacks<HeartCutPower>(meS2.Creature)} exhaust -> heartache {hc0} -> {stS2.HittableEnemies.Sum(f => Fx.Heartache(f))} (expect +4 each)");
					await PowerCmd.Remove<HeartCutPower>(meS2.Creature);

					// ---- 控制欲：两层 -> 召唤伤害翻倍 ----
					await PowerCmd.Apply<ControlPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<ControlPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					int flee0 = stS2.HittableEnemies.Sum(f => (int)f.CurrentHp);
					await FoxDoll.Summon(ctxS2, meS2, 3m, null);
					await Wait(host, 1.0);
					Log($"stack2: control x{Fx.Stacks<ControlPower>(meS2.Creature)} summon3 -> enemy hp {flee0} -> {stS2.HittableEnemies.Sum(f => (int)f.CurrentHp)} (expect -6 each)");
					await PowerCmd.Remove<ControlPower>(meS2.Creature);

					// ---- 恋人：两层 -> 每张牌召唤 2 ----
					await PowerCmd.Apply<LoverSummonPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					await PowerCmd.Apply<LoverSummonPower>(ctxS2, meS2.Creature, 1m, meS2.Creature, null);
					int doll0 = FoxDoll.Of(meS2)?.MaxHp ?? 0;
					CardModel? play2 = stS2.CreateCard<Roka.Cards.Cosmetics>(meS2);
					await CardCmd.AutoPlay(ctxS2, play2, null);
					await Wait(host, 1.0);
					Log($"stack2: lover x{Fx.Stacks<LoverSummonPower>(meS2.Creature)} play -> doll {doll0} -> {FoxDoll.Of(meS2)?.MaxHp ?? 0} (expect +2)");
					await PowerCmd.Remove<LoverSummonPower>(meS2.Creature);
				}
			}
			try { Directory.Delete(baseDir + "STACK2"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "NEW2"))
		{
			await Wait(host, 1.0);
			Player? meN = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meN != null)
			{
				// ---- 卡池数值 / 关键字 ----
				foreach (string entry in new string[] { "HEART_CUT", "BEST_FRIEND", "BITTER", "HUNGRY_STREAMER" })
				{
					CardModel? c0 = ModelDb.CardPool<RokaCardPool>().AllCards.FirstOrDefault(c => c.Id.Entry == entry);
					if (c0 == null) { Log($"new2: {entry} MISSING"); continue; }
					CardModel c1 = c0.ToMutable();
					c1.UpgradeInternal(); c1.FinalizeUpgradeInternal();
					string k0 = string.Join("+", c0.Keywords.Select(k => k.ToString()));
					string k1 = string.Join("+", c1.Keywords.Select(k => k.ToString()));
					Log($"new2: {entry} {c0.Rarity}/{c0.Type}/cost={c0.EnergyCost.GetWithModifiers(CostModifiers.Local)} key=[{k0}] up: cost={c1.EnergyCost.GetWithModifiers(CostModifiers.Local)} key=[{k1}] base[{VarText(c0)}] up[{VarText(c1)}]");
				}

				if (meN.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 6.0);
				}
				ICombatState? stN = meN.Creature.CombatState;
				if (stN != null)
				{
					// ---- 心如刀割：消耗一张牌 -> 全体 +2 心酸 ----
					await PowerCmd.Apply<HeartCutPower>(new BlockingPlayerChoiceContext(), meN.Creature, 1m, meN.Creature, null);
					List<Creature> foesN = stN.HittableEnemies.ToList();
					int beforeSum = foesN.Sum(f => Fx.Heartache(f));
					CardModel? fodder = stN.CreateCard<Roka.Cards.Cosmetics>(meN);
					await CardCmd.Exhaust(new BlockingPlayerChoiceContext(), fodder);
					await Wait(host, 1.0);
					int afterSum = stN.HittableEnemies.Sum(f => Fx.Heartache(f));
					Log($"new2: heartcut exhaust -> enemy heartache {beforeSum} -> {afterSum} (expect +2 per enemy, {stN.HittableEnemies.Count()} enemies)");
					await PowerCmd.Remove<HeartCutPower>(meN.Creature);

					// ---- 最佳挚友：只有卡牌给的格挡才变身召唤 ----
					int dollBefore = FoxDoll.Of(meN)?.MaxHp ?? 0;
					int blockBefore = meN.Creature.Block;
					await PowerCmd.Apply<BestFriendPower>(new BlockingPlayerChoiceContext(), meN.Creature, 1m, meN.Creature, null);
					// (a) 非卡牌来源（相当于「狐，保护」这类能力给的格挡）：应当照常获得，不转化
					await CreatureCmd.GainBlock(meN.Creature, 5m, ValueProp.Unpowered, null);
					await Wait(host, 1.5);
					Log($"new2: best friend powerblock {blockBefore} -> {meN.Creature.Block} (expect +5 kept) dolls {dollBefore} -> {FoxDoll.Of(meN)?.MaxHp ?? 0} (expect unchanged)");
					// (b) 卡牌给的格挡：应当全额转成召唤、自身格挡为 0
					int dollMid = FoxDoll.Of(meN)?.MaxHp ?? 0;
					int blockMid = meN.Creature.Block;
					CardModel defend = stN.CreateCard<Roka.Cards.DefendRoka>(meN);
					await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), defend, null);
					await Wait(host, 1.5);
					Log($"new2: best friend cardblock {blockMid} -> {meN.Creature.Block} (expect +5 from 防御) dolls {dollMid} -> {FoxDoll.Of(meN)?.MaxHp ?? 0} (expect -5)");
					await PowerCmd.Remove<BestFriendPower>(meN.Creature);

					// ---- 开箱活动：每回合 1 美妆 + 1 张脸红/心跳 ----
					int makeupB = Fx.Makeup(meN.Creature);
					int handB = CardPile.GetCards(meN, PileType.Hand).Count();
					await PowerCmd.Apply<UnboxingPower>(new BlockingPlayerChoiceContext(), meN.Creature, 1m, meN.Creature, null);
					UnboxingPower? ub = meN.Creature.GetPower<UnboxingPower>();
					if (ub != null)
					{
						await ub.AfterPlayerTurnStart(new BlockingPlayerChoiceContext(), meN);
					}
					await Wait(host, 1.0);
					int handA = CardPile.GetCards(meN, PileType.Hand).Count();
					Log($"new2: unboxing makeup {makeupB} -> {Fx.Makeup(meN.Creature)} (expect +1) hand {handB} -> {handA} (expect +1)");
				}
			}
			try { Directory.Delete(baseDir + "NEW2"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "NINE2"))
		{
			await Wait(host, 1.0);
			Player? meT = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			MegaCrit.Sts2.Core.Runs.IRunState? rsT = meT?.RunState;
			if (meT != null && rsT != null)
			{
				// ---- 数值核对（本体 / 升级） ----
				foreach (string entry in new string[] { "GUARD_FOX", "VIOLENT_AESTHETICS", "IM_THE_ONE", "ACCEPT_THIS_PUNCH" })
				{
					CardModel? c0 = ModelDb.CardPool<RokaCardPool>().AllCards.FirstOrDefault(c => c.Id.Entry == entry);
					if (c0 == null)
					{
						Log($"nine2: {entry} MISSING");
						continue;
					}
					CardModel c1 = c0.ToMutable();
					c1.UpgradeInternal();
					c1.FinalizeUpgradeInternal();
					Log($"nine2: {entry} base[{VarText(c0)}] up[{VarText(c1)}]");
				}
				if (meT.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
					meT = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				}
				if (meT?.Creature?.CombatState != null)
				{
					// ---- 闺蜜的女友：不再消耗暗恋，能量上限 4 ----
					await ConsoleCmd("energy 0");
					await ConsoleCmd("power SECRET_CRUSH_POWER 10 0");
					await Wait(host, 1.0);
					await ConsoleCmd("card BESTIE_GIRLFRIEND");
					await Wait(host, 1.0);
					CardModel? bestie = meT.PlayerCombatState?.Hand.Cards.LastOrDefault(c => c.Id.Entry == "BESTIE_GIRLFRIEND");
					if (bestie != null)
					{
						int crushBefore = Fx.Crush(meT.Creature);
						int energyBefore = meT.PlayerCombatState?.Energy ?? -1;
						await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), bestie, null);
						await Wait(host, 1.5);
						Log($"nine2: bestie crush {crushBefore} -> {Fx.Crush(meT.Creature)} (expect unchanged) energy {energyBefore} -> {meT.PlayerCombatState?.Energy} (expect +4)");
					}
					// ---- 最芦幻想：不消耗暗恋，按暗恋层数重复 ----
					Creature? foeT = meT.Creature.CombatState.HittableEnemies.FirstOrDefault();
					if (foeT != null)
					{
						await ConsoleCmd("power SECRET_CRUSH_POWER 3 0");
						await Fx.GainRelief(new BlockingPlayerChoiceContext(), foeT, 2m, null);
						await ConsoleCmd("energy 9");
						await Wait(host, 1.0);
						int crushB = Fx.Crush(meT.Creature);
						int hpB = foeT.CurrentHp;
						int reliefB = (int)Fx.Relief(foeT);
						await ConsoleCmd("card FINAL_ROKA_FANTASY");
						await Wait(host, 1.0);
						CardModel? fantasy = meT.PlayerCombatState?.Hand.Cards.LastOrDefault(c => c.Id.Entry == "FINAL_ROKA_FANTASY");
						if (fantasy != null)
						{
							await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), fantasy, null);
							await Wait(host, 2.5);
							Log($"nine2: fantasy crush {crushB} -> {Fx.Crush(meT.Creature)} (expect unchanged) crushStacks={crushB} relief={reliefB} enemy hp {hpB} -> {foeT.CurrentHp}");
						}
					}
					// ---- 与「超时空辉夜姬」共存：欧洛巴斯换遗物仍指向我们的升级遗物 ----
					MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobas2 = (MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().ToMutable();
					Log($"nine2: orobas(unsent) -> {orobas2.GetUpgradedStarterRelic(ModelDb.Relic<Roka.Relics.UnsentLetter>()).Id.Entry}");
					MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobas3 = (MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().ToMutable();
					Log($"nine2: orobas(blackblood) -> {orobas3.GetUpgradedStarterRelic(ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.BurningBlood>()).Id.Entry} (expect BLACK_BLOOD)");
				}
			}
			try
			{
				Directory.Delete(baseDir + "NINE2");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "OBT"))
		{
			await Wait(host, 1.0);
			Player? meO = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meO?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
				meO = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			}
			if (meO != null)
			{
				Roka.Relics.UnsentLetter? letter = meO.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				if (letter == null)
				{
					Log("obt: no unsent letter on player");
				}
				else
				{
					letter.CarriedMakeup = 8;
					Log($"obt: before relics=[{string.Join(",", meO.Relics.Select(r => r.Id.Entry + ":" + (r is Roka.Relics.NoLongerMailedLetter n0 ? n0.CarriedMakeup : 0)))}]");
					MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobasO = (MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().ToMutable();
					await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(orobasO, meO);
					await Wait(host, 2.0);
					string after = string.Join(",", meO.Relics.Select(r => r.Id.Entry + ":" + (r is Roka.Relics.NoLongerMailedLetter n1 ? n1.CarriedMakeup : 0)));
					Log($"obt: after relics=[{after}] (expect NO_LONGER_MAILED_LETTER:8)");
				}
			}
			try
			{
				Directory.Delete(baseDir + "OBT");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "BLOSSOM"))
		{
			await Wait(host, 1.0);
			Player? meB = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meB?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
				meB = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			}
			if (meB?.Creature?.CombatState != null)
			{
				BlockingPlayerChoiceContext ctxB = new BlockingPlayerChoiceContext();
				foreach (string entry in new string[] { "HUNGRY_STREAMER", "CONTROL_FREAK", "CHASE_LIGHT", "LOVER_SUMMON", "NEVER_GIVE_UP", "METAMORPHOSIS_ROKA" })
				{
					CardModel? cB = ModelDb.CardPool<RokaCardPool>().AllCards.FirstOrDefault(c => c.Id.Entry == entry);
					Log($"blossom: card {entry} = {(cB == null ? "MISSING" : cB.Rarity + "/" + cB.Type + "/cost=" + cB.EnergyCost.Canonical)}");
				}
				Roka.Relics.UnsentLetter? relB = meB.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				if (relB != null)
				{
					relB.CarriedMakeup = 50;
					relB.InTsukuyomi = true;
					System.Reflection.MethodInfo? begin = typeof(MakeupCarry).GetMethod("SetUpCombat", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
					if (begin?.Invoke(null, new object[] { meB.Creature.CombatState }) is Task tB)
					{
						await tB;
					}
					Log($"blossom: evolved blossom={RunFlags.Blossom} tsuk={RunFlags.Tsukuyomi} makeup={Fx.Makeup(meB.Creature)}");
					DumpPowers("blossom/evolved", meB);
				}
				await Fx.GainCrush(ctxB, meB.Creature, 3m, null);
				await Fx.GainRelief(ctxB, meB.Creature, 2m, null);
				Log($"blossom: crush={Fx.Crush(meB.Creature)} relief={Fx.Relief(meB.Creature)} houlai={Fx.Stacks<HoulaiPower>(meB.Creature)} rawCrush={Fx.Stacks<SecretCrushPower>(meB.Creature)} rawRelief={Fx.Stacks<ReliefPower>(meB.Creature)} (expect 5/5/5/0/0)");
				int hpSurgeB = meB.Creature.Block;
				await PowerCmd.Apply<HeartSurgePower>(ctxB, meB.Creature, 4m, meB.Creature, null);
				await Fx.SpendCrush(ctxB, meB.Creature, 2m, null);
				Log($"blossom: spend crush 2 -> crush={Fx.Crush(meB.Creature)} houlai={Fx.Stacks<HoulaiPower>(meB.Creature)} rawCrush={Fx.Stacks<SecretCrushPower>(meB.Creature)} (expect 3/3/0)");
				Log($"blossom: heartsurge block {hpSurgeB} -> {meB.Creature.Block} (expect +4 from lost 后来)");
				await Fx.SpendRelief(ctxB, meB.Creature, 1m, null);
				Log($"blossom: spend relief 1 -> crush={Fx.Crush(meB.Creature)} houlai={Fx.Stacks<HoulaiPower>(meB.Creature)} rawRelief={Fx.Stacks<ReliefPower>(meB.Creature)} (expect 2/2/0)");
				decimal hpB = meB.Creature.CurrentHp;
				await PowerCmd.Apply<HeartachePower>(ctxB, meB.Creature, 3m, meB.Creature, null);
				await Fx.HeartacheTick(ctxB, meB.Creature, 3m);
				Log($"blossom: heartache tick hp {hpB} -> {meB.Creature.CurrentHp} (expect unchanged)");
				CardModel? outfitB = ModelDb.CardPool<RokaCardPool>().AllCards.FirstOrDefault(c => c is OutfitCard)?.ToMutable();
				int makeBefore = Fx.Makeup(meB.Creature);
				if (outfitB != null)
				{
					await Fx.GainOutfitMakeup(ctxB, meB.Creature, 1m, null);
				}
				Log($"blossom: outfit makeup {makeBefore} -> {Fx.Makeup(meB.Creature)} in tsukuyomi (expect +2)");
				BlossomPower? bloom = meB.Creature.Powers.OfType<BlossomPower>().FirstOrDefault();
				if (bloom != null)
				{
					await bloom.AfterPlayerTurnStart(ctxB, meB);
				}
				bool hasMetaDirect = meB.PlayerCombatState?.Hand.Cards.Any(c => c is MetamorphosisRoka) == true;
				Log($"blossom: direct turn-start hook -> Metamorphosis in hand={hasMetaDirect} (expect True)");
				PlayerCmd.EndTurn(meB, canBackOut: false);
				await Wait(host, 4.0);
				bool hasMeta = meB.PlayerCombatState?.Hand.Cards.Any(c => c is MetamorphosisRoka) == true;
				Log($"blossom: turn start Metamorphosis in hand={hasMeta} (expect True)");
				DumpPowers("blossom/next turn", meB);
			}
			try
			{
				Directory.Delete(baseDir + "BLOSSOM");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			Shot(host, "92_blossom");
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "STACK"))
		{
			await Wait(host, 1.0);
			Player? meK = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meK?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
				meK = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			}
			if (meK?.Creature?.CombatState != null)
			{
				BlockingPlayerChoiceContext ctxK = new BlockingPlayerChoiceContext();
				Creature? foeK = meK.Creature.CombatState.HittableEnemies.FirstOrDefault();
				// 决战 x2 -> 层数应为 2，回合结束时给全体 2 层释然
				await PowerCmd.Apply<FinalBattlePower>(ctxK, meK.Creature, 1m, meK.Creature, null);
				await PowerCmd.Apply<FinalBattlePower>(ctxK, meK.Creature, 1m, meK.Creature, null);
				FinalBattlePower? fb = meK.Creature.Powers.OfType<FinalBattlePower>().FirstOrDefault();
				Log($"stack: final battle amount={fb?.Amount} (expect 2)");
				int reliefBefore = foeK == null ? -1 : (int)Fx.Relief(foeK);
				PlayerCmd.EndTurn(meK, canBackOut: false);
				await Wait(host, 4.0);
				int reliefAfter = foeK == null ? -1 : (int)Fx.Relief(foeK);
				Log($"stack: enemy relief {reliefBefore} -> {reliefAfter} (expect +2 from 决战)");
				// 暗恋是一个人的事情 x2 -> 层数 20，每层暗恋额外 +25%
				await ConsoleCmd("power SECRET_CRUSH_POWER 2 0");
				await PowerCmd.Apply<OneSidedLovePower>(ctxK, meK.Creature, 10m, meK.Creature, null);
				await PowerCmd.Apply<OneSidedLovePower>(ctxK, meK.Creature, 10m, meK.Creature, null);
				OneSidedLovePower? osl = meK.Creature.Powers.OfType<OneSidedLovePower>().FirstOrDefault();
				Log($"stack: one sided amount={osl?.Amount} (expect 20)");
				if (meK.Creature.CombatState != null && foeK != null)
				{
					Probe("stack/osl x2 deal", meK, foeK, meK.Creature, 10m);
					Probe("stack/osl x2 take", meK, meK.Creature, foeK, 10m);
				}
			}
			try
			{
				Directory.Delete(baseDir + "STACK");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "NINE"))
		{
			await Wait(host, 1.0);
			Player? meS = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			MegaCrit.Sts2.Core.Runs.IRunState? rsS = meS?.RunState;
			if (meS != null && rsS != null)
			{
				if (meS.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
					meS = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				}
				// ---- 第 3 项：每当你消耗一张牌，召唤 1 ----
				await ConsoleCmd("energy 9");
				await ConsoleCmd("card COSMETICS");
				await Wait(host, 1.0);
				Log($"nine: doll before exhaust alive={FoxDoll.Alive(meS)} max={FoxDoll.Of(meS)?.MaxHp}");
				CardModel? victim = meS.PlayerCombatState?.Hand.Cards.LastOrDefault();
				if (victim != null)
				{
					await CardCmd.Exhaust(new BlockingPlayerChoiceContext(), victim);
					await Wait(host, 1.5);
					Log($"nine: doll after exhaust alive={FoxDoll.Alive(meS)} max={FoxDoll.Of(meS)?.MaxHp} (expect +1)");
				}
				// ---- 第 2 项：恋爱军师 给 1 层心酸 ----
				int hpBefore2 = 0;
				await ConsoleCmd("card LOVE_COUNSELOR");
				await Wait(host, 1.0);
				CardModel? counselor = meS.PlayerCombatState?.Hand.Cards.LastOrDefault();
				if (counselor != null)
				{
					await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), counselor, null);
					await Wait(host, 1.5);
					Log($"nine: love counselor heartache={meS.Creature.GetPower<HeartachePower>()?.Amount ?? 0m} (expect 1)");
				}
				// ---- 第 1 项：暗恋是一个人的事情 —— 暗恋不再减伤，反而加伤 ----
				await ConsoleCmd("power SECRET_CRUSH_POWER 2 0");
				await ConsoleCmd("card ONE_SIDED_LOVE");
				await Wait(host, 1.0);
				CardModel? osl = meS.PlayerCombatState?.Hand.Cards.LastOrDefault();
				Creature? foeN = meS.Creature.CombatState?.HittableEnemies.FirstOrDefault();
				if (osl != null)
				{
					await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), osl, null);
					await Wait(host, 1.5);
				}
				if (foeN != null)
				{
					Log($"nine: one-sided love power={meS.Creature.GetPower<OneSidedLovePower>()?.Amount ?? 0m}");
					Probe("nine/crush2+osl deal", meS, foeN, meS.Creature, 10m);
					Probe("nine/crush2+osl take", meS, meS.Creature, foeN, 10m);
				}
				// ---- 第 4 项：欧洛巴斯之触换遗物要带上美妆层数 ----
				Roka.Relics.UnsentLetter? letter = meS.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				if (letter != null)
				{
					letter.CarriedMakeup = 8;
					letter.InTsukuyomi = false;
					MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobasN = (MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().ToMutable();
					RelicModel upgraded = orobasN.GetUpgradedStarterRelic(letter);
					Roka.Relics.NoLongerMailedLetter? strong = upgraded as Roka.Relics.NoLongerMailedLetter;
					Log($"nine: orobas -> {upgraded.Id.Entry} carriedMakeup={strong?.CarriedMakeup ?? -1} (expect 8)");
					// ---- 第 5 项：升级版遗物保留全部机制 ----
					MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(letter);
					MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(meS.Relics.OfType<Roka.Relics.NoLongerMailedLetter>().FirstOrDefault());
					Roka.Relics.NoLongerMailedLetter fresh = (Roka.Relics.NoLongerMailedLetter)ModelDb.Relic<Roka.Relics.NoLongerMailedLetter>().ToMutable();
					fresh.CarriedMakeup = 0;
					fresh.InTsukuyomi = false;
					await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(fresh, meS);
					await Wait(host, 1.0);
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 4.0);
					Player? p2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
					if (p2 != null && p2.Creature.CombatState != null)
					{
						Log($"nine: strong relic combat crush={p2.Creature.GetPower<SecretCrushPower>()?.Amount ?? 0m} (expect 3)");
						Log("nine: relief on enemies=" + string.Join(",", p2.Creature.CombatState.HittableEnemies.Select(c => c.Name + ":" + (c.GetPower<ReliefPower>()?.Amount ?? 0m))));
						Log($"nine: doll start={FoxDoll.Of(p2)?.MaxHp ?? -1} (expect 5)");
						// 消耗一张牌也要召唤（继承第 3 项）
						await ConsoleCmd("energy 9");
						await ConsoleCmd("card COSMETICS");
						await Wait(host, 1.0);
						CardModel? v2 = p2.PlayerCombatState?.Hand.Cards.LastOrDefault();
						if (v2 != null)
						{
							int before = FoxDoll.Of(p2)?.MaxHp ?? -1;
							await CardCmd.Exhaust(new BlockingPlayerChoiceContext(), v2);
							await Wait(host, 1.5);
							Log($"nine: strong relic doll after exhaust {before} -> {FoxDoll.Of(p2)?.MaxHp ?? -1} (expect +1)");
						}
						// 净化：给一个减益，敌方回合结束后应整条消失
						await ConsoleCmd("power WEAK_POWER 4 0");
						await ConsoleCmd("power STRENGTH_POWER -3 0");
						await Wait(host, 1.0);
						DumpPowers("nine strong before turn end", p2);
						PlayerCmd.EndTurn(p2, canBackOut: false);
						await Wait(host, 6.0);
						DumpPowers("nine strong after enemy turn", p2);
						Log($"nine: strong relic doll after enemy turn={FoxDoll.Of(p2)?.MaxHp ?? -1} (expect start+2)");
						// 打扮卡奖励：直接调 TryModifyRewards
						Roka.Relics.NoLongerMailedLetter? strongNow = p2.Relics.OfType<Roka.Relics.NoLongerMailedLetter>().FirstOrDefault();
						if (strongNow != null)
						{
							List<Reward> rewards = new List<Reward>();
							bool added = strongNow.TryModifyRewards(p2, rewards, p2.RunState.CurrentRoom);
							Log($"nine: strong relic reward added={added} count={rewards.Count} (expect True/1)");
						}
					}
				}
			}
			try
			{
				Directory.Delete(baseDir + "NINE");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SYNC8"))
		{
			await Wait(host, 1.0);
			Player? meS = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			MegaCrit.Sts2.Core.Runs.IRunState? rsS = meS?.RunState;
			if (meS != null && rsS != null)
			{
				// --- 先古卡 / 新遗物 acquisition ---
				await ConsoleCmd("relic ARCHAIC_TOOTH");
				await Wait(host, 1.5);
				Log($"sync: after tooth deck has SHRED={meS.Deck.Cards.Any(c => c is Shred)}");
				Log($"sync: transcendenceCards={MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth.TranscendenceCards.Count} containsShred={MegaCrit.Sts2.Core.Models.Relics.ArchaicTooth.TranscendenceCards.Contains(ModelDb.Card<Shred>())}");
				MegaCrit.Sts2.Core.Models.Relics.DustyTome tome = (MegaCrit.Sts2.Core.Models.Relics.DustyTome)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.DustyTome>().ToMutable();
				tome.SetupForPlayer(meS);
				Log($"sync: tome picked ancient card = {tome.AncientCard?.Entry ?? "NULL"}");
				await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(tome, meS);
				await Wait(host, 2.5);
				Log($"sync: after tome deck has ROKA_MEMORY={meS.Deck.Cards.Any(c => c is RokaMemory)}");
				MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas orobas = (MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas)ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().ToMutable();
				Log($"sync: orobas upgrade for UnsentLetter -> {orobas.GetUpgradedStarterRelic(ModelDb.Relic<Roka.Relics.UnsentLetter>()).Id.Entry}");
				// --- 决战 at player turn end ---
				if (meS.Creature.CombatState == null)
				{
					await ConsoleCmd("fight CULTISTS_NORMAL");
					await Wait(host, 3.0);
				}
				meS = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (meS?.Creature?.CombatState != null)
				{
					await ConsoleCmd("power FINAL_BATTLE_POWER 1 0");
					await Wait(host, 1.0);
					Log("sync: final battle before end turn relief=" + string.Join(",", meS.Creature.CombatState.Creatures.Select(c => c.Name + ":" + (c.GetPower<ReliefPower>()?.Amount ?? 0m))));
					PlayerCmd.EndTurn(meS, canBackOut: false);
					await Wait(host, 4.0);
					Log("sync: final battle after player turn end relief=" + string.Join(",", meS.Creature.CombatState.Creatures.Select(c => c.Name + ":" + (c.GetPower<ReliefPower>()?.Amount ?? 0m))));
					// --- 释然 order: damage first (with crush still active), then spend crush ---
					await ConsoleCmd("energy 9");
					await ConsoleCmd("power SECRET_CRUSH_POWER 2 0");
					await ConsoleCmd("card RELIEF");
					await Wait(host, 1.0);
					CardModel? reliefCard = meS.PlayerCombatState?.Hand.Cards.LastOrDefault();
					Creature? target = meS.Creature.CombatState.HittableEnemies.FirstOrDefault();
					if (reliefCard != null && target != null)
					{
						int hpBefore = target.CurrentHp;
						await MegaCrit.Sts2.Core.Commands.CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), reliefCard, target);
						await Wait(host, 2.0);
						Log($"sync: relief hit for {hpBefore - target.CurrentHp} (expect 11 = 10*1.1), crush now={meS.Creature.GetPower<SecretCrushPower>()?.Amount ?? 0m}");
					}
					// --- 失恋阵线联盟 purify sync ---
					await ConsoleCmd("power HEARTBREAK_ALLIANCE_POWER 1 0");
					await ConsoleCmd("power WEAK_POWER 4 0");
					await ConsoleCmd("power STRENGTH_POWER -3 0");
					await Wait(host, 1.5);
					DumpPowers("sync heartbreak before", meS);
					Roka.Powers.HeartbreakAlliancePower? hb = meS.Creature.GetPower<Roka.Powers.HeartbreakAlliancePower>();
					await FoxDoll.Summon(new BlockingPlayerChoiceContext(), meS, 1m, null);
					await Wait(host, 1.5);
					Log($"sync heartbreak state: dollAlive={FoxDoll.Alive(meS)} debuffs={meS.Creature.Powers.Count(p => p.Type == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff && p.Amount > 0m)} negStrDex={meS.Creature.Powers.Count(p => p.Amount < 0m)} power={hb != null}");
					if (hb != null)
					{
						await hb.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Player, Array.Empty<Creature>());
						await Wait(host, 1.5);
						DumpPowers("sync heartbreak after", meS);
					}
					// --- 打扫: an unaffordable card must still be played by the auto-play ---
					await ConsoleCmd("energy 0");
					await ConsoleCmd("card ACCEPT_THIS_PUNCH");
					await Wait(host, 1.0);
					CardModel? punch = meS.PlayerCombatState?.Hand.Cards.LastOrDefault();
					Creature? t2 = meS.Creature.CombatState.HittableEnemies.FirstOrDefault();
					if (punch != null && t2 != null)
					{
						int hp2 = t2.CurrentHp;
						await MegaCrit.Sts2.Core.Commands.CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), punch, t2);
						await Wait(host, 2.0);
						Log($"sync: autoplay 3c card with 0 energy dealt {hp2 - t2.CurrentHp} (proves the old CanPlay gate was the bug)");
					}
				}
				// --- ancient dialogues: all three scripts must be candidates, and picking is random ---
				ModelId rokaId = ModelDb.GetId(typeof(AyatsujiRoka));
				Random pickRng = new Random(20261124);
				foreach (MegaCrit.Sts2.Core.Models.AncientEventModel ancient in ModelDb.AllAncients)
				{
					List<MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue> set = ancient.DialogueSet.GetValidDialogues(rokaId, 0, 5, allowAnyCharacterDialogues: false).ToList();
					HashSet<string> distinct = new HashSet<string>();
					for (int i = 0; i < 40 && set.Count > 0; i++)
					{
						MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue pick = set[pickRng.Next(set.Count)];
						if (pick.Lines.Count > 0)
						{
							distinct.Add(pick.Lines[0].LineText.GetFormattedText());
						}
					}
					Log($"sync: {ancient.Id.Entry} valid={set.Count} distinctPicks={distinct.Count}");
				}
				try
				{
					MegaCrit.Sts2.Core.Models.Events.TheArchitect arch = ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>();
					System.Reflection.PropertyInfo? dsProp = typeof(MegaCrit.Sts2.Core.Models.Events.TheArchitect).GetProperty("DialogueSet", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
					MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet? ds = dsProp?.GetValue(arch) as MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet;
					List<MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue> aset = ds?.GetValidDialogues(rokaId, 0, 5, allowAnyCharacterDialogues: false).ToList() ?? new List<MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue>();
					HashSet<string> adistinct = new HashSet<string>();
					for (int i = 0; i < 40 && aset.Count > 0; i++)
					{
						MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue pick = aset[pickRng.Next(aset.Count)];
						if (pick.Lines.Count > 0)
						{
							adistinct.Add(pick.Lines[0].LineText.GetFormattedText());
						}
					}
					Log($"sync: THE_ARCHITECT valid={aset.Count} distinctPicks={adistinct.Count} endAttackers={(aset.Count > 0 ? aset[0].EndAttackers.ToString() : "n/a")}");
				}
				catch (Exception ex)
				{
					Log("sync: architect check failed: " + ex.Message);
				}
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SKIN"))
		{
			// Skin-priority probe: two monsters the CG manager keeps ON, one it keeps OFF.
			await Wait(host, 1.0);
			await ConsoleCmd("fight AXEBOTS_NORMAL");
			await Wait(host, 6.0);
			Shot(host, "95_skin_axebots");
			await ConsoleCmd("fight CULTISTS_NORMAL");
			await Wait(host, 6.0);
			Shot(host, "96_skin_cultists");
			await ConsoleCmd("fight SLIMES_NORMAL");
			await Wait(host, 6.0);
			Shot(host, "97_skin_slimes");
			await ConsoleCmd("fight SLIMED_BERSERKER_NORMAL");
			await Wait(host, 6.0);
			Shot(host, "98_skin_berserker");
			Log("skin: shots taken");
			try { Directory.Delete(baseDir + "RUN"); } catch (Exception) { }
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "PURIFY"))
		{
			// 未寄出的信: doll alive at enemy turn end -> one debuff is wiped entirely,
			// and a negative 力量/敏捷 counts as cleanable.
			await Wait(host, 1.0);
			Player? meP = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meP?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
			}
			meP = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meP?.Creature != null)
			{
				await ConsoleCmd("power WEAK_POWER 4 0");
				await ConsoleCmd("power VULNERABLE_POWER 3 0");
				await ConsoleCmd("power STRENGTH_POWER -3 0");
				await Wait(host, 1.5);
				Log($"purify: before ->"); DumpPowers("purify before", meP);
				Roka.Relics.UnsentLetter? letter = meP.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				if (letter != null)
				{
					await letter.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Enemy, Array.Empty<Creature>());
					await Wait(host, 1.5);
					DumpPowers("purify after", meP);
					// second pass: only a negative 力量 left -> it must count as cleanable
					await letter.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Enemy, Array.Empty<Creature>());
					await Wait(host, 1.5);
					DumpPowers("purify after 2", meP);
					// 追忆 takeover: 心酸/释然 are boons for the player now, so 净化 must leave them alone.
					await PowerCmd.Apply<Roka.Powers.RokaMemoryPower>(new BlockingPlayerChoiceContext(), meP.Creature, 1m, meP.Creature, null);
					await ConsoleCmd("power HEARTACHE_POWER 3 0");
					await ConsoleCmd("power RELIEF_POWER 2 0");
					await ConsoleCmd("power WEAK_POWER 4 0");
					await Wait(host, 1.5);
					DumpPowers("purify/memory before", meP);
					for (int pass = 1; pass <= 3; pass++)
					{
						await letter.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Enemy, Array.Empty<Creature>());
						await Wait(host, 1.0);
						DumpPowers($"purify/memory pass {pass}", meP);
					}
				}
				else
				{
					Log("purify: relic not found");
				}
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "PURIFY2"))
		{
			// Mod-config switch 「小狐狸玩偶默认的净化效果」: off -> the relic's default 净化 is skipped,
			// while 失恋阵线联盟 (HeartbreakAlliancePower) keeps purifying on the player turn end.
			await Wait(host, 1.0);
			Player? meP2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meP2?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
			}
			meP2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meP2?.Creature != null)
			{
				await FoxDoll.Summon(new BlockingPlayerChoiceContext(), meP2, 3m, null);
				await ConsoleCmd("power WEAK_POWER 4 0");
				await ConsoleCmd("power VULNERABLE_POWER 3 0");
				await ConsoleCmd("power STRENGTH_POWER -3 0");
				await Wait(host, 1.5);
				Roka.Relics.UnsentLetter? letter2 = meP2.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				int Debuffs() => meP2.Creature.Powers.Count(p => p.Type == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff && p.Amount > 0m)
					+ meP2.Creature.Powers.Count(p => (p is MegaCrit.Sts2.Core.Models.Powers.StrengthPower || p is MegaCrit.Sts2.Core.Models.Powers.DexterityPower) && p.Amount < 0m);
				Roka.Settings.FoxDollPurify = false;
				int before = Debuffs();
				if (letter2 != null)
				{
					await letter2.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Enemy, Array.Empty<Creature>());
					await Wait(host, 1.0);
				}
				Log($"purify2: switch off relic {before} -> {Debuffs()} (expect same)");
				await ConsoleCmd("power HEARTBREAK_ALLIANCE_POWER 1 0");
				await Wait(host, 1.5);
				Roka.Powers.HeartbreakAlliancePower? hb2 = meP2.Creature.GetPower<Roka.Powers.HeartbreakAlliancePower>();
				int before2 = Debuffs();
				if (hb2 != null && FoxDoll.Alive(meP2))
				{
					await hb2.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Player, Array.Empty<Creature>());
					await Wait(host, 1.0);
				}
				Log($"purify2: switch off alliance {before2} -> {Debuffs()} (expect -1)");
				Roka.Settings.FoxDollPurify = true;
				int before3 = Debuffs();
				if (letter2 != null)
				{
					await letter2.AfterSideTurnEnd(new BlockingPlayerChoiceContext(), CombatSide.Enemy, Array.Empty<Creature>());
					await Wait(host, 1.0);
				}
				Log($"purify2: switch on relic {before3} -> {Debuffs()} (expect -1)");
				Roka.Settings.FoxDollPurify = true;
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "LETTER"))
		{
			// 未寄出的信: 战斗开始时召唤1, 敌方回合开始时召唤1 (and nothing on later player turns).
			await Wait(host, 1.0);
			Player? meL = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meL?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
			}
			meL = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (meL?.Creature?.CombatState != null)
			{
				Log($"letter: combat start doll={FoxDoll.Hp(meL)} max={FoxDoll.Of(meL)?.MaxHp} crush={Fx.Crush(meL.Creature)}");
				PlayerCmd.EndTurn(meL, canBackOut: false);
				await Wait(host, 4.0);
				Log($"letter: after enemy turn doll={FoxDoll.Hp(meL)} max={FoxDoll.Of(meL)?.MaxHp} alive={FoxDoll.Alive(meL)}");
				await Wait(host, 6.0);
				Log($"letter: next player turn doll={FoxDoll.Hp(meL)} max={FoxDoll.Of(meL)?.MaxHp} (max must not grow again)");
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "HOARD"))
		{
			// 狐，屯粮: the retain choice has to survive until the hand flush, so it must come from phase one.
			await Wait(host, 1.0);
			Player? me9 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me9?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
			}
			me9 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me9?.Creature?.CombatState != null)
			{
				await ConsoleCmd("power FOX_HOARDING_POWER 2 0");
				await Wait(host, 1.0);
				int handBefore = me9.PlayerCombatState?.Hand.Cards.Count ?? -1;
				Log($"hoard: doll alive={FoxDoll.Alive(me9)} hand before={handBefore}");
				PlayerCmd.EndTurn(me9, canBackOut: false);
				await Wait(host, 3.5);
				Shot(host, "63_hoard");
				int handAfter = me9.PlayerCombatState?.Hand.Cards.Count ?? -1;
				Log($"hoard: hand after end turn={handAfter} (a selection screen should be waiting)");
			}
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SEARCH2"))
		{
			// Real-play check: with the doll dead, 翻找 draws nothing (by design), so the card looks broken.
			await ConsoleCmd("fight CULTISTS_NORMAL");
			await Wait(host, 5.0);
			Player? sd = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (sd?.Creature?.CombatState != null)
			{
				Log($"search2: doll at start alive={FoxDoll.Alive(sd)} hp={FoxDoll.Hp(sd)}");
				await ConsoleCmd("card SEARCH");
				await Wait(host, 1.0);
				Creature? doll = FoxDoll.Of(sd);
				if (doll != null)
				{
					await MegaCrit.Sts2.Core.Commands.CreatureCmd.Kill(doll);
					await Wait(host, 2.0);
				}
				Log($"search2: after killing doll alive={FoxDoll.Alive(sd)}");
				int before = sd.PlayerCombatState?.Hand.Cards.Count ?? -1;
				MegaCrit.Sts2.Core.Models.CardModel? card = sd.PlayerCombatState?.Hand.Cards.FirstOrDefault(c => c.Id.Entry == "SEARCH");
				if (card != null)
				{
					Log($"search2: with doll dead CanPlay={card.CanPlay()} (expect False, so the card cannot be wasted)");
					await MegaCrit.Sts2.Core.Commands.CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, null);
					await Wait(host, 2.0);
				}
				int after = sd.PlayerCombatState?.Hand.Cards.Count ?? -1;
				Log($"search2: with doll dead hand {before} -> {after} (0 delta = the card silently does nothing)");
			}
			Shot(host, "66_search_doll_dead");
			Log("search2: done");
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "SEARCHTEST"))
		{
			// 翻找 is once per turn; the "once" key must not leak into the next combat.
			async Task PlaySearch(string tag)
			{
				Player? me2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (me2?.Creature?.CombatState == null)
				{
					Log($"search: {tag} no combat");
					return;
				}
				int handBefore = me2.PlayerCombatState?.Hand.Cards.Count ?? -1;
				await ConsoleCmd("card SEARCH");
				await Wait(host, 1.0);
				MegaCrit.Sts2.Core.Models.CardModel? card = me2.PlayerCombatState?.Hand.Cards.FirstOrDefault(c => c.Id.Entry == "SEARCH");
				if (card == null)
				{
					Log($"search: {tag} card not in hand");
					return;
				}
				await TaskHelper.RunSafely(MegaCrit.Sts2.Core.Commands.CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, null));
				await Wait(host, 2.0);
				int handAfter = me2.PlayerCombatState?.Hand.Cards.Count ?? -1;
				Log($"search: {tag} turn={me2.PlayerCombatState?.TurnNumber} hand {handBefore} -> {handAfter}");
			}
			await ConsoleCmd("fight CULTISTS_NORMAL");
			await Wait(host, 5.0);
			await PlaySearch("combat A #1");
			await ConsoleCmd("card SEARCH");
			await Wait(host, 1.0);
			await PlaySearch("combat A #2 (expect blocked)");
			Player? turn2 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (turn2 != null)
			{
				MegaCrit.Sts2.Core.Commands.PlayerCmd.EndTurn(turn2, canBackOut: false);
			}
			await Wait(host, 8.0);
			await ConsoleCmd("card SEARCH");
			await Wait(host, 1.0);
			await PlaySearch("combat A turn 2 #1 (expect draw)");
			await ConsoleCmd("fight CULTISTS_NORMAL");
			await Wait(host, 5.0);
			await PlaySearch("combat B #1 (expect draw)");
			Shot(host, "65_search");
			Log("search: done");
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "MSAVE"))
		{
			// Makeup 8 in combat, end the combat so it commits, then write the run save.
			RunFlags.Makeup = 0;
			await Wait(host, 1.0);
			Player? msp = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (msp?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
				msp = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			}
			if (msp?.Creature?.CombatState != null)
			{
				await ConsoleCmd("power MAKEUP_POWER 8 0");
				await Wait(host, 1.0);
				Log($"msave: makeup before kill={Fx.Makeup(msp.Creature)}");
				await ConsoleCmd("kill all");
				await Wait(host, 6.0);
				Roka.Relics.UnsentLetter? letter = msp.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
				Log($"msave: after combat RunFlags={RunFlags.Makeup} relicCarried={letter?.CarriedMakeup}");
				try
				{
					if (File.Exists(baseDir + "MSAVE2"))
					{
						// Quit straight away, the way a player closing the window at the reward screen does.
						await MegaCrit.Sts2.Core.Saves.SaveManager.Instance.SaveRun(null);
						await Wait(host, 3.0);
						Log("msave2: saved without room transition");
					}
					else
					{
						// Entering the next room is what makes the game write current_run.save.
						await MegaCrit.Sts2.Core.Runs.RunManager.Instance.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.Monster);
						await Wait(host, 6.0);
						Log($"msave: entered next room, ShouldSave={MegaCrit.Sts2.Core.Runs.RunManager.Instance.ShouldSave}");
						await Wait(host, 3.0);
						try
						{
							string path = System.IO.Path.Combine(Godot.OS.GetUserDataDir(), MegaCrit.Sts2.Core.Saves.Managers.RunSaveManager.GetRunSavePath(1, "current_run.save", null));
							if (System.IO.File.Exists(path))
							{
								string text = System.IO.File.ReadAllText(path);
								int idx = text.IndexOf("CarriedMakeup", StringComparison.Ordinal);
								Log($"msave: disk {System.IO.File.GetLastWriteTime(path):HH:mm:ss} size={text.Length} carried={(idx < 0 ? "absent" : text.Substring(idx, System.Math.Min(70, text.Length - idx)).Replace('\n', ' '))}");
							}
							else
							{
								Log("msave: no save file at " + path);
							}
						}
						catch (Exception ex)
						{
							Log("msave: disk read failed " + ex.GetType().Name + ": " + ex.Message);
						}
					}
				}
				catch (Exception ex)
				{
					Log("msave: room switch failed " + ex.GetType().Name + ": " + ex.Message);
				}
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "MLOAD"))
		{
			await ContinueSavedRun(host);
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "MAKEUP"))
		{
			// 美妆 carry-over + save-scum guard: the run-scoped mirror must only move at combat end.
			RunFlags.Makeup = 0;
			await Wait(host, 1.0);
			Player? me8 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me8?.Creature?.CombatState == null)
			{
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 3.0);
				me8 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
			}
			if (me8?.Creature?.CombatState != null)
			{
				await ConsoleCmd("power MAKEUP_POWER 5 0");
				await Wait(host, 1.0);
				Log($"makeup: in combat={Fx.Makeup(me8.Creature)} RunFlags={RunFlags.Makeup} (expect 5 / 0)");
				await PlayOne("COSMETICS");
				Log($"makeup: after playing 化妆品 in combat={Fx.Makeup(me8.Creature)} RunFlags={RunFlags.Makeup} (expect 8 / still 0, so a quit+reload cannot keep the inflation)");
				await ConsoleCmd("kill all");
				await Wait(host, 6.0);
				Log($"makeup: after combat RunFlags={RunFlags.Makeup} (expect 8)");
				await Wait(host, 2.0);
				await ConsoleCmd("fight CULTISTS_NORMAL");
				await Wait(host, 4.0);
				Player? me9 = CombatManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (me9?.Creature?.CombatState != null)
				{
					Log($"makeup: next combat carried={Fx.Makeup(me9.Creature)} RunFlags={RunFlags.Makeup} (expect 8)");
					Roka.Relics.UnsentLetter? letter = me9.Relics.OfType<Roka.Relics.UnsentLetter>().FirstOrDefault();
					if (letter != null)
					{
						MegaCrit.Sts2.Core.Saves.Runs.SavedProperties? sp = MegaCrit.Sts2.Core.Saves.Runs.SavedProperties.From(letter);
						Log($"makeup: relic prop CarriedMakeup={letter.CarriedMakeup} InTsukuyomi={letter.InTsukuyomi} savedInts={sp?.ints?.Count ?? 0} savedBools={sp?.bools?.Count ?? 0}");
					}
				}
			}
			Shot(host, "63_makeup");
			Log("makeup: done");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "REST"))
		{
			await RunManager.Instance.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.RestSite);
			await Wait(host, 8.0);
			Shot(host, "62_rest");
			Log("rest: shot taken");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "REWARD2"))
		{
			// Visual check of the reward screen: elite kill while holding PrayerWheel.
			await ConsoleCmd("relic PRAYER_WHEEL");
			await Wait(host, 1.0);
			await ConsoleCmd("fight BYRDONIS_ELITE");
			await Wait(host, 9.0);
			await ProbeRewards("elite/prayer-held");
			await ConsoleCmd("kill all");
			await Wait(host, 8.0);
			Shot(host, "60_rewards_elite");
			Log("reward2: elite shot done");
			// Same thing in a plain monster room, to count how many card groups appear.
			await ConsoleCmd("room Monster");
			await Wait(host, 9.0);
			await ConsoleCmd("kill all");
			await Wait(host, 8.0);
			Shot(host, "61_rewards_monster");
			await ProbeRewards("monster/prayer-held");
			Log("reward2: done");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		if (File.Exists(baseDir + "REWARD"))
		{
			// Reward-set audit: what each room type actually offers, with and without PrayerWheel.
			string[] scenarios = new string[] { "fight BYRDONIS_ELITE", "kill all" };
			foreach (string scenario in scenarios)
			{
				await ConsoleCmd(scenario);
				await Wait(host, 3.0);
			}
			await Wait(host, 3.0);
			await ProbeRewards("elite/plain");
			await ConsoleCmd("relic PRAYER_WHEEL");
			await Wait(host, 1.0);
			await ProbeRewards("elite/after-prayer-wheel-grant");
			foreach (string line in new string[] { "fight TWIG_SLIME_S", "kill all" })
			{
				await ConsoleCmd(line);
				await Wait(host, 3.0);
			}
			await Wait(host, 3.0);
			await ProbeRewards("monster/prayer-wheel");
			Log("reward audit done");
			try
			{
				Directory.Delete(baseDir + "RUN");
			}
			catch (Exception)
			{
			}
			await Wait(host, 1.0);
			host.GetTree().Quit();
			return;
		}
		await ProbeRewards("default");
		DumpAllyLayout();
		DumpTips();
		DumpTextNodes(host);
		// A spread across rarities, effect types and the doll, so one screenshot covers most of the set.
		await ConsoleCmd("energy 9");
		await ConsoleCmd("card SECRET_CRUSH");
		await ConsoleCmd("card RELIEF");
		await ConsoleCmd("card CRITICAL_HIT");
		await ConsoleCmd("card WORRY");
		await ConsoleCmd("card DEAR_LILY");
		await ConsoleCmd("card FOX_CHARGE");
		await ConsoleCmd("card BLUSH");
		await ConsoleCmd("card FOUNDATION");
		await Wait(host, 2.0);
		Shot(host, "04_hand");
		await HoverShot(host, "08_hover");
		PlayTest(host);
		await ConsoleCmd("power SECRET_CRUSH_POWER 3 0");
		await ConsoleCmd("power RELIEF_POWER 2 1");
		await Wait(host, 3.0);
		Shot(host, "05_powers");
		await Wait(host, 3.0);
		Shot(host, "06_combat_end");

		// Reproduce the reported freeze: the Byrd elite, loaded with 心酸, then killed outright.
		Log("byrd: entering encounter");
		await ConsoleCmd("fight BYRDONIS_ELITE");
		await Wait(host, 8.0);
		Shot(host, "09_byrd");
		Log("byrd: applying heartache");
		await ConsoleCmd("power HEARTACHE_POWER 5 0");
		await ConsoleCmd("power HEARTACHE_POWER 5 1");
		await ConsoleCmd("power HEARTACHE_POWER 5 2");
		await ConsoleCmd("power RELIEF_POWER 3 0");
		await ConsoleCmd("power SECRET_CRUSH_POWER 4 0");
		await Wait(host, 3.0);
		Shot(host, "10_byrd_powered");
		Log("byrd: killing all");
		await ConsoleCmd("kill all");
		Log("byrd: killed, waiting");
		await Wait(host, 6.0);
		Shot(host, "11_byrd_dead");
		Log("byrd: survived the kill");

		// 暗恋 / 释然 numeric check against the real damage pipeline.
		Log("probe: re-entering encounter");
		await ConsoleCmd("fight BYRDONIS_ELITE");
		await Wait(host, 8.0);
		Player? me = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
		Creature? enemy = me?.Creature.CombatState?.Enemies.FirstOrDefault();
		if (me != null && enemy != null)
		{
			Creature mine = me.Creature;
			Probe("deal/base", me, enemy, mine, 10m);
			await ConsoleCmd("power SECRET_CRUSH_POWER 5 0");
			Probe("deal/crush5", me, enemy, mine, 10m);
			await ConsoleCmd("power RELIEF_POWER 3 2");
			Probe("deal/crush5+relief3", me, enemy, mine, 10m);
			Probe("take/base+crush5", me, mine, enemy, 10m);
			await ConsoleCmd("power RELIEF_POWER 3 0");
			Probe("take/crush5+relief3", me, mine, enemy, 10m);
			DumpPowers("probe: powers", me);
		}
		Shot(host, "18_probe");
		Log("probe: done");

		// 共同隐蔽: the doll must stop absorbing hits for this turn (and through the enemy turn).
		Log("hide: playing 共同隐蔽");
		await ConsoleCmd("power HIDING_TOGETHER_POWER 1 0");
		await Wait(host, 3.0);
		if (me != null)
		{
			Log($"hide: player hp={me.Creature.CurrentHp} doll hp={FoxDoll.Hp(me)}");
			DumpPowers("hide: after play", me);
			Log("hide: hitting the player for 5 with every absorber available");
			await ConsoleCmd("damage 5 0");
			await Wait(host, 2.0);
			Log($"hide: after damage player hp={me.Creature.CurrentHp} doll hp={FoxDoll.Hp(me)}");
			PlayerCmd.EndTurn(me, canBackOut: false);
			await Wait(host, 7.0);
			Log($"hide: after enemy turn player hp={me.Creature.CurrentHp} doll hp={FoxDoll.Hp(me)}");
			DumpPowers("hide: after enemy turn", me);
		}
		Shot(host, "19_hide");
		Log("hide: done");

		// Hook audit: powers that only react to other powers changing.
		Log("audit: re-entering encounter");
		await ConsoleCmd("fight BYRDONIS_ELITE");
		await Wait(host, 8.0);
		me = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
		enemy = me?.Creature.CombatState?.Enemies.FirstOrDefault();
		if (me != null && enemy != null)
		{
			Log($"audit: enemy hp={enemy.CurrentHp} player block={me.Creature.Block} hand={me.PlayerCombatState?.Hand.Cards.Count}");

			await ConsoleCmd("power GROWING_PAINS_POWER 5 0");
			await Wait(host, 1.0);
			Log($"audit: 生长痛 armed, enemy hp={enemy.CurrentHp}");
			await ConsoleCmd("power RELIEF_POWER 1 2");
			await Wait(host, 2.0);
			Log($"audit: 生长痛 after enemy gained 释然 -> enemy hp={enemy.CurrentHp} (expect -5)");

			await ConsoleCmd("power HEART_SURGE_POWER 4 0");
			await Wait(host, 1.0);
			decimal blockBefore = me.Creature.Block;
			await ConsoleCmd("power SECRET_CRUSH_POWER -1 0");
			await Wait(host, 2.0);
			Log($"audit: 心潮澎湃 block {blockBefore} -> {me.Creature.Block} (expect +4)");

			int handBefore = me.PlayerCombatState?.Hand.Cards.Count ?? -1;
			await ConsoleCmd("power HEARTBEAT_POWER 1 0");
			await Wait(host, 1.0);
			await ConsoleCmd("power SECRET_CRUSH_POWER 1 0");
			await Wait(host, 2.0);
			int handAfter = me.PlayerCombatState?.Hand.Cards.Count ?? -1;
			Log($"audit: 心动 hand {handBefore} -> {handAfter} (expect +1)");

			await ConsoleCmd("power FINAL_BATTLE_POWER 1 0");
			await Wait(host, 1.0);
			Log($"audit: 决战 armed, player relief={Fx.Relief(me.Creature)} enemy relief={Fx.Relief(enemy)}");
			PlayerCmd.EndTurn(me, canBackOut: false);
			await Wait(host, 8.0);
			Log($"audit: 决战 after turn start, player relief={Fx.Relief(me.Creature)} enemy relief={Fx.Relief(enemy)} (expect both +1)");
		}
		Shot(host, "20_audit");
		Log("audit: done");

		// Audit #2: turn-start / turn-end powers, in one combat.
		Log("audit2: keywords blush=" + string.Join(",", ModelDb.Card<Blush>().CanonicalKeywords)
			+ " palpitation=" + string.Join(",", ModelDb.Card<Palpitation>().CanonicalKeywords));
		Log("audit2: re-entering encounter");
		await ConsoleCmd("fight BYRDONIS_ELITE");
		await Wait(host, 8.0);
		me = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
		enemy = me?.Creature.CombatState?.Enemies.FirstOrDefault();
		if (me != null && enemy != null)
		{
			foreach (string power in new[] { "CHARM_POWER 1 0", "MAKEUP_POWER 3 0", "TOUCH_UP_POWER 1 0", "MENDING_POWER 3 0", "FOX_BITE_POWER 1 0", "FOX_PROTECT_POWER 1 0", "UNBOXING_POWER 1 0", "LOSER_FORM_POWER 2 0" })
			{
				await ConsoleCmd("power " + power);
			}
			await Wait(host, 2.0);
			Log($"audit2: before -> hand={me.PlayerCombatState?.Hand.Cards.Count} makeup={Fx.Makeup(me.Creature)} crush={Fx.Crush(me.Creature)} relief={Fx.Relief(me.Creature)} block={me.Creature.Block} dollMax={FoxDoll.Of(me)?.MaxHp} enemyHp={enemy.CurrentHp}");
			PlayerCmd.EndTurn(me, canBackOut: false);
			await Wait(host, 12.0);
			Log($"audit2: after turn -> hand={me.PlayerCombatState?.Hand.Cards.Count} makeup={Fx.Makeup(me.Creature)} crush={Fx.Crush(me.Creature)} relief={Fx.Relief(me.Creature)} block={me.Creature.Block} dollMax={FoxDoll.Of(me)?.MaxHp} enemyHp={enemy.CurrentHp}");
			foreach (Creature other in me.Creature.CombatState!.Enemies)
			{
				Log($"audit2: enemy {other.Name} hp={other.CurrentHp} relief={Fx.Relief(other)}");
			}
		}
		Shot(host, "21_audit2");

		// Smoke test: let every injected card resolve on its own.
		Log("audit2: play test");
		PlayTest(host);
		await Wait(host, 6.0);
		Shot(host, "22_playtest");
		Log("audit2: done");

		// Audit 3: upgrade-granted keywords (OnUpgrade -> AddKeyword) must actually apply.
		Player? me3 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
		foreach (string entry in new[] { "CLEAN_UP", "UNBOXING", "FOX_BITE" })
		{
			await AuditUpgradeKeyword(entry, me3);
		}
		Log("audit3: done");

		// Audit 4: 生长痛 fires once per application (not per layer); 不曾开始的初恋 grants heartache.
		try
		{
			Player? me4 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			Creature? mob = me4?.Creature.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive);
			if (me4 == null || mob == null)
			{
				Log("audit4: no combat");
			}
			else
			{
				await ConsoleCmd("power GROWING_PAINS_POWER 5 0");
				await Task.Delay(300);
				Log($"audit4: mob hp={mob.CurrentHp} heartache={mob.GetPowerAmount<HeartachePower>()} relief={mob.GetPowerAmount<ReliefPower>()}");
				await ConsoleCmd("power HEARTACHE_POWER 3 2");
				await Task.Delay(600);
				Log($"audit4: after +3 heartache (1 event, expect -5) hp={mob.CurrentHp} heartache={mob.GetPowerAmount<HeartachePower>()}");
				await ConsoleCmd("power HEARTACHE_POWER 1 2");
				await Task.Delay(600);
				Log($"audit4: after +1 heartache (1 event, expect -5) hp={mob.CurrentHp} heartache={mob.GetPowerAmount<HeartachePower>()}");
				await ConsoleCmd("power RELIEF_POWER 4 2");
				await Task.Delay(600);
				Log($"audit4: after +4 relief (1 event, expect -5) hp={mob.CurrentHp} relief={mob.GetPowerAmount<ReliefPower>()}");
				await ConsoleCmd("power UNSTARTED_FIRST_LOVE_POWER 1 0");
				await Task.Delay(300);
				int hBefore = mob.GetPowerAmount<HeartachePower>();
				int rBefore = mob.GetPowerAmount<ReliefPower>();
				Log($"audit4: first-love before turn start heartache={hBefore} relief={rBefore}");
				PlayerCmd.EndTurn(me4, canBackOut: false);
				await Wait(host, 12.0);
				Log($"audit4: first-love after turn start heartache={mob.GetPowerAmount<HeartachePower>()} relief={mob.GetPowerAmount<ReliefPower>()} (expect +1/+1)");
				Shot(host, "23_audit4");
			}
		}
		catch (Exception ex)
		{
			Log("audit4: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit4: done");

		// Audit 5: the 1.3.0 batch (情绪调配 / 整理情绪 / 不也挺好的吗？ / 社恐公主 / 请接受我这一拳 / 梅雨季).
		try
		{
			Log("audit5: re-entering encounter");
			await ConsoleCmd("fight BYRDONIS_ELITE");
			await Wait(host, 8.0);
			Player? me5 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			Creature? mob5 = me5?.Creature.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive);
			if (me5 == null || mob5 == null)
			{
				Log("audit5: no combat");
			}
			else
			{
				PlayerCombatState pcs = me5.PlayerCombatState!;

				// Empty the hand first, then show the new batch together for the delivery screenshot.
				PlayTest(host);
				await Wait(host, 6.0);
				foreach (string entry in new[] { "EMOTION_MIX", "TIDY_EMOTIONS", "RAINY_SEASON", "ISNT_THAT_FINE", "SOCIAL_PRINCESS", "ACCEPT_THIS_PUNCH" })
				{
					await ConsoleCmd("card " + entry);
				}
				await Wait(host, 2.0);
				Shot(host, "26_newcards");
				Log("audit5: new card hand = " + string.Join(",", pcs.Hand.Cards.Select(c => c.Id.Entry)));

				int hp = mob5.CurrentHp;
				int discard = pcs.DiscardPile.Cards.Count;
				await PlayOne("EMOTION_MIX");
				string status = string.Join(",", pcs.DiscardPile.Cards.Select(c => c.Id.Entry));
				Log($"audit5: 情绪调配 hp {hp} -> {mob5.CurrentHp} (expect -15ish), discard {discard} -> {pcs.DiscardPile.Cards.Count} pile=[{status}]");

				await ConsoleCmd("card BLUSH");
				await ConsoleCmd("card PALPITATION");
				await Task.Delay(500);
				int blockBefore = me5.Creature.Block;
				int statusInHand = pcs.Hand.Cards.Count(c => c.Type == CardType.Status || c.Type == CardType.Curse);
				await PlayOne("TIDY_EMOTIONS");
				int statusLeft = pcs.Hand.Cards.Count(c => c.Type == CardType.Status || c.Type == CardType.Curse);
				Log($"audit5: 整理情绪 statuses {statusInHand} -> {statusLeft}, block {blockBefore} -> {me5.Creature.Block} (expect +5 per card)");

				await PlayOne("ISNT_THAT_FINE");
				Log($"audit5: 不也挺好的吗 artifact={me5.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ArtifactPower>()} (expect 1)");

				int block2 = me5.Creature.Block;
				await PlayOne("SOCIAL_PRINCESS");
				int handStatus = pcs.Hand.Cards.Count(c => c.Type == CardType.Status);
				Log($"audit5: 社恐公主 block {block2} -> {me5.Creature.Block} (expect +15), status cards in hand={handStatus} (expect 2)");

				hp = mob5.CurrentHp;
				await PlayOne("ACCEPT_THIS_PUNCH");
				Log($"audit5: 请接受我这一拳 hp {hp} -> {mob5.CurrentHp} (expect -50ish)");
			}
			Shot(host, "24_audit5");
		}
		catch (Exception ex)
		{
			Log("audit5: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit5: done");

		// Audit 6: 梅雨季 doubles every 心酸 settle.
		try
		{
			await ConsoleCmd("fight BYRDONIS_ELITE");
			await Wait(host, 8.0);
			Player? me6 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			Creature? mob6 = me6?.Creature.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive);
			if (me6 == null || mob6 == null)
			{
				Log("audit6: no combat");
			}
			else
			{
				// Control: does playing a Power card through AutoPlay work at all? (孤立问题来源)
				Log("audit6: control, playing a known power card");
				await PlayOne("BEAUTY_BLOGGER");
				Log($"audit6: control beauty-blogger={me6.Creature.GetPowerAmount<BeautyBloggerPower>()} (expect 1)");

				Log("audit6: playing 梅雨季");
				await PlayOne("RAINY_SEASON");
				Log($"audit6: rainy={me6.Creature.GetPowerAmount<RainySeasonPower>()} (expect 1)");
				if (me6.Creature.GetPowerAmount<RainySeasonPower>() == 0)
				{
					Log("audit6: falling back to the console for the power");
					await ConsoleCmd("power RAINY_SEASON_POWER 1 0");
					await Task.Delay(400);
					Log($"audit6: rainy after console={me6.Creature.GetPowerAmount<RainySeasonPower>()}");
				}
				await ConsoleCmd("power HEARTACHE_POWER 6 2");
				await Task.Delay(600);
				int hp6 = mob6.CurrentHp;
				Log($"audit6: before end turn hp={hp6} heartache={Fx.Heartache(mob6)}");
				PlayerCmd.EndTurn(me6, canBackOut: false);
				await Wait(host, 6.0);
				Log($"audit6: after 心酸 settle hp={mob6.CurrentHp} (expect -{6 * 2})");
			}
			Shot(host, "25_audit6");
		}
		catch (Exception ex)
		{
			Log("audit6: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit6: done");

		Log("audit7: 美妆 rework");
		try
		{
			await ConsoleCmd("fight BYRDONIS_ELITE");
			await Wait(host, 8.0);
			Player? me7 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me7 == null || me7.Creature.CombatState == null)
			{
				Log("audit7: no combat");
			}
			else
			{
				// 打扮: a played outfit card must leave the deck.
				int deckBefore = me7.Deck.Cards.Count;
				await PlayOne("COSMETICS");
				await Task.Delay(1200);
				Log($"audit7: deck {deckBefore} -> {me7.Deck.Cards.Count} after playing 化妆品 (expect -1)");

				await ConsoleCmd("power MAKEUP_POWER 25 0");
				await Task.Delay(600);
				Log($"audit7: makeup in combat={Fx.Makeup(me7.Creature)} RunFlags.Makeup={RunFlags.Makeup} (expect 25 + whatever was carried)");

				// 10/20 tiers fire at the start of the *next* combat.
				await Wait(host, 2.0);
				await ConsoleCmd("fight BYRDONIS_ELITE");
				await Wait(host, 9.0);
				Player? me7b = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
				if (me7b?.Creature.CombatState != null)
				{
					ICombatState combat = me7b.Creature.CombatState;
					int relief = combat.HittableEnemies.Select(e => Fx.Relief(e)).DefaultIfEmpty(0).Max();
					Log($"audit7: tier25 makeup={Fx.Makeup(me7b.Creature)} str={me7b.Creature.GetPowerAmount<StrengthPower>()} dex={me7b.Creature.GetPowerAmount<DexterityPower>()} enemyRelief={relief} (expect makeup>=25, str=1, dex=1, relief=0)");

					// Now push past 50 and re-enter: 月读形态 kicks in and empties the stacks.
					await ConsoleCmd("power MAKEUP_POWER 30 0");
					await Task.Delay(600);
					Log($"audit7: makeup pushed to {Fx.Makeup(me7b.Creature)} (RunFlags {RunFlags.Makeup})");
					await Wait(host, 2.0);
					await ConsoleCmd("fight BYRDONIS_ELITE");
					await Wait(host, 10.0);
					Player? me7c = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
					if (me7c?.Creature.CombatState != null)
					{
						int hand = me7c.PlayerCombatState?.Hand.Cards.Count ?? -1;
						Log($"audit7: tsukuyomi={RunFlags.Tsukuyomi} makeup={Fx.Makeup(me7c.Creature)} power={me7c.Creature.GetPowerAmount<TsukuyomiPower>()} hand={hand}");
						Log($"audit7: hand cards = {string.Join(",", (me7c.PlayerCombatState?.Hand.Cards ?? new List<CardModel>()).Select(c => c.Id.Entry))}");
						Log($"audit7: violent+ in hand = {(me7c.PlayerCombatState?.Hand.Cards.Any(c => c.Id.Entry == "VIOLENT_AESTHETICS" && c.IsUpgraded) ?? false)}");
						Log($"audit7: violent+ in deck = {me7c.Deck.Cards.Any(c => c.Id.Entry == "VIOLENT_AESTHETICS" && c.IsUpgraded)} deckCount={me7c.Deck.Cards.Count}");

						// 月读: exhausting a card hands back 美妆.
						await PlayOne("ISNT_THAT_FINE");
						await Task.Delay(1500);
						Log($"audit7: makeup after exhausting a card={Fx.Makeup(me7c.Creature)} (expect >=1)");

						// 月读: one extra card drawn at the start of the turn.
						int before = me7c.PlayerCombatState?.Hand.Cards.Count ?? 0;
						PlayerCmd.EndTurn(me7c, canBackOut: false);
						await Wait(host, 7.0);
						int after = me7c.PlayerCombatState?.Hand.Cards.Count ?? 0;
						Log($"audit7: hand {before} -> {after} across the turn boundary (expect +1 extra draw)");
					}
					Shot(host, "27_audit7");
				}
			}
		}
		catch (Exception ex)
		{
			Log("audit7: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit7: done");

		Log("audit8: 打扮 / 抽牌 / 奖励");
		try
		{
			Player? me8 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			if (me8 == null)
			{
				Log("audit8: no player");
			}
			else
			{
				// A real deck card: the combat clone gets DeckVersion set, which is what 打扮 removes.
				CardModel extra = me8.RunState.CreateCard(ModelDb.Card<Cosmetics>(), me8);
				await CardPileCmd.Add(extra, PileType.Deck);
				Log($"audit8: deck now {me8.Deck.Cards.Count} (化妆包 inserted)");
				await ConsoleCmd("fight BYRDONIS_ELITE");
				await Wait(host, 8.0);
				BlockingPlayerChoiceContext ctx8 = new BlockingPlayerChoiceContext();
				await CardPileCmd.Draw(ctx8, 30m, me8);
				await Task.Delay(1500);
				List<CardModel> hand8 = (me8.PlayerCombatState?.Hand.Cards ?? new List<CardModel>()).ToList();
				Log($"audit8: hand after drawing everything = {hand8.Count}: {string.Join(",", hand8.Select(c => c.Id.Entry))}");
				Creature? mob8 = me8.Creature.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive);
				foreach (CardModel card in hand8)
				{
					if (card is OutfitCard)
					{
						Log($"audit8: playing outfit card {card.Id.Entry} from a deck copy");
						TaskHelper.RunSafely(CardCmd.AutoPlay(ctx8, card, mob8));
					}
				}
				await Wait(host, 8.0);
				Log($"audit8: deck after playing 化妆品 = {me8.Deck.Cards.Count} (expect one less)");
				{
					PlayerCombatState? pcs8 = me8.PlayerCombatState;
					string discard8 = pcs8 == null ? "?" : string.Join(",", pcs8.DiscardPile.Cards.Select(c => c.Id.Entry));
					string exhaust8 = pcs8 == null ? "?" : string.Join(",", pcs8.ExhaustPile.Cards.Select(c => c.Id.Entry));
					string handNow8 = pcs8 == null ? "?" : string.Join(",", pcs8.Hand.Cards.Select(c => c.Id.Entry));
					Log($"audit8: discard=[{discard8}]");
					Log($"audit8: exhaust=[{exhaust8}]");
					Log($"audit8: hand=[{handNow8}]");
					// Reshuffle test: if the played copy had gone to the discard pile this draw would hand it back.
					await CardPileCmd.Draw(ctx8, 30m, me8);
					await Task.Delay(1500);
					List<CardModel> again8 = (me8.PlayerCombatState?.Hand.Cards ?? new List<CardModel>()).ToList();
					Log($"audit8: second full draw = {again8.Count}: {string.Join(",", again8.Select(c => c.Id.Entry))}");
				}

				// 月读 draw bonus, measured against the same fight with the flag switched off.
				Log($"audit8: hand size with 月读 on = {me8.PlayerCombatState?.Hand.Cards.Count ?? -1}");
				RunFlags.Tsukuyomi = false;
				await ConsoleCmd("fight BYRDONIS_ELITE");
				await Wait(host, 8.0);
				Player? me8b = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
				Log($"audit8: hand size with 月读 off = {me8b?.PlayerCombatState?.Hand.Cards.Count ?? -1} (expect 5 vs 6)");
				RunFlags.Tsukuyomi = true;

				// Reward hook: what the card rewards would contain (same code path the reward screen uses).
				for (int i = 0; i < 3; i++)
				{
					List<CardCreationResult> opts = MegaCrit.Sts2.Core.Factories.CardFactory
						.CreateForReward(me8, 3, MegaCrit.Sts2.Core.Runs.CardCreationOptions
							.ForRoom(me8, RoomType.Monster)
							.WithFlags(CardCreationFlags.IsFromCombat | CardCreationFlags.IsCardReward))
						.ToList();
					Log($"audit9: reward roll {i} = {string.Join(",", opts.Select(o => o.Card.Id.Entry))} hasOutfit={opts.Any(o => o.Card is OutfitCard)} hasViolent={opts.Any(o => o.Card.Id.Entry == "VIOLENT_AESTHETICS")}");
				}

				// Reward hook: a won combat should offer a 打扮 card.
				await ConsoleCmd("kill all");
				await Wait(host, 7.0);
				Shot(host, "28_audit8_rewards");
			}
		}
		catch (Exception ex)
		{
			Log("audit8: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit8: done");

		Log("audit10: 新卡 + 美术");
		try
		{
			await ConsoleCmd("fight BYRDONIS_ELITE");
			await Wait(host, 9.0);
			Player? me10 = RunManager.Instance.DebugOnlyGetState()?.Players.FirstOrDefault();
			ICombatState? st10 = me10?.Creature.CombatState;
			if (me10 == null || st10 == null)
			{
				Log("audit10: no combat");
			}
			else
			{
				BlockingPlayerChoiceContext ctx10 = new BlockingPlayerChoiceContext();
				string Hps10() => string.Join(",", st10.Enemies.Select(e => $"{e.CurrentHp}/{e.MaxHp}"));

				await ConsoleCmd("power MAKEUP_POWER 6 0");
				Log($"audit10: makeup={Fx.Makeup(me10.Creature)} crush={Fx.Crush(me10.Creature)} enemies {Hps10()}");

				await ConsoleCmd("card FINAL_ROKA_FANTASY");
				await Task.Delay(700);
				CardModel? fff = me10.PlayerCombatState?.Hand.Cards.FirstOrDefault(c => c.Id.Entry == "FINAL_ROKA_FANTASY");
				if (fff == null)
				{
					Log("audit10: 最芦幻想 not in hand");
				}
				else
				{
					TaskHelper.RunSafely(CardCmd.AutoPlay(ctx10, fff, st10.Enemies.FirstOrDefault(e => e.IsAlive)));
					await Wait(host, 4.0);
					Log($"audit10: after 最芦幻想 enemies {Hps10()} crush={Fx.Crush(me10.Creature)} (expect -12x4 each, crush 0)");
				}

				await ConsoleCmd("card HEARTBREAK_ALLIANCE");
				await Task.Delay(700);
				CardModel? hba = me10.PlayerCombatState?.Hand.Cards.FirstOrDefault(c => c.Id.Entry == "HEARTBREAK_ALLIANCE");
				if (hba == null)
				{
					Log("audit10: 失恋阵线联盟 not in hand");
				}
				else
				{
					TaskHelper.RunSafely(CardCmd.AutoPlay(ctx10, hba, null));
					await Wait(host, 4.0);
					Creature? doll10 = FoxDoll.Of(me10);
					Log($"audit10: doll alive={doll10?.IsAlive} hp={doll10?.CurrentHp}/{doll10?.MaxHp} power={me10.Creature.GetPowerAmount<HeartbreakAlliancePower>()} (expect 10/10, power 10)");
					string before = Hps10();
					await ConsoleCmd("damage 5 1");
					await Wait(host, 4.0);
					Log($"audit10: doll hit 5 -> enemies {before} => {Hps10()} (expect -5 each)");
				}

				// 回合结束：随机降 1 层减益
				await ConsoleCmd("power RELIEF_POWER 2 0");
				await ConsoleCmd("power MAKEUP_POWER 3 0");
				await Task.Delay(600);
				Log($"audit10: before end turn relief={Fx.Relief(me10.Creature)} makeup={Fx.Makeup(me10.Creature)}");
				PlayerCmd.EndTurn(me10, canBackOut: false);
				await Wait(host, 8.0);
				Log($"audit10: after end turn relief={Fx.Relief(me10.Creature)} makeup={Fx.Makeup(me10.Creature)} (expect one debuff -1)");
				Shot(host, "29_audit10");
			}
		}
		catch (Exception ex)
		{
			Log("audit10: threw " + ex.GetType().Name + ": " + ex.Message);
		}
		Log("audit10: done");

		Log("done");
		try
		{
			Directory.Delete(baseDir + "RUN");
		}
		catch (Exception)
		{
		}
		await Wait(host, 1.0);
		host.GetTree().Quit();
	}

	/// <summary>Prints what 芦花's dialogue set looks like for one ancient.</summary>
	private static void LogAncientDialogue(string entry, MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet set)
	{
		if (!set.CharacterDialogues.TryGetValue("AYATSUJI_ROKA", out IReadOnlyList<MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue>? list) || list.Count == 0)
		{
			Log($"ancient: {entry} MISSING");
			return;
		}
		MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueLine line = list[0].Lines[0];
		string text = line.LineText?.GetFormattedText() ?? "(null)";
		string next = list[0].Lines[0].NextButtonText?.GetFormattedText() ?? "(none)";
		Log($"ancient: {entry} dialogues={list.Count} lines={list[0].Lines.Count} speaker={line.Speaker} next={next} first={text}");
		ModelId rokaId = ModelDb.Character<AyatsujiRoka>().Id;
		string visits = string.Empty;
		foreach (int visit in new[] { 0, 1, 2, 3, 5 })
		{
			int found = set.GetValidDialogues(rokaId, visit, visit, allowAnyCharacterDialogues: true).Count();
			visits += $" v{visit}={found}";
		}
		Log($"ancient: {entry} resolve{visits}");
		for (int d = 0; d < list.Count; d++)
		{
			MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue dlg = list[d];
			for (int i = 0; i < dlg.Lines.Count; i++)
			{
				MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueLine row = dlg.Lines[i];
				string body = row.LineText?.GetFormattedText() ?? "(null)";
				string nav = row.NextButtonText?.GetFormattedText() ?? "-";
				Log($"ancient: {entry} d{d} visit={dlg.VisitIndex} i{i} {row.Speaker} nav={nav} | {body}");
			}
		}
	}
}
#endif
