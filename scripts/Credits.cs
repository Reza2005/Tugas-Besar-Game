using Godot;

// End credits: the lines below scroll up over the menu background, then the game goes
// back to the title screen. E, Enter, Space or Esc skips to the title screen.
// The background comes from the scene; the text is built here in code.
// The credits are locked until a save file has been played to THE END (SaveGame.MarkFinished):
// THE END then plays them. Until then the title screen hides its Credits button.
public partial class Credits : Control
{
	private const string TitleScenePath = "res://scenes/Title_Screen.tscn";

	// Set by THE END just before it opens the credits, so they fade in from its black screen.
	public static bool FromEnding { get; set; }
	private const string FontPath = "res://assets/fonts/PixelOperator8.ttf";
	private const string BoldFontPath = "res://assets/fonts/PixelOperator8-Bold.ttf";
	private const float ScrollSpeed = 45f; // pixels per second

	// "#" = big title, "##" = section heading, "" = empty line, anything else = normal text.
	private static readonly string[] Lines =
	{
		"# OROUBOROS",
		"",
		TheEnd.CanonQuote,
		"",
		"",
		"## A game by",
		"Reswara - Map Design, Exploration & Puzzle",
		"Arga - Fighting Mechanics",
		"Farras - Quest Tracking",
		"",
		"Tugas Besar Pemrograman Game (TSK1624512)",
		"",
		"",
		"## Art",
		"fantasy_ and forestVillage_ by analogStudios_ (CC0)",
		"Knight: camelot_ by analogStudios_ (CC0)",
		"Slimes: dungeonSprites_ by analogStudios_ (CC0)",
		"World tiles: Four Seasons Platformer by RottingPixels",
		"(knight, slimes and world tiles via Brackeys' Platformer Bundle)",
		"Old man: drawn for OROUBOROS by the team, in the style of fantasy_",
		"",
		"## Music",
		"Area, battle and boss music: \"High Quality 16-bit Music\" by HydroGene (CC0)",
		"\"Time for Adventure\" by Brackeys and Sofia Thirslund (CC0)",
		"\"Orchestral Funky Hip-Hop Beat\" by Glitch | https://soundcloud.com/glitch",
		"Royalty Free Music by https://www.free-stock-music.com",
		"Creative Commons / Attribution-NonCommercial 3.0 Unported (CC BY-NC 3.0)",
		"\"Dark Atmosphere to Synth\" (Dystopian) - Music by Tim Beek",
		"",
		"## Sound",
		"Sound effects by Brackeys and Asbjorn Thirslund (CC0)",
		"Puzzle, gate, fall, level up and talking sounds made in code by the team",
		"",
		"## Fonts",
		"Pixel Operator by Jayvee Enaguas (HarvettFox96) (CC0)",
		"Open Sans by Steve Matteson (SIL Open Font License 1.1)",
		"",
		"## Made with",
		"Godot Engine",
		"Godot Engine Logo (c) 2017 Andrea Calabro, CC BY 4.0",
		"",
		"",
		"",
		"# Thanks for playing!",
	};

	private VBoxContainer column;
	private bool leaving;

	public override void _Ready()
	{
		build_ui();

		if (FromEnding)
		{
			FromEnding = false;
			var black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
			black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			AddChild(black);
			var tween = black.CreateTween();
			tween.TweenProperty(black, "color:a", 0.0, 1.5);
			tween.TweenCallback(Callable.From(black.QueueFree));
		}
	}

	public override void _Process(double delta)
	{
		if (leaving)
			return;

		column.Position += new Vector2(0f, -ScrollSpeed * (float)delta);

		// Everything has scrolled past the top: back to the title screen after a short pause.
		if (column.Position.Y + column.Size.Y < GetViewportRect().Size.Y * 0.35f)
		{
			leaving = true;
			var tween = CreateTween();
			tween.TweenInterval(2.0);
			tween.TweenCallback(Callable.From(go_to_title));
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept") && !@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		go_to_title();
	}

	private void build_ui()
	{
		var screen = GetViewportRect().Size;
		var font = ResourceLoader.Exists(FontPath) ? GD.Load<Font>(FontPath) : null;
		var bold = ResourceLoader.Exists(BoldFontPath) ? GD.Load<Font>(BoldFontPath) : font;

		column = new VBoxContainer
		{
			Position = new Vector2(0f, screen.Y),
			CustomMinimumSize = new Vector2(screen.X, 0f)
		};
		column.AddThemeConstantOverride("separation", 10);
		AddChild(column);

		// The quote at the top is the line of the last ending reached (from THE END or the menu).
		var knight_stayed = SaveGame.LastEndingKnightStayed();

		foreach (var line in Lines)
		{
			var text = knight_stayed && line == TheEnd.CanonQuote ? TheEnd.StayedQuote : line;
			var size = 22;
			var color = new Color(0.95f, 0.93f, 0.88f);
			var line_font = font;

			if (line.StartsWith("# "))
			{
				text = line[2..];
				size = 56;
				color = new Color(1f, 0.82f, 0.45f);
				line_font = bold;
			}
			else if (line.StartsWith("## "))
			{
				text = line[3..];
				size = 28;
				color = new Color(1f, 0.82f, 0.45f);
				line_font = bold;
			}

			var label = new Label
			{
				Text = text == "" ? " " : text,
				HorizontalAlignment = HorizontalAlignment.Center,
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				CustomMinimumSize = new Vector2(screen.X, 0f)
			};
			if (line_font != null)
				label.AddThemeFontOverride("font", line_font);
			label.AddThemeFontSizeOverride("font_size", size);
			label.AddThemeColorOverride("font_color", color);
			label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f));
			label.AddThemeConstantOverride("outline_size", 6);
			column.AddChild(label);
		}

		var hint = new Label
		{
			Text = "E / Esc: skip",
			HorizontalAlignment = HorizontalAlignment.Right
		};
		hint.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
		hint.OffsetLeft = -220f;
		hint.OffsetTop = -40f;
		hint.OffsetRight = -16f;
		hint.OffsetBottom = -12f;
		hint.Modulate = new Color(1f, 1f, 1f, 0.6f);
		if (font != null)
			hint.AddThemeFontOverride("font", font);
		hint.AddThemeFontSizeOverride("font_size", 16);
		AddChild(hint);
	}

	private void go_to_title()
	{
		if (!IsInsideTree())
			return;

		SetProcess(false);
		SetProcessUnhandledInput(false);
		GetTree().ChangeSceneToFile(TitleScenePath);
	}
}
