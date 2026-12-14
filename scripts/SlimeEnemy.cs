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

	// Enemy AI (normal slimes only; a boss that talks never moves).
	//   PATROL: hop around home. Knight closer than sight_radius -> CHASE.
	//   CHASE:  "!" over the head, wait alert_time, then follow an A* path to the knight.
	//           Knight farther than lose_radius, or slime farther than leash_radius from home -> RETURN.
	//   RETURN: follow an A* path back home. Home reached -> PATROL.
	// sight_radius < lose_radius on purpose (two thresholds), so the state doesn't flicker at the edge.
	public enum State { Patrol, Chase, Return }

	[Export] public float sight_radius { get; set; } = 64f;
	[Export] public float lose_radius { get; set; } = 112f;
	[Export] public float leash_radius { get; set; } = 128f;
	[Export] public float chase_speed { get; set; } = 40f;
	[Export] public float alert_time { get; set; } = 0.4f;
	// After the knight retreats from a fight, the slime leaves them alone this long.
	[Export] public float calm_after_retreat { get; set; } = 3f;

	public State state { get; private set; } = State.Patrol;

	// Path grid around home: cells of PathCell px, built once on the first chase.
	private const int PathCell = 8;
	private AStarGrid2D grid;
	private Vector2 grid_origin;
	private readonly List<Vector2> path = new();
	private Vector2I path_goal = new(int.MinValue, int.MinValue);
	private double alert_left;
	private double calm_left;
	private CharacterBody2D knight;
	private PlayerCombat knight_combat;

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
			talk_box = new MessageBox { voice = TalkVoice.Slime };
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

	public override void _PhysicsProcess(double delta)
	{
		if (talk_text != "" || is_dead)
			return;

		if (calm_left > 0)
			calm_left -= delta;

		find_knight();
		var knight_distance = knight_can_be_chased()
			? GlobalPosition.DistanceTo(knight.GlobalPosition)
			: float.MaxValue;

		switch (state)
		{
			case State.Patrol:
				if (knight_distance < sight_radius && calm_left <= 0)
				{
					ChangeState(State.Chase, $"knight {knight_distance:0} px away");
					return;
				}
				wander(delta);
				break;

			case State.Chase:
				if (knight_distance > lose_radius)
				{
					ChangeState(State.Return, knight_distance == float.MaxValue ? "knight busy" : $"knight got away ({knight_distance:0} px)");
					return;
				}
				if (GlobalPosition.DistanceTo(home_global) > leash_radius)
				{
					ChangeState(State.Return, "too far from home");
					return;
				}
				// The warning: stand still under the "!" first.
				if (alert_left > 0)
				{
					alert_left -= delta;
					return;
				}
				follow_path_to(knight.GlobalPosition, delta);
				break;

			case State.Return:
				if (GlobalPosition.DistanceTo(home_global) <= 2f)
				{
					ChangeState(State.Patrol, "back home");
					return;
				}
				follow_path_to(home_global, delta);
				break;
		}
	}

	// The only place the state changes: runs the old state's exit action and the new one's
	// enter action, and logs it, so the Output panel shows every change.
	public void ChangeState(State next, string reason)
	{
		if (next == state)
			return;

		var previous = state;

		// Exit actions.
		switch (previous)
		{
			case State.Patrol:
				wandering = false;
				break;
			case State.Chase:
				alert_left = 0;
				break;
		}

		state = next;
		path.Clear();
		path_goal = new Vector2I(int.MinValue, int.MinValue);

		// Enter actions.
		switch (next)
		{
			case State.Patrol:
				wander_wait = GD.RandRange(1.0, 2.5);
				break;
			case State.Chase:
				alert_left = alert_time;
				pop_exclamation();
				break;
			case State.Return:
				break;
		}

		GD.Print($"[{Name}] {previous.ToString().ToUpper()} -> {next.ToString().ToUpper()} ({reason})");
	}

	// Called by the battle when the knight retreats: the slime goes home and leaves them alone for a bit.
	public void on_knight_retreated()
	{
		calm_left = calm_after_retreat;
		ChangeState(State.Return, "knight retreated");
	}

	private Vector2 home_global => GetParent() is Node2D parent ? parent.ToGlobal(home) : home;

	private void find_knight()
	{
		if (knight != null && GodotObject.IsInstanceValid(knight))
			return;

		knight = null;
		knight_combat = null;
		var root = GetTree().CurrentScene;
		if (root == null)
			return;

		foreach (var node in root.FindChildren("*", "CharacterBody2D", true, false))
		{
			if (node is CharacterBody2D body && body.GetNodeOrNull<PlayerCombat>("CombatController") is { } combat)
			{
				knight = body;
				knight_combat = combat;
				return;
			}
		}
	}

	// Not while the knight is in a fight or frozen by a cutscene (an NPC walking over, a fall).
	private bool knight_can_be_chased() =>
		knight != null && GodotObject.IsInstanceValid(knight) && knight.IsPhysicsProcessing()
		&& knight_combat != null && !knight_combat.in_battle;

	// Moves along an A* path toward the goal. The path is only worked out again when the goal
	// moves into another grid cell, not every frame.
	private void follow_path_to(Vector2 goal, double delta)
	{
		build_grid();
		var goal_cell = to_cell(goal);
		if (goal_cell != path_goal)
		{
			path_goal = goal_cell;
			path.Clear();
			// Pressed against a wall, the slime's own cell can count as blocked; start from the
			// nearest open cell instead, or A* finds nothing and the slime pushes into the wall.
			var from = nearest_open_cell(clamp_cell(to_cell(GlobalPosition)));
			var to = clamp_cell(goal_cell);
			if (from is Vector2I start)
			{
				// Partial path: if the goal cell itself is blocked, get as close as possible.
				foreach (var cell in grid.GetIdPath(start, to, true))
					path.Add(grid.GetPointPosition(cell));
				// The first point is the start cell; skip it only if the slime is already on it.
				if (path.Count > 0 && start == to_cell(GlobalPosition))
					path.RemoveAt(0);
			}
		}

		// Past the last cell (or no path at all), head straight for the goal.
		var target = path.Count > 0 ? path[0] : goal;
		var to_target = target - GlobalPosition;
		var step = chase_speed * (float)delta;
		if (to_target.Length() <= step)
		{
			GlobalPosition = target;
			if (path.Count > 0)
				path.RemoveAt(0);
			return;
		}

		var direction = to_target.Normalized();
		if (Mathf.Abs(direction.X) > 0.1f)
			sprite.FlipH = direction.X < 0f; // the sprite looks right by default
		MoveAndCollide(direction * step);
	}

	// A grid of PathCell px cells around home. A cell is solid if the slime's body would hit a wall
	// there (tiles, houses, trees, rocks...). The knight and other slimes don't count: they move.
	private void build_grid()
	{
		if (grid != null)
			return;

		// The slime never goes past the leash, so the grid only needs to reach a bit beyond it.
		// A goal outside the grid (a far-away knight) is clamped to the nearest edge cell.
		var half = Mathf.CeilToInt((leash_radius + 2 * PathCell) / PathCell);
		var size = half * 2 + 1;
		grid_origin = home_global - new Vector2(half * PathCell, half * PathCell);
		grid = new AStarGrid2D
		{
			Region = new Rect2I(0, 0, size, size),
			CellSize = new Vector2(PathCell, PathCell),
			Offset = grid_origin,
			DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles,
			DefaultComputeHeuristic = AStarGrid2D.Heuristic.Octile,
			DefaultEstimateHeuristic = AStarGrid2D.Heuristic.Octile
		};
		grid.Update();

		var body_shape = new RectangleShape2D { Size = new Vector2(8f, 10f) };
		var query = new PhysicsShapeQueryParameters2D
		{
			Shape = body_shape,
			CollisionMask = CollisionMask,
			CollideWithAreas = false,
			CollideWithBodies = true,
			Exclude = new Godot.Collections.Array<Rid> { GetRid() }
		};
		var space = GetWorld2D().DirectSpaceState;
		var home_cell = to_cell(home_global);
		var solid_count = 0;

		for (var x = 0; x < size; x++)
		{
			for (var y = 0; y < size; y++)
			{
				var cell = new Vector2I(x, y);
				if (cell == home_cell)
					continue;

				// Same offset as the slime's own collision shape.
				query.Transform = new Transform2D(0f, grid.GetPointPosition(cell) + new Vector2(0f, -5.5f));
				foreach (var hit in space.IntersectShape(query, 8))
				{
					var collider = hit["collider"].AsGodotObject();
					if (collider is CharacterBody2D || collider is SlimeEnemy)
						continue;
					grid.SetPointSolid(cell);
					solid_count++;
					break;
				}
			}
		}

		GD.Print($"[{Name}] path grid {size}x{size} cells of {PathCell} px, {solid_count} blocked");
	}

	private Vector2I to_cell(Vector2 point) =>
		new(Mathf.FloorToInt((point.X - grid_origin.X) / PathCell + 0.5f),
			Mathf.FloorToInt((point.Y - grid_origin.Y) / PathCell + 0.5f));

	// The cell itself if it's open, else the closest open cell up to 3 cells away (null if none).
	private Vector2I? nearest_open_cell(Vector2I cell)
	{
		if (!grid.IsPointSolid(cell))
			return cell;

		for (var ring = 1; ring <= 3; ring++)
		{
			Vector2I? best = null;
			var best_distance = float.MaxValue;
			for (var dx = -ring; dx <= ring; dx++)
			{
				for (var dy = -ring; dy <= ring; dy++)
				{
					if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring)
						continue;
					var candidate = cell + new Vector2I(dx, dy);
					if (!grid.IsInBoundsv(candidate) || grid.IsPointSolid(candidate))
						continue;
					var distance = grid.GetPointPosition(candidate).DistanceTo(GlobalPosition);
					if (distance < best_distance)
					{
						best_distance = distance;
						best = candidate;
					}
				}
			}
			if (best != null)
				return best;
		}
		return null;
	}

	private Vector2I clamp_cell(Vector2I cell) =>
		new(Mathf.Clamp(cell.X, 0, grid.Region.Size.X - 1), Mathf.Clamp(cell.Y, 0, grid.Region.Size.Y - 1));

	// A "!" that pops up over the slime and stays while it gets ready to chase.
	private void pop_exclamation()
	{
		var mark = new Label
		{
			Text = "!",
			ZIndex = 20,
			HorizontalAlignment = HorizontalAlignment.Center,
			Position = new Vector2(-10f, -36f),
			Size = new Vector2(80f, 40f),
			Scale = new Vector2(0.25f, 0.25f)
		};
		mark.AddThemeFontSizeOverride("font_size", 36);
		mark.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.3f));
		mark.AddThemeColorOverride("font_outline_color", Colors.Black);
		mark.AddThemeConstantOverride("outline_size", 10);
		AddChild(mark);

		var tween = mark.CreateTween();
		tween.TweenProperty(mark, "position:y", -40f, 0.12).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(mark, "position:y", -36f, 0.12).SetEase(Tween.EaseType.In);
		tween.TweenInterval(Mathf.Max(0.0, alert_time - 0.24) + 0.3);
		tween.TweenProperty(mark, "modulate:a", 0f, 0.2);
		tween.TweenCallback(Callable.From(mark.QueueFree));
	}

	// PATROL: wait a moment, pick a spot near home, slide there, repeat. Stops at walls and the player.
	private void wander(double delta)
	{
		if (wander_radius <= 0f)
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
			var box = new MessageBox { voice = TalkVoice.Slime };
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
		ChangeState(State.Patrol, "came back");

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
