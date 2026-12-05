using Godot;

public partial class WorldController : Node2D
{
	[Export] public PackedScene battle_scene { get; set; }

	// Name of this map, shown on the file select screen (set it on the World node of each map).
	[Export] public string area_name { get; set; } = "";

	private CanvasLayer ui_layer;
	private SignalBus signal_bus;
	private PlayerCombat player_combat;

	// The camera stops at the edges of the painted map (all TileMapLayers in this map).
	private Camera2D camera;
	private const float MapZoomOut = 0.8f;
	private Rect2 map_bounds;
	private bool has_map_bounds;

	public override void _Ready()
	{
		SaveGame.CurrentArea = area_name != "" ? area_name : Owner?.Name.ToString() ?? "";
		ui_layer = GetNode<CanvasLayer>("UILayer");
		AddChild(new PauseMenu { Name = "PauseMenu" });
		player_combat = GetNodeOrNull<PlayerCombat>("../Player/CombatController");

		// The portrait with HP and XP bars replaces the old one-line "Lv  HP  XP" text,
		// which some players didn't notice.
		var old_label = GetNodeOrNull<Label>("UILayer/HpLabel");
		if (old_label != null)
			old_label.Visible = false;
		ui_layer.AddChild(new PlayerHud { player = player_combat });
		signal_bus = GetNode<SignalBus>("/root/_07SignalBus");
		signal_bus.EncounterStarted += start_battle;

		// Wait until the whole map is ready before measuring it.
		camera = GetNodeOrNull<Camera2D>("../Player/Camera2D");
		// Every map's camera is set to zoom 4 in its scene; the map is shown a bit further
		// out than that, so more of it fits on screen. Battles and the UI are not affected.
		if (camera != null)
			camera.Zoom *= MapZoomOut;
		Callable.From(setup_camera_limits).CallDeferred();

		// The objective text and arrow, and the marker over the knight's head when it is
		// behind a tree. Deferred, because the player may not be ready yet.
		var player_body = GetNodeOrNull<Node2D>("../Player");
		if (player_body != null)
		{
			Callable.From(() =>
			{
				player_body.AddChild(new PlayerMarker { Name = "PlayerMarker" });
				player_body.AddChild(new ObjectiveGuide { Name = "ObjectiveGuide", ui_layer = ui_layer });
			}).CallDeferred();
		}
	}

	// The signal bus is an autoload and outlives this scene. Without this, a reloaded
	// Game scene leaves a stale handler on the bus and the next battle never starts.
	// The same goes for the window's viewport.
	public override void _ExitTree()
	{
		if (signal_bus != null)
			signal_bus.EncounterStarted -= start_battle;
		if (has_map_bounds)
			GetViewport().SizeChanged -= apply_camera_limits;
	}

	// Measures everything painted in the map's TileMapLayers, so painting more tiles
	// moves the camera's limits by itself.
	private void setup_camera_limits()
	{
		var map = GetParent();
		if (camera == null || map == null)
			return;

		foreach (var node in map.FindChildren("*", "TileMapLayer", true, false))
		{
			if (node is not TileMapLayer layer || layer.TileSet == null || !layer.Visible)
				continue;

			var used = layer.GetUsedRect();
			if (used.Size.X == 0 || used.Size.Y == 0)
				continue;

			var half_tile = (Vector2)layer.TileSet.TileSize / 2f;
			var first_corner = layer.ToGlobal(layer.MapToLocal(used.Position) - half_tile);
			var last_corner = layer.ToGlobal(layer.MapToLocal(used.End - Vector2I.One) + half_tile);
			var layer_rect = new Rect2(first_corner, Vector2.Zero).Expand(last_corner);

			map_bounds = has_map_bounds ? map_bounds.Merge(layer_rect) : layer_rect;
			has_map_bounds = true;
		}

		if (!has_map_bounds)
			return;

		add_edge_walls();
		apply_camera_limits();
		// Fullscreen or a resized window shows more of the world, so the limits are redone.
		GetViewport().SizeChanged += apply_camera_limits;
	}

	// Invisible walls on the four edges of the painted map, so the player can't walk off it.
	// Each WorldBoundaryShape2D is an endless line that keeps bodies on the side its normal points to.
	private void add_edge_walls()
	{
		// TopLevel puts the walls in world coordinates, whatever the World node's position is.
		var walls = new StaticBody2D { Name = "MapEdgeWalls", TopLevel = true };
		walls.AddChild(edge_wall(Vector2.Right, map_bounds.Position.X));
		walls.AddChild(edge_wall(Vector2.Left, -map_bounds.End.X));
		walls.AddChild(edge_wall(Vector2.Down, map_bounds.Position.Y));
		walls.AddChild(edge_wall(Vector2.Up, -map_bounds.End.Y));
		AddChild(walls);
	}

	private static CollisionShape2D edge_wall(Vector2 normal, float distance)
	{
		return new CollisionShape2D
		{
			Shape = new WorldBoundaryShape2D { Normal = normal, Distance = distance }
		};
	}

	private void apply_camera_limits()
	{
		if (camera == null || !has_map_bounds)
			return;

		// How much of the world the screen shows at this zoom.
		var view = GetViewportRect().Size / camera.Zoom;

		var left = map_bounds.Position.X;
		var right = map_bounds.End.X;
		var top = map_bounds.Position.Y;
		var bottom = map_bounds.End.Y;

		// A map smaller than the screen is widened equally on both sides,
		// so it sits in the middle with black around it.
		if (right - left < view.X)
		{
			var extra = (view.X - (right - left)) / 2f;
			left -= extra;
			right += extra;
		}
		if (bottom - top < view.Y)
		{
			var extra = (view.Y - (bottom - top)) / 2f;
			top -= extra;
			bottom += extra;
		}

		// Rounded inward, so not even one unpainted pixel shows at the edges.
		camera.LimitLeft = Mathf.CeilToInt(left);
		camera.LimitRight = Mathf.FloorToInt(right);
		camera.LimitTop = Mathf.CeilToInt(top);
		camera.LimitBottom = Mathf.FloorToInt(bottom);
	}

	private void start_battle(EnemyData enemy_data, PlayerCombat player)
	{
		if (enemy_data == null || player == null || battle_scene == null)
			return;

		GetTree().Paused = true;
		var battle_instance = battle_scene.Instantiate();
		ui_layer.AddChild(battle_instance);
		if (battle_instance is BattleController battle)
			battle.init(enemy_data, player);
	}
}
