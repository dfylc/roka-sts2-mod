using System;
using System.IO;
using Godot;

namespace Roka;

/// <summary>
/// Player-facing preferences that live outside a run, so they survive quitting the game.
///
/// Two switches: whether entering 月读形态 hands out 「想吃掉我的主播少女」, and whether the fox doll's
/// default 净化 (the one the 未寄出的信 relic grants at the end of the enemy turn) is active.
/// Both are exposed on the BaseLib Mod Config page and remembered in <c>user://roka_settings.json</c>.
/// </summary>
public static class Settings
{
	private const string FilePath = "user://roka_settings.json";

	private static bool _loaded;

	private static bool _grantStreamer = true;

	private static bool _foxDollPurify = true;

	/// <summary>月读形态是否发放「想吃掉我的主播少女」。</summary>
	public static bool GrantStreamer
	{
		get
		{
			EnsureLoaded();
			return _grantStreamer;
		}
		set
		{
			EnsureLoaded();
			if (_grantStreamer == value)
			{
				return;
			}
			_grantStreamer = value;
			Save();
		}
	}

	/// <summary>
	/// 小狐狸玩偶默认的净化效果（遗物在敌方回合结束时随机净化一项减益）。
	/// 只影响遗物这条「默认」路径；「失恋阵线联盟」能力自己结算的净化不受此开关影响。
	/// </summary>
	public static bool FoxDollPurify
	{
		get
		{
			EnsureLoaded();
			return _foxDollPurify;
		}
		set
		{
			EnsureLoaded();
			if (_foxDollPurify == value)
			{
				return;
			}
			_foxDollPurify = value;
			Save();
		}
	}

	private static void EnsureLoaded()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			if (!Godot.FileAccess.FileExists(FilePath))
			{
				return;
			}
			using Godot.FileAccess file = Godot.FileAccess.Open(FilePath, Godot.FileAccess.ModeFlags.Read);
			if (file == null)
			{
				return;
			}
			Godot.Collections.Dictionary parsed = Json.ParseString(file.GetAsText()).AsGodotDictionary();
			if (parsed != null && parsed.ContainsKey("grantStreamer"))
			{
				_grantStreamer = parsed["grantStreamer"].AsBool();
			}
			if (parsed != null && parsed.ContainsKey("foxDollPurify"))
			{
				_foxDollPurify = parsed["foxDollPurify"].AsBool();
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[Roka] could not read settings: " + ex.Message);
		}
	}

	private static void Save()
	{
		try
		{
			Godot.Collections.Dictionary payload = new Godot.Collections.Dictionary
			{
				{ "grantStreamer", _grantStreamer },
				{ "foxDollPurify", _foxDollPurify }
			};
			using Godot.FileAccess file = Godot.FileAccess.Open(FilePath, Godot.FileAccess.ModeFlags.Write);
			file?.StoreString(Json.Stringify(payload, "  "));
		}
		catch (Exception ex)
		{
			GD.PushWarning("[Roka] could not write settings: " + ex.Message);
		}
	}
}
