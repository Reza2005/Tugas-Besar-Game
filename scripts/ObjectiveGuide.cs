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

		var box = new VBoxContainer
		{
			Name = "Objective",
			MouseFilter = Control.MouseFilterEnum.Ignore,
			GrowHorizontal = Control.GrowDirection.Begin,
			AnchorLeft = 1f,
			AnchorRight = 1f,
			OffsetLeft = -16f - 460f,
			OffsetRight = -16f,
			OffsetTop = 12f
		};
		box.AddThemeConstantOverride("separation", 0);
		ui_layer.AddChild(box);

		var heading = make_label(20);
		heading.Text = "OBJECTIVE";
		heading.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.45f));
		box.AddChild(heading);

		text_label = make_label(24);
		text_label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(text_label);
	}

	// Same look as the Lv/HP line in the top left.
	private static Label make_label(int font_size)
	{
		var label = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Right,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f));
		label.AddThemeConstantOverride("outline_size", 6);
		label.AddThemeFontSizeOverride("font_size", font_size);
		return label;
	}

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
