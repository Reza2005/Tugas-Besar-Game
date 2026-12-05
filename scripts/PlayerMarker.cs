using System.Collections.Generic;
using Godot;

// A small arrow above the knight's head that shows only while the knight is hidden behind
// something drawn in front of it (tree tops and other tiles on a TileMapLayer that draws
// after the player). Added to the player by WorldController, so no scene needs to change.
public partial class PlayerMarker : Node2D
{
	// Points on the knight (relative to the feet) that are checked. Hidden = most of them covered.
	private static readonly Vector2[] CheckPoints = { new(0f, -4f), new(0f, -10f), new(0f, -16f) };
	private const int PointsToBeHidden = 2;

	// Where the arrow floats, above the head.
	private const float HeadHeight = -27f;

	// Checked a few times a second, not every frame.
	private const double CheckSeconds = 0.1;

	// Tile pictures, read once per texture to look at their pixels.
	private static readonly Dictionary<Texture2D, Image> images = new();

	private Node2D player;
	private CanvasItem player_sprite;
	private readonly List<TileMapLayer> front_layers = new();
	private bool hidden_behind;
	private double check_timer;
	private double time;

	public override void _Ready()
	{
		player = GetParent<Node2D>();
		player_sprite = player.GetNodeOrNull<CanvasItem>("AnimatedSprite2D") ?? player;
		// Drawn above everything in the map, or it would be hidden too.
		ZIndex = 100;
		ZAsRelative = false;
		Modulate = new Color(1f, 1f, 1f, 0f);

		// Wait until the whole map is in the tree before looking for its layers.
		Callable.From(find_front_layers).CallDeferred();
	}

	// The layers drawn after the knight: a higher z index, or the same one and later in the tree.
	private void find_front_layers()
	{
		front_layers.Clear();
		var map = GetTree().CurrentScene;
		if (map == null)
			return;

		var player_z = effective_z(player_sprite);
		foreach (var node in map.FindChildren("*", "TileMapLayer", true, false))
		{
			if (node is not TileMapLayer layer || layer.TileSet == null)
				continue;

			var layer_z = effective_z(layer);
			if (layer_z > player_z || (layer_z == player_z && layer.IsGreaterThan(player_sprite)))
				front_layers.Add(layer);
		}
	}

	private static int effective_z(CanvasItem item)
	{
		var z = 0;
		Node node = item;
		while (node is CanvasItem canvas_item)
		{
			var node_z = canvas_item is Node2D node_2d ? node_2d.ZIndex : 0;
			z += node_z;
			if (canvas_item is Node2D relative && !relative.ZAsRelative)
				break;
			node = node.GetParent();
		}
		return z;
	}

	public override void _Process(double delta)
	{
		time += delta;
		check_timer -= delta;
		if (check_timer <= 0)
		{
			check_timer = CheckSeconds;
			hidden_behind = is_hidden();
		}

		var alpha = Mathf.MoveToward(Modulate.A, hidden_behind ? 1f : 0f, (float)delta * 6f);
		Modulate = new Color(1f, 1f, 1f, alpha);
		Visible = alpha > 0f;
		Position = new Vector2(0f, HeadHeight + Mathf.Round(Mathf.Sin((float)time * 4f) * 1.5f));
	}

	private bool is_hidden()
	{
		if (front_layers.Count == 0)
			return false;

		var covered = 0;
		foreach (var point in CheckPoints)
		{
			var global_point = player.GlobalPosition + point;
			foreach (var layer in front_layers)
			{
				if (GodotObject.IsInstanceValid(layer) && layer.Visible && layer_covers(layer, global_point))
				{
					covered++;
					break;
				}
			}
		}
		return covered >= PointsToBeHidden;
	}

	// True if a tile on this layer has a solid pixel drawn at this point. Big tiles can stick out
	// of their own cell, so the cells around the point are checked too.
	private static bool layer_covers(TileMapLayer layer, Vector2 global_point)
	{
		var local = layer.ToLocal(global_point);
		var center_cell = layer.LocalToMap(local);
		for (var dy = -2; dy <= 2; dy++)
		{
			for (var dx = -2; dx <= 2; dx++)
			{
				var cell = center_cell + new Vector2I(dx, dy);
				var source_id = layer.GetCellSourceId(cell);
				if (source_id < 0 || layer.TileSet.GetSource(source_id) is not TileSetAtlasSource atlas || atlas.Texture == null)
					continue;

				var region = atlas.GetTileTextureRegion(layer.GetCellAtlasCoords(cell));
				var origin = layer.GetCellTileData(cell)?.TextureOrigin ?? Vector2I.Zero;
				// A tile is drawn centered on its cell, moved back by its texture origin.
				var pixel = (Vector2I)(local - layer.MapToLocal(cell) + (Vector2)region.Size / 2f + origin).Floor();
				if (pixel.X < 0 || pixel.Y < 0 || pixel.X >= region.Size.X || pixel.Y >= region.Size.Y)
					continue;

				var image = image_of(atlas.Texture);
				if (image != null && image.GetPixel(region.Position.X + pixel.X, region.Position.Y + pixel.Y).A > 0.5f)
					return true;
			}
		}
		return false;
	}

	private static Image image_of(Texture2D texture)
	{
		if (images.TryGetValue(texture, out var image))
			return image;

		image = texture.GetImage();
		if (image != null && image.IsCompressed())
			image.Decompress();
		images[texture] = image;
		return image;
	}

	// A small white arrow pointing down at the knight, with a dark outline.
	public override void _Draw()
	{
		DrawColoredPolygon(new[] { new Vector2(-4.5f, -4f), new Vector2(4.5f, -4f), new Vector2(0f, 2.5f) }, new Color(0.1f, 0.07f, 0.03f));
		DrawColoredPolygon(new[] { new Vector2(-3f, -3f), new Vector2(3f, -3f), new Vector2(0f, 1f) }, new Color(1f, 1f, 1f));
	}
}
