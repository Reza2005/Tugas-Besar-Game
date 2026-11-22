using Godot;

public partial class SignalBus : Node
{
	[Signal]
	public delegate void EncounterStartedEventHandler(EnemyData enemy_data, PlayerCombat player);
}
