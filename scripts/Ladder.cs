using Godot;

// A wooden ladder drawn in code (there is no ladder sprite yet). [Tool] makes it show in the editor too.
// It runs from (0, 0) at the top to (0, length) at the bottom and is 14 px wide.
//   fade_top:    the top disappears into darkness, like a ladder going far up.
//   fade_bottom + hole_behind: a ladder going down into a dark hole, like a trapdoor.
[Tool]
public partial class Ladder : Node2D
{
	private float length_px = 64f;
	private bool fade_top_on = true;
	private bool fade_bottom_on;
	private bool hole_on;

	[Export]
	public float length
	{
		get => length_px;
		set { length_px = Mathf.Max(8f, value); QueueRedraw(); }
	}

	[Export]
	public bool fade_top
	{
		get => fade_top_on;
		set { fade_top_on = value; QueueRedraw(); }
	}

	[Export]
	public bool fade_bottom
	{
		get => fade_bottom_on;
		set { fade_bottom_on = value; QueueRedraw(); }
	}

	[Export]
	public bool hole_behind
	{
		get => hole_on;
		set { hole_on = value; QueueRedraw(); }
	}

	private static readonly Color Wood = new(0.58f, 0.40f, 0.22f);
	private static readonly Color WoodDark = new(0.34f, 0.22f, 0.11f);
	private static readonly Color WoodLight = new(0.74f, 0.54f, 0.31f);
	private static readonly Color Hole = new(0.04f, 0.03f, 0.03f);

	public override void _Draw()
	{
		if (hole_on)
		{
			DrawRect(new Rect2(-9f, 0f, 18f, length_px), Hole);
			DrawRect(new Rect2(-9f, 0f, 18f, length_px), WoodDark, false, 1f);
		}

		// Rungs every 6 px, with a light top edge.
		for (var y = 3f; y < length_px - 1f; y += 6f)
		{
			DrawRect(new Rect2(-5f, y, 10f, 2f), Wood);
			DrawRect(new Rect2(-5f, y, 10f, 1f), WoodLight);
		}

		// The two rails: light on the left side, dark on the right.
		foreach (var x in new[] { -7f, 5f })
		{
			DrawRect(new Rect2(x, 0f, 2f, length_px), Wood);
			DrawRect(new Rect2(x, 0f, 1f, length_px), WoodLight);
			DrawRect(new Rect2(x + 2f, 0f, 1f, length_px), WoodDark);
		}

		var fade = Mathf.Min(length_px * 0.6f, 48f);
		if (fade_top_on)
			draw_fade(0f, fade, true);
		if (fade_bottom_on)
			draw_fade(length_px - fade, fade, false);
	}

	// Thin black strips that get more see-through towards the middle of the ladder.
	private void draw_fade(float from_y, float height, bool dark_at_start)
	{
		const int strips = 12;
		var strip = height / strips;
		for (var i = 0; i < strips; i++)
		{
			var darkness = (i + 0.5f) / strips;
			if (dark_at_start)
				darkness = 1f - darkness;
			DrawRect(new Rect2(-9f, from_y + i * strip, 18f, strip + 0.5f), new Color(0f, 0f, 0f, darkness));
		}
	}
}
