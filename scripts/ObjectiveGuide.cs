using Godot;

// Shows the current objective (see Objectives) in the top right corner, and a small arrow
// that circles the knight and points toward the objective. The arrow hides when there is
// nothing to point at on this map, or when the knight is already there.
// Added to the player by WorldController, so no scene needs to change.
public partial class ObjectiveGuide : Node2D
{
	// The HUD layer of the map, where the objective text goes. Set before adding the node.
	public CanvasLayer ui_layer { get; set; }

	// How far from the knight's middle the arrow circles, and when it counts as "there".
	private const float Radius = 15f;
	private const float ArriveDistance = 22f;
	// The knight's middle, relative to the player's feet.
	private static readonly Vector2 Middle = new(0f, -9f);

	// The objective is looked up a few times a second, not every frame.
	private const double RefreshSeconds = 0.15;

	// The objective the player last heard about. Static, so walking through a door to another
	// map doesn't play the sound again. -1 = none yet (after loading a file or a new game).
	private static int shown_index = -1;
	// True right after a new game: the first objective is announced with a sound.
	private static bool announce_first;

	// Called when a file is loaded (no sound for the objective it is already on)
	// or a new game starts (the first objective gets its sound).
	public static void ResetShown(bool new_game)
	{
		shown_index = -1;
		announce_first = new_game;
	}

	// Waits a moment before the sound, so it doesn't land on top of the level-up fanfare
	// or the sound of whatever finished the objective (a gate opening, a chest).
	private const double SoundDelay = 0.8;
	// Gap between the "done" notes and the "new objective" notes.
	private const double NewAfterDone = 0.7;

	private PlayerCombat player;
	private Label text_label;
	private Node2D target;
	private double refresh_timer;
	private double time;

	public override void _Ready()
	{
		player = GetParent().GetNodeOrNull<PlayerCombat>("CombatController");
		// Drawn above trees and roofs, so it never gets lost behind them.
		ZIndex = 100;
		ZAsRelative = false;
		build_label();

		var map = GetTree().CurrentScene;
		if (map != null)
			Objectives.OnMapEntered(map.SceneFilePath);
		refresh();
	}

	private void build_label()
	{
		if (ui_layer == null)
			return;

		// A panel in the top right corner, in the same look as the HP/XP panel (PlayerHud).
		var panel = new PanelContainer
		{
			Name = "Objective",
			MouseFilter = Control.MouseFilterEnum.Ignore,
			GrowHorizontal = Control.GrowDirection.Begin,
			AnchorLeft = 1f,
			AnchorRight = 1f,
			OffsetLeft = -16f - PanelWidth,
			OffsetRight = -16f,
			OffsetTop = 12f
		};
		panel.AddThemeStyleboxOverride("panel", PlayerHud.PanelStyle());
		ui_layer.AddChild(panel);

		var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		box.AddThemeConstantOverride("separation", 8);
		panel.AddChild(box);

		var heading = PlayerHud.MakeLabel(16, PlayerHud.HeadingColor);
		heading.Text = "OBJECTIVE";
		box.AddChild(heading);

		text_label = PlayerHud.MakeLabel(16, PlayerHud.TextColor);
		text_label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(text_label);
	}

	private const float PanelWidth = 380f;

	public override void _Process(double delta)
	{
		time += delta;
		refresh_timer -= delta;
		if (refresh_timer <= 0)
			refresh();

		Visible = target != null && GodotObject.IsInstanceValid(target) && target.IsInsideTree()
			&& GetParent<Node2D>().GlobalPosition.DistanceTo(target.GlobalPosition) > ArriveDistance;
		if (!Visible)
			return;

		var direction = (target.GlobalPosition - GetParent<Node2D>().GlobalPosition).Normalized();
		// A small push in and out along the direction, so the eye catches it.
		var pulse = Mathf.Sin((float)time * 5f) * 1.5f;
		Position = Middle + direction * (Radius + pulse);
		Rotation = direction.Angle();
	}

	private void refresh()
	{
		refresh_timer = RefreshSeconds;
		if (player == null)
			return;

		var text = Objectives.Current(player, GetTree().CurrentScene, out target);
		if (text_label != null && text_label.Text != text)
			text_label.Text = text;

		play_sound_if_changed();
	}

	// A finished objective plays the "done" notes and then the "new objective" notes.
	// Only the "Lv x/4" text changing is not a new objective, so it stays quiet.
	private void play_sound_if_changed()
	{
		var index = Objectives.CurrentIndex(player);
		if (index == shown_index)
			return;

		var finished = shown_index >= 0 && index > shown_index;
		var announce = shown_index >= 0 || announce_first;
		shown_index = index;
		announce_first = false;
		if (!announce)
			return;

		var tree = GetTree();
		// Arriving in a new area under the black tip screen (AreaTransition): the sound waits
		// until the color is back and the objective can be seen.
		if (AreaTransition.Playing)
		{
			void after_transition()
			{
				AreaTransition.Finished -= after_transition;
				play_notes(tree, finished, AfterTransitionDelay);
			}
			AreaTransition.Finished += after_transition;
			return;
		}

		play_notes(tree, finished, SoundDelay);
	}

	// Gap between the color coming back and the sound.
	private const double AfterTransitionDelay = 0.3;

	private static void play_notes(SceneTree tree, bool finished, double delay)
	{
		if (finished)
		{
			play_later(tree, delay, SfxSynth.ObjectiveDone());
			delay += NewAfterDone;
		}
		play_later(tree, delay, SfxSynth.ObjectiveNew());
	}

	// The timer belongs to the tree, so the sound still plays if this map is left meanwhile.
	private static void play_later(SceneTree tree, double seconds, AudioStream sound)
	{
		tree.CreateTimer(seconds).Timeout += () =>
		{
			if (AudioManager.Instance != null && GodotObject.IsInstanceValid(AudioManager.Instance))
				AudioManager.Instance.PlayStream(sound);
		};
	}

	// An arrowhead pointing right (Rotation turns it toward the target), with a dark outline.
	public override void _Draw()
	{
		var tip = new Vector2(4f, 0f);
		var top = new Vector2(-3f, -3.5f);
		var notch = new Vector2(-1.5f, 0f);
		var bottom = new Vector2(-3f, 3.5f);

		var outline = new[] { tip + new Vector2(1.2f, 0f), top + new Vector2(-0.8f, -1f), notch + new Vector2(-1f, 0f), bottom + new Vector2(-0.8f, 1f) };
		DrawColoredPolygon(outline, new Color(0.1f, 0.07f, 0.03f));
		DrawColoredPolygon(new[] { tip, top, notch, bottom }, new Color(1f, 0.85f, 0.3f));
	}
}
