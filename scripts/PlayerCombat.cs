using Godot;

public partial class PlayerCombat : Node
{
	[Export] public int max_HP { get; set; } = 17;
	public int currentHP { get; set; }
	public bool in_battle { get; set; }

	// The enemy node on the map that started the current fight (null if none).
	public Node current_enemy { get; set; }

	public override void _Ready() => currentHP = max_HP;

	public void start_battle(EnemyData enemy, Node source = null)
	{
		if (in_battle || enemy == null)
			return;

		in_battle = true;
		current_enemy = source;
		GD.Print($"Battle should start: {enemy.name}");
		GetNode<SignalBus>("/root/_07SignalBus").EmitSignal(SignalBus.SignalName.EncounterStarted, enemy, this);
	}

	// Restores HP to full. Returns false if HP was already full.
	public bool heal_to_full()
	{
		if (currentHP >= max_HP)
			return false;

		currentHP = max_HP;
		return true;
	}
}
