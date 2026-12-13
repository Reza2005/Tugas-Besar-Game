using Godot;

public partial class PlayerCombat : Node
{
	// What each level above 1 adds.
	public const int HpPerLevel = 3;
	public const int AttackPerLevel = 1;

	// Level 1 stats.
	[Export] public int base_HP { get; set; } = 17;
	[Export] public int base_min_attack { get; set; } = 5;
	[Export] public int base_max_attack { get; set; } = 10;

	public int level { get; private set; } = 1;
	public int xp { get; private set; }

	// XP needed to go from this level to the next one: 20, 40, 60, ...
	public int xp_to_next => 20 * level;

	public int max_HP => base_HP + HpPerLevel * (level - 1);
	public int min_attack => base_min_attack + AttackPerLevel * (level - 1);
	public int max_attack => base_max_attack + AttackPerLevel * (level - 1);

	public int currentHP { get; set; }
	public bool in_battle { get; set; }

	// The enemy node on the map that started the current fight (null if none).
	public Node current_enemy { get; set; }

	public override void _Ready()
	{
		currentHP = max_HP;

		// Coming from a loaded file or through a door: restore level, XP and HP,
		// and stand at the saved position or at the door's spawn marker.
		var save = SaveGame.TakePending();
		if (save == null)
			return;

		level = save.level;
		xp = Mathf.Clamp(save.xp, 0, xp_to_next - 1);
		currentHP = save.hp > 0 ? Mathf.Min(save.hp, max_HP) : max_HP;

		if (GetParent() is not Node2D body)
			return;

		if (save.use_position)
		{
			body.GlobalPosition = save.position;
		}
		else if (save.spawn_name != "")
		{
			// Spawn markers are children of the map's root node, like the player.
			var marker = body.GetParent()?.GetNodeOrNull<Node2D>(save.spawn_name);
			if (marker != null)
				body.GlobalPosition = marker.GlobalPosition;
			else
				GD.PushWarning($"Spawn marker '{save.spawn_name}' not found; the player stays at the map's start position.");
		}

		// Deferred, because the player's own _Ready (after this one) turns movement back on.
		if (save.arrival == "fall")
			Callable.From(() => Pitfall.PlayLanding(body)).CallDeferred();
	}

	// Dying, going through a door or reaching the ending all remove the knight, so this is
	// where the Game Over / THE END summary gets his last numbers.
	public override void _ExitTree() => RunStats.Capture(this);

	public void start_battle(EnemyData enemy, Node source = null)
	{
		if (in_battle || enemy == null)
			return;

		in_battle = true;
		current_enemy = source;
		GD.Print($"Battle should start: {enemy.name}");
		GetNode<SignalBus>("/root/_07SignalBus").EmitSignal(SignalBus.SignalName.EncounterStarted, enemy, this);
	}

	// Adds XP and levels up as many times as it covers. Each level-up refills HP.
	// Returns how many levels were gained.
	public int add_xp(int amount)
	{
		if (amount <= 0)
			return 0;

		xp += amount;
		var gained = 0;
		while (xp >= xp_to_next)
		{
			xp -= xp_to_next;
			level++;
			gained++;
		}

		if (gained > 0)
			currentHP = max_HP;

		return gained;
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
