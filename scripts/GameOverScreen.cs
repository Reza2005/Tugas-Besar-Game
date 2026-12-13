using Godot;

// The Game Over screen. The battle ends on a black screen (BattleController), so here the
// words and buttons slowly appear on that same black. Clicks wait until they are shown.
public partial class GameOverScreen : Control
{
	private const double FadeInSeconds = 1.2;

	public override void _Ready()
	{
		var content = GetNodeOrNull<Control>("PanelContainer");
		if (content == null)
			return;

		add_summary(content);
		content.Modulate = new Color(1f, 1f, 1f, 0f);

		// An invisible cover on top catches clicks until the buttons have faded in.
		var cover = new Control { MouseFilter = MouseFilterEnum.Stop };
		cover.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(cover);

		var tween = CreateTween();
		tween.TweenProperty(content, "modulate:a", 1.0, FadeInSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		tween.TweenCallback(Callable.From(cover.QueueFree));
	}

	// The final result (time played, enemies defeated, level, total XP) under GAME OVER.
	private static void add_summary(Control content)
	{
		var column = content.GetNodeOrNull<VBoxContainer>("VBoxContainer");
		if (column == null)
			return;

		var summary = new Label
		{
			Name = "Summary",
			Text = RunStats.Summary(),
			HorizontalAlignment = HorizontalAlignment.Center,
			SizeFlagsHorizontal = SizeFlags.ShrinkCenter
		};
		summary.AddThemeColorOverride("font_color", new Color(0.957f, 0.918f, 0.824f));
		summary.AddThemeColorOverride("font_outline_color", Colors.Black);
		summary.AddThemeConstantOverride("outline_size", 6);
		summary.AddThemeFontSizeOverride("font_size", 20);
		column.AddChild(summary);
		// Right under the GAME OVER title.
		column.MoveChild(summary, 1);
	}
}
