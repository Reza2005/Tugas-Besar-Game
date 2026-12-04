using Godot;

public partial class Campfire : StaticBody2D
{
	private Label heal_label;
	private PlayerCombat player_in_range;
	private Tween label_tween;
	private bool save_menu_open;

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
	// Resting heals to full, then a menu asks which save file to save into;
	// this is the only place the game saves.
	public override void _UnhandledInput(InputEvent @event)
	{
		if (player_in_range == null || save_menu_open || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		var healed = player_in_range.heal_to_full();
		if (healed)
			AudioManager.Instance?.PlaySfx("power_up");

		var player = player_in_range;
		var body = player.GetParent<Node2D>();
		var position = body.GlobalPosition;
		var map_path = GetTree().CurrentScene.SceneFilePath;

		save_menu_open = true;
		heal_label.Visible = false;
		var menu = new SaveSlotMenu();
		menu.Chosen += slot =>
		{
			save_menu_open = false;
			if (slot == 0)
			{
				show_message(healed ? "Rested" : "Not saved");
				return;
			}

			var saved = SaveGame.SaveTo(slot, player, position, map_path);
			show_message(saved ? $"Saved to File {slot}" : "Could not save!");
		};
		GetTree().Root.AddChild(menu);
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
