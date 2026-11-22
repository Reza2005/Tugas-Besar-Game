using Godot;

public partial class SlimeEnemy : AnimatableBody2D
{
	[Export] public EnemyData monster_data { get; set; }
	[Export] public PackedScene item_scene { get; set; }
	private int current_health;
	private Node2D last_body;

	public override void _Ready()
	{
		GetNode<AnimatedSprite2D>("AnimatedSprite2D").Play("slime");
		if (monster_data != null)
			current_health = monster_data.health;
		GetNode<Area2D>("DetectionArea").BodyEntered += _on_detection_area_body_entered;
	}

	private void _on_detection_area_body_entered(Node2D body)
	{
		if (body is not CharacterBody2D)
			return;

		last_body = body;
		var combat = body.GetNodeOrNull<PlayerCombat>("CombatController");
		combat?.start_battle(monster_data, this);
	}

	public void take_damage(int amount)
	{
		current_health -= amount;
		GD.Print($"Slime hit for {amount}; {current_health} HP left.");
		if (current_health <= 0)
			die();
	}

	public void die()
	{
		GD.Print("Slime defeated.");
		// Stop it from starting another fight while it fades out.
		GetNode<Area2D>("DetectionArea").SetDeferred(Area2D.PropertyName.Monitoring, false);
		if (item_scene != null)
		{
			var spawned_item = item_scene.Instantiate<Node2D>();
			// Drop the item a short way from the slime, on the player's side,
			// so the player has to take a step to pick it up (and can reach it).
			var toward_player = last_body != null && GodotObject.IsInstanceValid(last_body)
				? (last_body.GlobalPosition - GlobalPosition).Normalized()
				: Vector2.Left;
			spawned_item.GlobalPosition = GlobalPosition + toward_player * 24f;
			CallDeferred(Node.MethodName.AddSibling, spawned_item);
		}
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0, 0.4);
		tween.TweenCallback(Callable.From(QueueFree));
	}
}
