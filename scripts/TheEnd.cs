using Godot;

// The ending screen, shown after the old door in the Old Cave fades the screen to white.
// It starts fully white, "THE END" fades in, then a line from the stone tablets, then a hint.
// E, Enter or Esc goes back to the title screen. The whole UI is built here in code.
public partial class TheEnd : Control
{
	private const string TitleScenePath = "res://scenes/Title_Screen.tscn";
	private const string FontPath = "res://assets/fonts/PixelOperator8.ttf";
	private const string BoldFontPath = "res://assets/fonts/PixelOperator8-Bold.ttf";

	private bool can_leave;
	private bool leaving;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		build_ui();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!can_leave || leaving)
			return;
		if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept") && !@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		leaving = true;
		GetTree().ChangeSceneToFile(TitleScenePath);
	}

	private void build_ui()
	{
		var font = ResourceLoader.Exists(FontPath) ? GD.Load<Font>(FontPath) : null;
		var bold = ResourceLoader.Exists(BoldFontPath) ? GD.Load<Font>(BoldFontPath) : font;
		var ink = new Color(0.12f, 0.11f, 0.14f);

		var white = new ColorRect { Color = Colors.White, MouseFilter = MouseFilterEnum.Ignore };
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

		var line = make_label("\"So it was, and so it will be.\"", font, 22, ink);
		column.AddChild(line);

		var hint = make_label("E: back to title", font, 16, ink);
		hint.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
		hint.OffsetLeft = -260f;
		hint.OffsetTop = -40f;
		hint.OffsetRight = -16f;
		hint.OffsetBottom = -12f;
		hint.HorizontalAlignment = HorizontalAlignment.Right;
		AddChild(hint);

		title.Modulate = new Color(1f, 1f, 1f, 0f);
		line.Modulate = new Color(1f, 1f, 1f, 0f);
		hint.Modulate = new Color(1f, 1f, 1f, 0f);

		var tween = CreateTween();
		tween.TweenInterval(1.0);
		tween.TweenProperty(title, "modulate:a", 1.0, 2.0);
		tween.TweenInterval(1.0);
		tween.TweenProperty(line, "modulate:a", 1.0, 1.5);
		tween.TweenInterval(1.0);
		tween.TweenCallback(Callable.From(() => can_leave = true));
		tween.TweenProperty(hint, "modulate:a", 0.6, 0.8);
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
