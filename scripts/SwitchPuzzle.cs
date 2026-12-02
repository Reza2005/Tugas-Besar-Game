using System.Collections.Generic;
using Godot;

// Floor switches (FloorSwitch children of this node) that must be stepped on in the order
// given in "solution" (their switch_id values). A wrong step buzzes and resets them all.
// Solving it opens "gate" and is remembered with flag_name: kept through doors, and saved
// with the file at the campfire.
public partial class SwitchPuzzle : Node2D
{
	[Export] public string[] solution { get; set; } = System.Array.Empty<string>();
	[Export] public NodePath gate_path { get; set; }
	[Export] public string flag_name { get; set; } = "";

	private readonly List<FloorSwitch> switches = new();
	private Node2D gate;
	private int progress;
	private bool solved;
	private bool resetting;

	public override void _Ready()
	{
		// The gate is optional: a puzzle can also just set its flag (e.g. to wake the King Slime).
		var has_gate_path = gate_path != null && !gate_path.IsEmpty;
		gate = has_gate_path ? GetNodeOrNull<Node2D>(gate_path) : null;
		if (has_gate_path && gate == null)
			GD.PushError($"SwitchPuzzle '{Name}': no gate found at '{gate_path}', so solving it opens nothing.");

		foreach (var child in GetChildren())
		{
			if (child is FloorSwitch floor_switch)
			{
				switches.Add(floor_switch);
				floor_switch.Stepped += on_stepped;
			}
		}

		// Solved before (this visit, or in the loaded file): leave it solved.
		if (flag_name != "" && SaveGame.HasFlag(flag_name))
		{
			solved = true;
			foreach (var floor_switch in switches)
				floor_switch.set_pressed(true);
			open_gate(true);
		}
	}

	private void on_stepped(FloorSwitch floor_switch)
	{
		if (solved || resetting || floor_switch.is_pressed || solution.Length == 0)
			return;

		floor_switch.set_pressed(true);
		GD.Print($"SwitchPuzzle: stepped on '{floor_switch.switch_id}', expected '{solution[progress]}'.");

		if (floor_switch.switch_id == solution[progress])
		{
			progress++;
			if (progress >= solution.Length)
				solve();
			else
				AudioManager.Instance?.PlayStream(SfxSynth.SwitchClick());
			return;
		}

		// Wrong switch: show it pressed for a moment, then reset everything.
		resetting = true;
		AudioManager.Instance?.PlayStream(SfxSynth.WrongBuzz());
		var tween = CreateTween();
		tween.TweenInterval(0.6);
		tween.TweenCallback(Callable.From(() =>
		{
			foreach (var each in switches)
				each.set_pressed(false);
			progress = 0;
			resetting = false;
		}));
	}

	private void solve()
	{
		GD.Print($"SwitchPuzzle: solved, opening '{gate?.Name}'.");
		solved = true;
		if (flag_name != "")
			SaveGame.SetFlag(flag_name);

		AudioManager.Instance?.PlaySfx("power_up");
		AudioManager.Instance?.PlayStream(SfxSynth.GateRumble());
		open_gate(false);
	}

	private void open_gate(bool instant)
	{
		if (gate == null)
			return;

		// Hiding a node does not turn off its collision, so that is done separately.
		foreach (var node in gate.FindChildren("*", "CollisionShape2D", true, false))
		{
			if (node is CollisionShape2D shape)
				shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
		}

		if (instant)
		{
			gate.Visible = false;
			return;
		}

		// Shakes a little, then fades away.
		var start = gate.Position;
		var tween = CreateTween();
		for (var i = 0; i < 4; i++)
		{
			tween.TweenProperty(gate, "position", start + new Vector2(i % 2 == 0 ? 1f : -1f, 0f), 0.05);
		}
		tween.TweenProperty(gate, "position", start, 0.05);
		tween.TweenProperty(gate, "modulate:a", 0.0, 0.6);
		tween.TweenCallback(Callable.From(() => gate.Visible = false));
	}
}
