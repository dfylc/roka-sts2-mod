using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Roka;

/// <summary>
/// Loads the mod's own PNGs at runtime, straight from bytes on disk. Nothing here depends on Godot's
/// import pipeline (.import/.ctex), so the art works no matter how the pack was produced.
/// </summary>
public static class Art
{
	private static readonly Dictionary<string, Texture2D?> Cache = new();
	private static string? _root;

	private static string Root
	{
		get
		{
			if (_root != null)
			{
				return _root;
			}
			string asm = typeof(Art).Assembly.Location;
			string? dir = string.IsNullOrEmpty(asm) ? null : Path.GetDirectoryName(asm);
			_root = dir ?? ".";
			return _root;
		}
	}

	public static void Init()
	{
		Cache.Clear();
		Godot.GD.Print("[Roka] art dir: " + Root);
	}

	/// <summary>Loads art/&lt;name&gt;.png from the mod folder, cached. Null when unavailable.</summary>
	public static Texture2D? Get(string name)
	{
		if (Cache.TryGetValue(name, out Texture2D? cached))
		{
			return cached;
		}
		Texture2D? tex = Load(name);
		Cache[name] = tex;
		return tex;
	}

	private static Texture2D? Load(string name)
	{
		Image? image = null;

		string path = Path.Combine(Root, "art", name + ".png");
		try
		{
			if (File.Exists(path))
			{
				image = new Image();
				Error err = image.LoadPngFromBuffer(File.ReadAllBytes(path));
				if (err != Error.Ok)
				{
					Godot.GD.PrintErr("[Roka] png decode failed (" + err + "): " + path);
					image = null;
				}
			}
		}
		catch (Exception ex)
		{
			Godot.GD.PrintErr("[Roka] art read failed: " + path + " :: " + ex.Message);
			image = null;
		}

		if (image == null)
		{
			// Fallback: the same file may live inside the pck (raw bytes, never imported).
			try
			{
				string resPath = "res://roka/art/" + name + ".png";
				byte[]? bytes = Godot.FileAccess.GetFileAsBytes(resPath);
				if (bytes != null && bytes.Length > 0)
				{
					image = new Image();
					image.LoadPngFromBuffer(bytes);
				}
			}
			catch (Exception ex)
			{
				Godot.GD.PrintErr("[Roka] pck art read failed: " + name + " :: " + ex.Message);
			}
		}

		if (image == null || image.IsEmpty())
		{
			Godot.GD.PrintErr("[Roka] missing art: " + name);
			return null;
		}
		Godot.GD.Print("[Roka] loaded art " + name + " " + image.GetWidth() + "x" + image.GetHeight());
		return ImageTexture.CreateFromImage(image);
	}

	/// <summary>A fully transparent texture, used where the design asks for blank art.</summary>
	public static Texture2D Blank()
	{
		return Get("blank") ?? ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));
	}
}
