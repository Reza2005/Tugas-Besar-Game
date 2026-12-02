using Godot;

// A floor switch used by SwitchPuzzle. Stepping on it presses it; it stays down until the
// puzzle resets it. Drawn in code (a stone plate with a colored gem); [Tool] shows it in the editor.
[Tool]
public partial class FloorSwitch : Area2D
{
	private Color gem = new(0.9f, 0.25f, 0.2f);

	// The name used in the puzzle's solution, e.g. "red".
	[Export] public string switch_id { get; set; } = "";

	[Export]
	public Color gem_color
	{
		get => gem;
		set { gem = value; QueueRedraw(); }
	}

	public bool is_pressed { get; private set; }

	public event System.Action<FloorSwitch> Stepped;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;

		BodyEntered += body =>
		{
			if (body.GetNodeOrNull<PlayerCombat>("CombatController") != null)
				Stepped?.Invoke(this);
		};
	}

	public void set_pressed(bool pressed)
	{
		is_pressed = pressed;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var plate = new Rect2(-6f, -6f, 12f, 12f);
		DrawRect(plate, is_pressed ? new Color(0.24f, 0.22f, 0.21f) : new Color(0.44f, 0.42f, 0.40f));
		if (!is_pressed)
			DrawRect(new Rect2(-6f, -6f, 12f, 1f), new Color(0.58f, 0.56f, 0.53f));
		DrawRect(plate, new Color(0.14f, 0.13f, 0.12f), false, 1f);

		// The gem is dim while up and lights up when pressed.
		DrawRect(new Rect2(-3f, -3f, 6f, 6f), is_pressed ? gem.Lightened(0.25f) : gem.Darkened(0.45f));
	}
}
