using Godot;

public partial class WorldController : Node2D
{
	[Export] public PackedScene battle_scene { get; set; }

	private CanvasLayer ui_layer;
	private SignalBus signal_bus;
	private Label hp_label;
	private PlayerCombat player_combat;

	public override void _Ready()
	{
		ui_layer = GetNode<CanvasLayer>("UILayer");
		AddChild(new PauseMenu { Name = "PauseMenu" });
		hp_label = GetNodeOrNull<Label>("UILayer/HpLabel");
		player_combat = GetNodeOrNull<PlayerCombat>("../Player/CombatController");
		signal_bus = GetNode<SignalBus>("/root/_07SignalBus");
		signal_bus.EncounterStarted += start_battle;
	}

	// The signal bus is an autoload and outlives this scene. Without this, a reloaded
	// Game scene leaves a stale handler on the bus and the next battle never starts.
	public override void _ExitTree()
	{
		if (signal_bus != null)
			signal_bus.EncounterStarted -= start_battle;
	}

	public override void _Process(double delta)
	{
		if (hp_label == null || player_combat == null)
			return;

		hp_label.Text = $"HP {player_combat.currentHP}/{player_combat.max_HP}";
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
