using Godot;

// A stone tablet set in the floor with words carved into it. Stand on it and press E
// (the "interact" action) to read it page by page; walking away closes it. The text shows
// in a MessageBox at the bottom of the screen; an empty line in "text" starts a new page.
// Drawn in code; [Tool] shows it in the editor.
[Tool]
public partial class Sign : Area2D
{
	[Export(PropertyHint.MultilineText)] public string text { get; set; } = "";

	private PlayerCombat player_in_range;
	protected Label prompt;
	protected MessageBox box;

	// The typing blip of the text box. A sign has the plain tick; NPCs override this.
	protected virtual TalkVoice talk_voice => TalkVoice.Plain;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;

		prompt = GetNodeOrNull<Label>("Prompt");
		if (prompt != null)
			prompt.Visible = false;

		box = new MessageBox { voice = talk_voice };
		AddChild(box);
		box.Closed += on_closed;

		BodyEntered += on_body_entered;
		BodyExited += on_body_exited;
	}

	private void on_body_entered(Node2D body)
	{
		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null)
			return;

		player_in_range = player;
		if (prompt != null)
			prompt.Visible = true;
	}

	private void on_body_exited(Node2D body)
	{
		// Only the knight walking off closes the box. Any other body leaving (e.g. the old man's
		// chest fading away while he talks in front of it) must not, even when the knight is
		// already out of range (both would be null).
		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null || player != player_in_range)
			return;

		player_in_range = null;
		if (prompt != null)
			prompt.Visible = false;
		box.HideBox();
	}

	// While the box is open, the box itself handles E (next page / close).
	public override void _UnhandledInput(InputEvent @event)
	{
		if (Engine.IsEditorHint() || player_in_range == null || box.IsOpen || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		talk(player_in_range);
	}

	// Pressing E next to it. A sign shows its text; an NPC can play a scene instead.
	protected virtual void talk(PlayerCombat player)
	{
		box.ShowText(text_for(player));
		on_read();
	}

	// What to show. A sign always shows its text; an NPC can say something else later on.
	protected virtual string text_for(PlayerCombat player) => text;

	// Called when the player starts reading. A sign does nothing more; an NPC can override it.
	protected virtual void on_read() { }

	// Called when the text closes (last page read, or the player walked off).
	protected virtual void on_closed() { }

	public override void _Draw()
	{
		// A small stone slab with carved lines.
		var slab = new Rect2(-7f, -5f, 14f, 10f);
		var carving = new Color(0.27f, 0.26f, 0.25f);
		DrawRect(slab, new Color(0.52f, 0.50f, 0.47f));
		DrawRect(new Rect2(-7f, -5f, 14f, 1f), new Color(0.66f, 0.64f, 0.60f));
		DrawRect(slab, new Color(0.16f, 0.15f, 0.14f), false, 1f);
		DrawRect(new Rect2(-5f, -3f, 10f, 1f), carving);
		DrawRect(new Rect2(-5f, -1f, 8f, 1f), carving);
		DrawRect(new Rect2(-5f, 1f, 10f, 1f), carving);
		DrawRect(new Rect2(-5f, 3f, 6f, 1f), carving);
	}
}
