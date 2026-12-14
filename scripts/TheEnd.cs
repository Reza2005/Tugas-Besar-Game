using Godot;

// The ending screen, shown after the old door in the Old Cave fades the screen to white.
// It starts fully white, "THE END" fades in, then a line from the stone tablets. A few seconds
// later the screen fades to black and the scrolling credits start; E, Enter or Esc goes to them
// sooner. Reaching this screen marks the save file as finished, which unlocks the credits on the
// title screen. The UI is built in code.
//
// The other ending (the knight gave the key to the old man and stayed behind, see OldManNpc)
// sets KnightStayed before loading this scene: the screen comes in from black instead of white,
// with its own line.
public partial class TheEnd : Control
{
	// Set right before this scene loads; read once in _Ready.
	public static bool KnightStayed { get; set; }

	// The line under THE END (and at the top of the credits) for each ending.
	public const string CanonQuote = "\"So it was, and so it will be.\"";
	public const string StayedQuote = "\"Only one may leave. The woods are yours to keep now.\"";

	private bool knight_stayed;

	private const string CreditsScenePath = "res://scenes/Credits.tscn";
	private const string FontPath = "res://assets/fonts/PixelOperator8.ttf";
	private const string BoldFontPath = "res://assets/fonts/PixelOperator8-Bold.ttf";
	// How long the finished screen stays before the credits start on their own.
	private const double HoldSeconds = 3.0;
	private const double FadeSeconds = 1.2;

	private bool can_leave;
	private bool leaving;
	private Tween intro;
	private ColorRect black;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		knight_stayed = KnightStayed;
		KnightStayed = false;
		SaveGame.MarkFinished();
		SaveGame.RecordEnding(knight_stayed);
		build_ui();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!can_leave || leaving)
			return;
		if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept") && !@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		go_to_credits();
	}

	// Fades to black, then opens the credits (which fade in from black).
	private void go_to_credits()
	{
		if (leaving)
			return;
		leaving = true;
		intro?.Kill();

		var tween = CreateTween();
		tween.TweenProperty(black, "color:a", 1.0, FadeSeconds);
		tween.TweenCallback(Callable.From(() =>
		{
			Credits.FromEnding = true;
			GetTree().ChangeSceneToFile(CreditsScenePath);
		}));
	}

	private void build_ui()
	{
		var font = ResourceLoader.Exists(FontPath) ? GD.Load<Font>(FontPath) : null;
		var bold = ResourceLoader.Exists(BoldFontPath) ? GD.Load<Font>(BoldFontPath) : font;
		var ink = knight_stayed ? new Color(0.88f, 0.86f, 0.82f) : new Color(0.12f, 0.11f, 0.14f);
		var background = knight_stayed ? new Color(0.04f, 0.04f, 0.06f) : Colors.White;

		var white = new ColorRect { Color = background, MouseFilter = MouseFilterEnum.Ignore };
		white.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(white);

		var center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(center);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 28);
		center.AddChild(column);

		var title = make_label("THE END", bold, 64, ink);
		column.AddChild(title);

		var line = make_label(knight_stayed ? StayedQuote : CanonQuote, font, 22, ink);
		column.AddChild(line);

		// The final result: time played, enemies defeated, level, total XP.
		var summary = make_label(RunStats.Summary(), font, 16, ink);
		column.AddChild(summary);

		var hint = make_label("E: continue", font, 16, ink);
		hint.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
		hint.OffsetLeft = -260f;
		hint.OffsetTop = -40f;
		hint.OffsetRight = -16f;
		hint.OffsetBottom = -12f;
		hint.HorizontalAlignment = HorizontalAlignment.Right;
		AddChild(hint);

		// Covers everything for the fade into the credits.
		black = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = MouseFilterEnum.Ignore };
		black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(black);

		title.Modulate = new Color(1f, 1f, 1f, 0f);
		line.Modulate = new Color(1f, 1f, 1f, 0f);
		summary.Modulate = new Color(1f, 1f, 1f, 0f);
		hint.Modulate = new Color(1f, 1f, 1f, 0f);

		intro = CreateTween();
		intro.TweenInterval(1.0);
		intro.TweenProperty(title, "modulate:a", 1.0, 2.0);
		intro.TweenInterval(1.0);
		intro.TweenProperty(line, "modulate:a", 1.0, 1.5);
		intro.TweenProperty(summary, "modulate:a", 1.0, 1.0);
		intro.TweenCallback(Callable.From(() => can_leave = true));
		intro.TweenProperty(hint, "modulate:a", 0.6, 0.8);
		intro.TweenInterval(HoldSeconds);
		intro.TweenCallback(Callable.From(go_to_credits));
	}

	private static Label make_label(string text, Font font, int size, Color color)
	{
		var label = new Label
		{
			Text = text,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		if (font != null)
			label.AddThemeFontOverride("font", font);
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", color);
		return label;
	}
}
