using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace Roka;

/// <summary>
/// 卡牌总览（暂停 → 百科大全 → 卡牌总览）在玩芦花时会卡死。
///
/// 原因：<c>NCardLibrary.OnSubmenuOpened</c> 里用 <c>_cardPoolFilters[当前角色]</c> 找要预选的牌池按钮，
/// 而那张字典是在 <c>NCardLibrary._Ready</c> 里只登记了 6 个原版角色的（Ironclad/Silent/Defect/
/// Necrobinder/Regent/Fool），芦花不在其中 → <c>KeyNotFoundException</c> 抛在打开子菜单的调用链中间，
/// 画面就停在原地。这里在 <c>_Ready</c> 之后补一个属于芦花的牌池按钮：复制「其他」按钮，
/// 只显示芦花自己的卡。
/// </summary>
internal static class PatchCardLibrary
{
	private static readonly FieldInfo PoolFiltersField =
		typeof(NCardLibrary).GetField("_poolFilters", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo CharFiltersField =
		typeof(NCardLibrary).GetField("_cardPoolFilters", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo MiscFilterField =
		typeof(NCardLibrary).GetField("_miscPoolFilter", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly MethodInfo UpdatePoolFilterMethod =
		typeof(NCardLibrary).GetMethod("UpdateCardPoolFilter", BindingFlags.Instance | BindingFlags.NonPublic);

	[HarmonyPatch(typeof(NCardLibrary), "_Ready")]
	internal static class Ready
	{
		private static void Postfix(NCardLibrary __instance)
		{
			try
			{
				Register(__instance);
			}
			catch (Exception ex)
			{
				Godot.GD.PushWarning("[Roka] card library filter failed: " + ex.Message);
			}
		}
	}

	private static void Register(NCardLibrary library)
	{
		if (PoolFiltersField?.GetValue(library) is not Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters)
		{
			return;
		}
		if (CharFiltersField?.GetValue(library) is not Dictionary<CharacterModel, NCardPoolFilter> charFilters)
		{
			return;
		}
		if (MiscFilterField?.GetValue(library) is not NCardPoolFilter misc)
		{
			return;
		}
		CharacterModel ours;
		try
		{
			ours = ModelDb.Character<AyatsujiRoka>();
		}
		catch (Exception)
		{
			return;
		}
		if (charFilters.ContainsKey(ours))
		{
			return;
		}

		NCardPoolFilter? filter = TryClone(misc, library);
		if (filter == null)
		{
			// Fallback: at least stop OnSubmenuOpened from throwing. Cards stay reachable through the
			// normal pools / the search box.
			charFilters[ours] = misc;
			return;
		}

		filter.Loc = new LocString("characters", "AYATSUJI_ROKA.title");
		filter.IsSelected = false;
		charFilters[ours] = filter;
		poolFilters[filter] = card => card.Pool is RokaCardPool;

		if (UpdatePoolFilterMethod != null)
		{
			filter.Connect(NCardPoolFilter.SignalName.Toggled, Callable.From<NCardPoolFilter>(toggled =>
				UpdatePoolFilterMethod.Invoke(library, new object[] { toggled })));
		}
	}

	/// <summary>Copies the「其他」button so the panel only gets one extra entry with the same look.</summary>
	private static NCardPoolFilter? TryClone(NCardPoolFilter misc, NCardLibrary library)
	{
		Node? parent = misc.GetParent();
		if (parent == null)
		{
			return null;
		}
		if (misc.Duplicate() is not NCardPoolFilter clone)
		{
			return null;
		}
		clone.Name = "RokaPool";
		clone.Visible = true;
		parent.AddChild(clone);
		return clone;
	}
}
