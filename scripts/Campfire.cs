using Godot;

public partial class Campfire : StaticBody2D
{
	private Label heal_label;
	private PlayerCombat player_in_range;
	private Tween label_tween;

	public override void _Ready()
	{
		GetNode<AnimatedSprite2D>("AnimatedSprite2D").Play("campfire");

		heal_label = GetNode<Label>("HealLabel");
		heal_label.Visible = false;
		var area = GetNode<Area2D>("HealArea");
		area.BodyEntered += _on_heal_area_body_entered;
		area.BodyExited += _on_heal_area_body_exited;
	}

	private void _on_heal_area_body_entered(Node2D body)
	{
		var combat = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (combat == null)
			return;

		player_in_range = combat;
		show_prompt();
	}

	private void _on_heal_area_body_exited(Node2D body)
	{
		if (body.GetNodeOrNull<PlayerCombat>("CombatController") != player_in_range)
			return;

		player_in_range = null;
		label_tween?.Kill();
		heal_label.Visible = false;
	}

	// Press E (the "interact" action) while standing near the fire to rest.
	// Resting heals to full and saves the game; this is the only place the game saves.
	public override void _UnhandledInput(InputEvent @event)
	{
		if (player_in_range == null || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		var healed = player_in_range.heal_to_full();
		if (healed)
			AudioManager.Instance?.PlaySfx("power_up");

		var body = player_in_range.GetParent<Node2D>();
		var saved = SaveGame.Save(player_in_range, body.GlobalPosition, GetTree().CurrentScene.SceneFilePath);
		if (!saved)
			show_message("Could not save!");
		else
			show_message(healed ? "Rested & saved!" : "Game saved");
	}

	private void show_prompt()
	{
		label_tween?.Kill();
		heal_label.Text = "E: rest & save";
		heal_label.Modulate = Colors.White;
		heal_label.Visible = true;
	}

	private void show_message(string text)
	{
		label_tween?.Kill();
		heal_label.Text = text;
		heal_label.Modulate = Colors.White;
		heal_label.Visible = true;

		label_tween = CreateTween();
		label_tween.TweenInterval(1.2);
		label_tween.TweenProperty(heal_label, "modulate:a", 0.0, 0.5);
		label_tween.TweenCallback(Callable.From(() =>
		{
			if (player_in_range != null)
				show_prompt();
			else
				heal_label.Visible = false;
		}));
	}
}
