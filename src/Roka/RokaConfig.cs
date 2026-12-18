using BaseLib.Config;

namespace Roka;

/// <summary>
/// Settings page for the mod, shown under 模组配置 by BaseLib's Mod Config screen.
/// The toggle used to live on the character-select screen; it moved here so the choice is
/// in one place for every character.
/// </summary>
public sealed class RokaModConfig : SimpleModConfig
{
	[ConfigSection("选项")]
	public static bool 进入月读形态时发放想吃掉我的主播少女
	{
		get => Settings.GrantStreamer;
		set => Settings.GrantStreamer = value;
	}

	[ConfigSection("选项")]
	public static bool 小狐狸玩偶默认的净化效果
	{
		get => Settings.FoxDollPurify;
		set => Settings.FoxDollPurify = value;
	}
}

internal static class RokaConfigBootstrap
{
	public static void Register()
	{
		RokaModConfig config = new RokaModConfig();
		config.Load();
		ModConfigRegistry.Register("roka", config);
		Godot.GD.Print("[Roka] settings page registered (BaseLib Mod Config)");
	}
}
