using System.Collections.Generic;
using Godot;

public partial class SlimeEnemy : AnimatableBody2D
{
	// Remembers beaten slimes while the player is on other maps, so going through a door
	// and back does not bring them back early. Key: map file + node path.
	// Value: when it comes back (Time.GetTicksMsec), or ulong.MaxValue for never.
	// Cleared when a file is loaded or a new game starts.
	private static readonly Dictionary<string, ulong> come_back_times = new();

	public static void ForgetAllDefeated() => come_back_times.Clear();

	[Export] public EnemyData monster_data { get; set; }
	[Export] public PackedScene item_scene { get; set; }

	// Seconds after being beaten before the slime comes back. 0 or less = never comes back.
	[Export] public float respawn_seconds { get; set; } = 30f;

	private int current_health;
	private Node2D last_body;
	private bool is_dead;
	private Area2D detection_area;
	private Timer respawn_timer;
	private string memory_key;

	public override void _Ready()
	{
		GetNode<AnimatedSprite2D>("AnimatedSprite2D").Play("slime");
		if (monster_data != null)
			current_health = monster_data.health;
		detection_area = GetNode<Area2D>("DetectionArea");
		detection_area.BodyEntered += _on_detection_area_body_entered;

		// A child timer stops while a battle pauses the game and is removed with the slime.
		respawn_timer = new Timer { OneShot = true };
		respawn_timer.Timeout += try_respawn;
		AddChild(respawn_timer);

		memory_key = Owner != null ? $"{Owner.SceneFilePath}:{Owner.GetPathTo(this)}" : GetPath().ToString();
		restore_if_beaten();
	}

	// Coming back to this map: a slime beaten earlier stays gone for the rest of its time.
	private void restore_if_beaten()
	{
		if (!come_back_times.TryGetValue(memory_key, out var come_back_at))
			return;

		if (come_back_at == ulong.MaxValue)
		{
			QueueFree();
			return;
		}

		var now = Time.GetTicksMsec();
		if (come_back_at <= now)
		{
			come_back_times.Remove(memory_key);
			return;
		}

		is_dead = true;
		Visible = false;
		set_body_collision(false);
		respawn_timer.Start((come_back_at - now) / 1000.0);
	}

	private void _on_detection_area_body_entered(Node2D body)
	{
		if (is_dead || body is not CharacterBody2D)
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
		if (is_dead)
			return;

		GD.Print("Slime defeated.");
		// Stop it from starting another fight or blocking the way while it is gone.
		is_dead = true;
		set_body_collision(false);
		come_back_times[memory_key] = respawn_seconds > 0f
			? Time.GetTicksMsec() + (ulong)(respawn_seconds * 1000f)
			: ulong.MaxValue;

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
		tween.TweenCallback(Callable.From(() =>
		{
			Visible = false;
			if (respawn_seconds > 0f)
				respawn_timer.Start(respawn_seconds);
			else
				QueueFree();
		}));
	}

	private void try_respawn()
	{
		// If the player stands on the spot, coming back would start a fight at once,
		// so wait until they have walked away.
		if (player_on_spot())
		{
			respawn_timer.Start(1.0);
			return;
		}

		is_dead = false;
		come_back_times.Remove(memory_key);
		if (monster_data != null)
			current_health = monster_data.health;
		set_body_collision(true);
		Visible = true;

		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 1.0, 0.6);
	}

	private bool player_on_spot()
	{
		foreach (var body in detection_area.GetOverlappingBodies())
		{
			if (body.GetNodeOrNull<PlayerCombat>("CombatController") != null)
				return true;
		}
		return false;
	}

	private void set_body_collision(bool enabled)
	{
		foreach (var child in GetChildren())
		{
			if (child is CollisionShape2D shape)
				shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, !enabled);
		}
	}
}
