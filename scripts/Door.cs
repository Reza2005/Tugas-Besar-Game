using Godot;

// A doorway to another map. Stand at the door and press E (the "interact" action) to go through;
// the game changes to target_map and the player appears at the Marker2D named target_spawn there.
// Turn on walk_in to go through just by walking into it instead.
public partial class Door : Area2D
{
	[Export(PropertyHint.File, "*.tscn")] public string target_map { get; set; } = "";
	[Export] public string target_spawn { get; set; } = "";
	[Export] public bool walk_in { get; set; }
	[Export] public string prompt_text { get; set; } = "E: enter";

	private PlayerCombat player_in_range;
	private Label prompt;
	private bool used;

	public override void _Ready()
	{
		BodyEntered += on_body_entered;
		BodyExited += on_body_exited;

		prompt = GetNodeOrNull<Label>("Prompt");
		if (prompt != null)
		{
			prompt.Text = prompt_text;
			prompt.Visible = false;
		}
	}

	private void on_body_entered(Node2D body)
	{
		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null)
			return;

		if (walk_in)
		{
			go_through(player);
			return;
		}

		player_in_range = player;
		if (prompt != null)
			prompt.Visible = true;
	}

	private void on_body_exited(Node2D body)
	{
		if (body.GetNodeOrNull<PlayerCombat>("CombatController") != player_in_range)
			return;

		player_in_range = null;
		if (prompt != null)
			prompt.Visible = false;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (player_in_range == null || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		go_through(player_in_range);
	}

	private void go_through(PlayerCombat player)
	{
		if (used || target_map == "" || player.in_battle)
			return;

		used = true;
		SaveGame.Travel(GetTree(), player, target_map, target_spawn);
	}
}
