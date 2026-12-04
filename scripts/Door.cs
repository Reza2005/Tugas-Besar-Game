using Godot;

// A doorway to another map. Stand at the door and press E (the "interact" action) to go through;
// the game changes to target_map and the player appears at the Marker2D named target_spawn there.
// Turn on walk_in to go through just by walking into it instead.
//
// appears_with_flag: the door (and everything under it) stays hidden until that world flag is
// set, e.g. a way down that opens when a puzzle is solved.
// required_flag: the door is locked until the player has that flag (e.g. a key). Pressing E
// then shows locked_text; with the flag it shows unlock_text (if any) and goes through.
public partial class Door : Area2D
{
	[Export(PropertyHint.File, "*.tscn")] public string target_map { get; set; } = "";
	[Export] public string target_spawn { get; set; } = "";
	[Export] public bool walk_in { get; set; }
	[Export] public string prompt_text { get; set; } = "E: enter";
	[Export] public string appears_with_flag { get; set; } = "";
	[Export] public string required_flag { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string locked_text { get; set; } = "It's locked.";
	[Export(PropertyHint.MultilineText)] public string unlock_text { get; set; } = "";
	// For the ending door: the screen slowly turns white before target_map loads.
	[Export] public bool fade_to_white { get; set; }
	[Export] public float fade_seconds { get; set; } = 3.5f;

	private PlayerCombat player_in_range;
	private Label prompt;
	private MessageBox box;
	private bool used;
	private bool waiting_to_appear;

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

		if (required_flag != "")
		{
			box = new MessageBox();
			AddChild(box);
		}

		if (appears_with_flag != "" && !SaveGame.HasFlag(appears_with_flag))
		{
			waiting_to_appear = true;
			set_present(false);
			SaveGame.FlagSet += on_flag_set;
		}
	}

	public override void _ExitTree()
	{
		if (waiting_to_appear)
			SaveGame.FlagSet -= on_flag_set;
	}

	private void on_flag_set(string flag)
	{
		if (flag != appears_with_flag || !waiting_to_appear)
			return;

		SaveGame.FlagSet -= on_flag_set;
		waiting_to_appear = false;
		set_present(true);

		Modulate = new Color(1f, 1f, 1f, 0f);
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 1.0, 0.8);
	}

	// Shows or hides the door with everything under it, collisions included.
	private void set_present(bool present)
	{
		Visible = present;
		SetDeferred(Area2D.PropertyName.Monitoring, present);
		foreach (var node in FindChildren("*", "CollisionShape2D", true, false))
		{
			if (node is CollisionShape2D shape)
				shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, !present);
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
		box?.HideBox();
	}

	// While a message is open, the box itself handles E (next page / close).
	public override void _UnhandledInput(InputEvent @event)
	{
		if (player_in_range == null || (box != null && box.IsOpen) || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();

		if (required_flag != "" && !SaveGame.HasFlag(required_flag))
		{
			box.ShowText(locked_text);
			return;
		}

		if (box != null && unlock_text != "")
		{
			var player = player_in_range;
			AudioManager.Instance?.PlaySfx("power_up");
			box.Closed += () => go_through(player);
			box.ShowText(unlock_text);
			return;
		}

		go_through(player_in_range);
	}

	private void go_through(PlayerCombat player)
	{
		if (used || target_map == "" || player.in_battle)
			return;

		used = true;
		if (fade_to_white)
		{
			fade_out_to_white();
			return;
		}

		SaveGame.Travel(GetTree(), player, target_map, target_spawn);
	}

	// Freezes the game, fades a white screen in over everything, then loads target_map.
	private void fade_out_to_white()
	{
		if (prompt != null)
			prompt.Visible = false;

		var layer = new CanvasLayer { Layer = 50, ProcessMode = ProcessModeEnum.Always };
		var white = new ColorRect
		{
			Color = new Color(1f, 1f, 1f, 0f),
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		white.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(white);
		GetTree().Root.AddChild(layer);
		GetTree().Paused = true;

		var tween = layer.CreateTween();
		tween.TweenProperty(white, "color:a", 1.0, fade_seconds).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Sine);
		tween.TweenInterval(0.6);
		tween.TweenCallback(Callable.From(() =>
		{
			var tree = layer.GetTree();
			tree.Paused = false;
			tree.ChangeSceneToFile(target_map);
			layer.QueueFree();
		}));
	}
}
