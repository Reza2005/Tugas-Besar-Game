using System.Collections.Generic;
using Godot;

// Floor switches (FloorSwitch children of this node) that must be stepped on in the order
// given in "solution" (their switch_id values). Steps are checked in groups of check_every
// (2 = in pairs), so the first switch alone gives nothing away. A group with a wrong step
// buzzes and resets all switches; a right group stays down.
// Solving it opens "gate" and is remembered with flag_name: kept through doors, and saved
// with the file at the campfire.
public partial class SwitchPuzzle : Node2D
{
	[Export] public string[] solution { get; set; } = System.Array.Empty<string>();
	// How many steps are taken before they are checked together.
	[Export] public int check_every { get; set; } = 2;
	[Export] public NodePath gate_path { get; set; }
	[Export] public string flag_name { get; set; } = "";
	// Optional: darkness over the room behind the gate. It fades away when the gate opens.
	[Export] public NodePath reveal_path { get; set; }

	private readonly List<FloorSwitch> switches = new();
	private Node2D gate;
	private CanvasItem reveal;
	// The switch_id of each switch stepped on so far, in order.
	private readonly List<string> steps = new();
	private bool solved;
	private bool resetting;

	public override void _Ready()
	{
		// The gate is optional: a puzzle can also just set its flag (e.g. to wake the King Slime).
		var has_gate_path = gate_path != null && !gate_path.IsEmpty;
		gate = has_gate_path ? GetNodeOrNull<Node2D>(gate_path) : null;
		if (has_gate_path && gate == null)
			GD.PushError($"SwitchPuzzle '{Name}': no gate found at '{gate_path}', so solving it opens nothing.");
		reveal = reveal_path != null && !reveal_path.IsEmpty ? GetNodeOrNull<CanvasItem>(reveal_path) : null;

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
		steps.Add(floor_switch.switch_id);

		// Not a full group yet: just the click, no hint whether it was right.
		var group = Mathf.Max(1, check_every);
		var all_stepped = steps.Count >= solution.Length;
		if (steps.Count % group != 0 && !all_stepped)
		{
			AudioManager.Instance?.PlayStream(SfxSynth.SwitchClick());
			return;
		}

		if (group_is_right(steps.Count - 1 - (steps.Count - 1) % group))
		{
			if (all_stepped)
				solve();
			else
				AudioManager.Instance?.PlayStream(SfxSynth.SwitchClick());
			return;
		}

		// A wrong step in the group: show the switches pressed for a moment, then reset them all.
		resetting = true;
		AudioManager.Instance?.PlayStream(SfxSynth.WrongBuzz());
		var tween = CreateTween();
		tween.TweenInterval(0.6);
		tween.TweenCallback(Callable.From(() =>
		{
			foreach (var each in switches)
				each.set_pressed(false);
			steps.Clear();
			resetting = false;
		}));
	}

	// The steps from "start" to the latest one match the solution.
	private bool group_is_right(int start)
	{
		for (var i = start; i < steps.Count; i++)
		{
			if (i >= solution.Length || steps[i] != solution[i])
				return false;
		}
		return true;
	}

	private void solve()
	{
		solved = true;
		if (flag_name != "")
			SaveGame.SetFlag(flag_name);

		AudioManager.Instance?.PlaySfx("power_up");
		AudioManager.Instance?.PlayStream(SfxSynth.GateRumble());
		open_gate(false);
	}

	private void open_gate(bool instant)
	{
		reveal_room(instant);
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

	private void reveal_room(bool instant)
	{
		if (reveal == null)
			return;

		if (instant)
		{
			reveal.Visible = false;
			return;
		}

		// The light slowly reaches into the room while the gate fades.
		var tween = reveal.CreateTween();
		tween.TweenProperty(reveal, "modulate:a", 0.0, 1.5);
		tween.TweenCallback(Callable.From(() => reveal.Visible = false));
	}
}
