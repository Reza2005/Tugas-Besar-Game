using Godot;

// A key lying on the ground. Walking over it picks it up: it sets flag_name (which a locked
// Door can ask for with required_flag) and shows pickup_text. The flag is kept through doors
// and saved at the campfire. Drawn in code (there is no key sprite); [Tool] shows it in the editor.
[Tool]
public partial class KeyPickup : Area2D
{
	[Export] public string flag_name { get; set; } = "cave_key";
	[Export(PropertyHint.MultilineText)] public string pickup_text { get; set; } = "You found a key.";

	private bool taken;
	private double bob_time;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;

		// Already picked up (this visit or in the loaded file).
		if (flag_name != "" && SaveGame.HasFlag(flag_name))
		{
			QueueFree();
			return;
		}

		BodyEntered += on_body_entered;
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint() || taken)
			return;

		// Bobs up and down a little so it catches the eye.
		bob_time += delta;
		QueueRedraw();
	}

	private void on_body_entered(Node2D body)
	{
		if (taken || body.GetNodeOrNull<PlayerCombat>("CombatController") == null)
			return;

		taken = true;
		if (flag_name != "")
			SaveGame.SetFlag(flag_name);

		AudioManager.Instance?.PlaySfx("power_up");
		QueueRedraw();

		var box = new MessageBox();
		AddChild(box);
		box.Closed += QueueFree;
		box.ShowText(pickup_text);
	}

	public override void _Draw()
	{
		if (taken)
			return;

		var y = Engine.IsEditorHint() ? 0f : Mathf.Round(Mathf.Sin((float)bob_time * 4f) * 1.5f);
		var iron = new Color(0.78f, 0.74f, 0.62f);
		var dark = new Color(0.28f, 0.24f, 0.18f);
		var shine = new Color(1f, 0.97f, 0.85f);

		// The ring (bow): a small square loop on the left.
		DrawRect(new Rect2(-7f, y - 3f, 6f, 6f), dark);
		DrawRect(new Rect2(-6f, y - 2f, 4f, 4f), iron);
		DrawRect(new Rect2(-5f, y - 1f, 2f, 2f), dark);

		// The shaft and the teeth (bit) on the right.
		DrawRect(new Rect2(-1f, y - 1f, 8f, 2f), iron);
		DrawRect(new Rect2(4f, y + 1f, 1f, 2f), iron);
		DrawRect(new Rect2(6f, y + 1f, 1f, 3f), iron);
		DrawRect(new Rect2(-6f, y - 2f, 1f, 1f), shine);
	}
}
