using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Roka;

/// <summary>
/// Puts a runtime-loaded PNG onto a creature's body sprite.
///
/// Both the combat body and the 月读形态 body go through here so the scale/offset maths only lives in one
/// place: the PNGs are cropped tight to the figure with the feet on the bottom edge, so scaling by the
/// target height and lifting the sprite by half its scaled height puts the feet on the ground.
/// </summary>
internal static class BodyArt
{
	public const string NormalArt = "body";

	public const string TsukuyomiArt = "body_tsukuyomi";

	/// <summary>绽放形态 - the second evolution's body.</summary>
	public const string BlossomArt = "body_blossom";

	/// <summary>The full-body chibi the author drew for the character select preview.</summary>
	public const string SelectArt = "select_body";

	/// <summary>Applies the right body texture for the current run state to a visuals node.</summary>
	public static void Apply(NCreatureVisuals? visuals, float targetHeight = 260f, bool selectPreview = false, Creature? creature = null)
	{
		if (visuals == null)
		{
			return;
		}
		Sprite2D? body = visuals.GetNodeOrNull<Sprite2D>("%Visuals");
		Texture2D? texture = (selectPreview ? Art.Get(SelectArt) : null) ?? Art.Get(ArtFor(creature));
		if (body == null || texture == null)
		{
			return;
		}
		body.Texture = texture;
		float height = texture.GetHeight();
		float scale = height > 0f ? targetHeight / height : 1f;
		body.Scale = new Vector2(scale, scale);
		body.Position = new Vector2(0f, -height * scale / 2f);
	}

	/// <summary>Re-skins a creature that is already standing in a combat scene.</summary>
	public static void Refresh(Creature creature)
	{
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
		Apply(node?.Visuals, 260f, selectPreview: false, creature);
	}

	/// <summary>
	/// The body a given creature should wear. With two 芦花 in one co-op game the run-wide flags are ambiguous,
	/// so whenever the creature is known its own powers decide; the flags are only the fallback.
	/// </summary>
	public static string ArtFor(Creature? creature)
	{
		if (creature == null)
		{
			return CurrentArt;
		}
		if (creature.HasPower<Powers.BlossomPower>())
		{
			return BlossomArt;
		}
		if (creature.HasPower<Powers.TsukuyomiPower>())
		{
			return TsukuyomiArt;
		}
		return NormalArt;
	}

	/// <summary>Which body PNG the run is currently using.</summary>
	public static string CurrentArt => RunFlags.Blossom ? BlossomArt : (RunFlags.Tsukuyomi ? TsukuyomiArt : NormalArt);
}
