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

	// Boss settings; leave them empty for a normal slime.
	//   talk_text: the slime talks instead of attacking on touch. Stand next to it and press E;
	//              when the last page closes, the fight starts. An empty line starts a new page.
	//   defeat_text: its last words, shown when it is beaten.
	//   defeated_flag: set when it is beaten, so it stays gone for good once saved.
	[Export(PropertyHint.MultilineText)] public string talk_text { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string defeat_text { get; set; } = "";
	[Export] public string defeated_flag { get; set; } = "";

	// Normal slimes hop around near where they were placed. 0 = stays still.
	// A slime that talks (a boss) never wanders.
	[Export] public float wander_radius { get; set; } = 28f;
	[Export] public float wander_speed { get; set; } = 16f;

	private Vector2 home;
	private Vector2 wander_target;
	private double wander_wait;
	private bool wandering;
	private AnimatedSprite2D sprite;

	private int current_health;
	private Node2D last_body;
	private bool is_dead;
	// False while beaten and waiting to come back (used by the objective arrow).
	public bool IsAlive => !is_dead;
	private Area2D detection_area;
	private Timer respawn_timer;
	private string memory_key;

	// Only used by a slime that talks.
	private PlayerCombat listener;
	private MessageBox talk_box;
	private Label prompt;
	private bool talk_cancelled;

	public override void _Ready()
	{
		// MoveAndCollide (used for wandering) does not work with sync to physics.
		SyncToPhysics = false;

		if (defeated_flag != "" && SaveGame.HasFlag(defeated_flag))
		{
			QueueFree();
			return;
		}

		sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		sprite.Play("slime");
		home = Position;
		wander_wait = GD.RandRange(0.5, 2.0);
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

		if (talk_text != "")
		{
			prompt = GetNodeOrNull<Label>("Prompt");
			talk_box = new MessageBox();
			AddChild(talk_box);
			talk_box.Closed += on_talk_closed;
			detection_area.BodyExited += on_body_exited;
		}
	}

	public override void _Process(double delta)
	{
		if (prompt != null)
			prompt.Visible = listener != null && !is_dead && !listener.in_battle && !talk_box.IsOpen;
	}

	// Wait a moment, pick a spot near home, slide there, repeat. Stops at walls and the player.
	public override void _PhysicsProcess(double delta)
	{
		if (wander_radius <= 0f || talk_text != "" || is_dead)
			return;

		if (!wandering)
		{
			wander_wait -= delta;
			if (wander_wait > 0)
				return;

			var angle = GD.Randf() * Mathf.Tau;
			wander_target = home + Vector2.FromAngle(angle) * (float)GD.RandRange(wander_radius * 0.3, wander_radius);
			wandering = true;
		}

		var to_target = wander_target - Position;
		var step = wander_speed * (float)delta;
		if (to_target.Length() <= step)
		{
			stop_wandering();
			return;
		}

		var direction = to_target.Normalized();
		if (Mathf.Abs(direction.X) > 0.1f)
			sprite.FlipH = direction.X < 0f; // the sprite looks right by default

		if (MoveAndCollide(direction * step) != null)
			stop_wandering();
	}

	private void stop_wandering()
	{
		wandering = false;
		wander_wait = GD.RandRange(1.0, 2.5);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (talk_box == null || listener == null || is_dead || listener.in_battle || talk_box.IsOpen
			|| !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		talk_cancelled = false;
		talk_box.ShowText(talk_text);
	}

	private void on_body_exited(Node2D body)
	{
		if (body.GetNodeOrNull<PlayerCombat>("CombatController") != listener)
			return;

		listener = null;
		// Walking away mid-talk just closes the box; it does not start the fight.
		talk_cancelled = true;
		talk_box.HideBox();
	}

	// The talk is over: the fight starts.
	private void on_talk_closed()
	{
		if (talk_cancelled || listener == null || is_dead)
			return;

		last_body = listener.GetParent<Node2D>();
		listener.start_battle(monster_data, this);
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

		var combat = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (talk_box != null)
		{
			// A slime that talks waits for E instead of attacking on touch.
			if (combat != null)
				listener = combat;
			return;
		}

		last_body = body;
		combat?.start_battle(monster_data, this);
	}

	public void take_damage(int amount)
	{
		current_health -= amount;
		if (current_health <= 0)
			die();
	}

	public void die()
	{
		if (is_dead)
			return;

		// Stop it from starting another fight or blocking the way while it is gone.
		is_dead = true;
		set_body_collision(false);
		if (defeated_flag != "")
			SaveGame.SetFlag(defeated_flag);

		come_back_times[memory_key] = respawn_seconds > 0f
			? Time.GetTicksMsec() + (ulong)(respawn_seconds * 1000f)
			: ulong.MaxValue;

		// Last words. The box goes on the map, because this slime is about to be removed.
		// The drop appears on the slime's spot once the words are closed, so it can't be
		// picked up in the middle of them.
		if (defeat_text != "")
		{
			var map = GetParent();
			var spot = GlobalPosition;
			var item = item_scene;
			var box = new MessageBox();
			map.AddChild(box);
			box.Closed += () =>
			{
				box.QueueFree();
				if (item == null)
					return;
				var dropped = item.Instantiate<Node2D>();
				dropped.GlobalPosition = spot;
				map.CallDeferred(Node.MethodName.AddChild, dropped);
			};
			box.ShowText(defeat_text);
		}
		else if (item_scene != null)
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
		// Comes back where it was placed, not where it was beaten.
		Position = home;
		wandering = false;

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
