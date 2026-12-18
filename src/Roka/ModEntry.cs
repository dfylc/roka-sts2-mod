using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace Roka;

[ModInitializer("Init")]
public static class RokaMod
{
	public static void Init()
	{
		try
		{
			Godot.GD.Print("[Roka] initializing AyatsujiRoka");
			Art.Init();
			try
			{
				RokaConfigBootstrap.Register();
			}
			catch (Exception configEx)
			{
				Godot.GD.PrintErr("[Roka] config page failed: " + configEx);
			}
			var harmony = new Harmony("roka.ayatsujiroka");
			// Patch class by class: one bad patch used to abort PatchAll and take the entire mod down with it.
			int applied = 0;
			int failed = 0;
			foreach (Type type in typeof(RokaMod).Assembly.GetTypes())
			{
				if (type.GetCustomAttributes(typeof(HarmonyPatch), true).Length == 0)
				{
					continue;
				}
				try
				{
					harmony.CreateClassProcessor(type).Patch();
					applied++;
				}
				catch (Exception patchEx)
				{
					failed++;
					Godot.GD.PrintErr("[Roka] patch failed: " + type.FullName + " -> " + patchEx.Message);
				}
			}
			Godot.GD.Print("[Roka] patches applied: " + applied + ", failed: " + failed);
			foreach (var m in harmony.GetPatchedMethods())
			{
				string name = m.DeclaringType?.Name + "." + m.Name;
				if (name.Contains("NGame") || name.Contains("Ready") || name.Contains("AddChild"))
				{
					Godot.GD.Print("[Roka] patched: " + name);
				}
			}
#if ROKA_DEV_DRIVE
			if (Drive.Requested())
			{
				Godot.GD.Print("[Roka] dev autopilot requested");
			}
#endif
		}
		catch (Exception ex)
		{
			Godot.GD.PrintErr("[Roka] init failed: " + ex);
			throw;
		}
	}
}
