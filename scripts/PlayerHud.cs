using Godot;

// The HUD in the top left corner: a round portrait of the knight with its level, and the
// HP and XP bars next to it. It uses the look of the title screen buttons (dark purple,
// gold border, pixel font), so it matches the rest of the game.
// Added to the map's UI layer by WorldController, so no scene needs to change.
public partial class PlayerHud : HBoxContainer
{
	// Set before adding the node.
	public PlayerCombat player { get; set; }

	// The title screen's colors (title_button_normal.tres and title_theme.tres).
	public static readonly Color Gold = new(0.878f, 0.667f, 0.333f);
	// Almost solid, so trees and bushes behind the HUD don't show through and look like glitches.
	public static readonly Color PanelColor = new(0.06f, 0.04f, 0.15f, 0.95f);
	public static readonly Color TextColor = new(0.957f, 0.918f, 0.824f);
	public static readonly Color HeadingColor = new(1f, 0.824f, 0.478f);

	private static readonly Color HpColor = new(0.86f, 0.22f, 0.22f);
	private static readonly Color XpColor = new(0.3f, 0.56f, 0.96f);

	private ProgressBar hp_bar;
	private ProgressBar xp_bar;
	private Label hp_text;
	private Label xp_text;
	private PlayerHudPortrait portrait;

	public override void _Ready()
	{
		Name = "PlayerHud";
		MouseFilter = MouseFilterEnum.Ignore;
		Position = new Vector2(16f, 12f);
		Alignment = AlignmentMode.Begin;
		AddThemeConstantOverride("separation", 0);

		portrait = new PlayerHudPortrait();
		AddChild(portrait);

		var panel = new PanelContainer
		{
			MouseFilter = MouseFilterEnum.Ignore,
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};
		panel.AddThemeStyleboxOverride("panel", PanelStyle());
		AddChild(panel);

		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		rows.AddThemeConstantOverride("separation", 8);
		panel.AddChild(rows);

		rows.AddChild(make_row("HP", HpColor, out hp_bar, out hp_text));
		rows.AddChild(make_row("XP", XpColor, out xp_bar, out xp_text));

		refresh();
	}

	public override void _Process(double delta) => refresh();

	private void refresh()
	{
		if (player == null || !IsInstanceValid(player))
			return;

		set_bar(hp_bar, hp_text, player.currentHP, player.max_HP);
		set_bar(xp_bar, xp_text, player.xp, player.xp_to_next);
		portrait.Level = player.level;
	}

	private static void set_bar(ProgressBar bar, Label text, int value, int max)
	{
		if (bar.MaxValue != max)
			bar.MaxValue = Mathf.Max(max, 1);
		if (bar.Value != value)
			bar.Value = value;
		var shown = $"{value}/{max}";
		if (text.Text != shown)
			text.Text = shown;
	}

	// One line: a small "HP"/"XP" tag, then the bar with the numbers on top of it.
	private static HBoxContainer make_row(string tag, Color fill, out ProgressBar bar, out Label text)
	{
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 8);

		var tag_label = MakeLabel(16, HeadingColor);
		tag_label.Text = tag;
		tag_label.CustomMinimumSize = new Vector2(36f, 0f);
		tag_label.VerticalAlignment = VerticalAlignment.Center;
		row.AddChild(tag_label);

		bar = new ProgressBar
		{
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(220f, 24f),
			MouseFilter = MouseFilterEnum.Ignore,
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};
		bar.AddThemeStyleboxOverride("background", bar_style(new Color(0.02f, 0.01f, 0.06f, 0.9f), true));
		bar.AddThemeStyleboxOverride("fill", bar_style(fill, false));
		row.AddChild(bar);

		text = MakeLabel(16, TextColor);
		text.HorizontalAlignment = HorizontalAlignment.Center;
		text.VerticalAlignment = VerticalAlignment.Center;
		text.SetAnchorsPreset(LayoutPreset.FullRect);
		bar.AddChild(text);

		return row;
	}

	private static StyleBoxFlat bar_style(Color color, bool with_border)
	{
		var style = new StyleBoxFlat { BgColor = color };
		style.SetCornerRadiusAll(4);
		if (with_border)
		{
			style.SetBorderWidthAll(2);
			style.BorderColor = Gold.Darkened(0.35f);
		}
		return style;
	}

	// The panel look of the title screen buttons; the objective panel uses it too.
	public static StyleBoxFlat PanelStyle()
	{
		var style = new StyleBoxFlat
		{
			BgColor = PanelColor,
			BorderColor = Gold,
			BorderWidthLeft = 3,
			BorderWidthTop = 3,
			BorderWidthRight = 3,
			BorderWidthBottom = 5,
			ContentMarginLeft = 18f,
			ContentMarginRight = 14f,
			ContentMarginTop = 10f,
			ContentMarginBottom = 12f
		};
		style.SetCornerRadiusAll(8);
		return style;
	}

	private static Font pixel_font;
	public static Font PixelFont => pixel_font ??= GD.Load<Font>("res://assets/fonts/PixelOperator8.ttf");
	public static readonly Color OutlineColor = new(0.1f, 0.04f, 0.18f);

	// The title screen's pixel font, with a dark outline so it reads over any map.
	public static Label MakeLabel(int font_size, Color color)
	{
		var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
		label.AddThemeFontOverride("font", PixelFont);
		label.AddThemeFontSizeOverride("font_size", font_size);
		label.AddThemeColorOverride("font_color", color);
		label.AddThemeColorOverride("font_outline_color", OutlineColor);
		label.AddThemeConstantOverride("outline_size", 4);
		return label;
	}
}

// The round frame of the HUD with the knight's face and a level badge under it.
public partial class PlayerHudPortrait : Control
{
	private const float FrameSize = 96f;
	private const float BadgeHeight = 22f;

	// The knight's first idle frame, cropped to its helmet (knight.png, 32x32 cells).
	private static readonly Rect2 FaceRegion = new(10f, 9f, 12f, 12f);

	private Texture2D knight;
	private int level = -1;

	public int Level
	{
		get => level;
		set
		{
			if (level == value)
				return;
			level = value;
			QueueRedraw();
		}
	}

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(FrameSize, FrameSize + BadgeHeight / 2f);
		TextureFilter = TextureFilterEnum.Nearest;
		knight = GD.Load<Texture2D>("res://assets/sprites/knight.png");
	}

	public override void _Draw()
	{
		var center = new Vector2(FrameSize / 2f, FrameSize / 2f);
		var radius = FrameSize / 2f;

		// Gold ring with a dark edge, dark purple inside (the same colors as the panels).
		DrawCircle(center, radius, PlayerHud.OutlineColor);
		DrawCircle(center, radius - 2f, PlayerHud.Gold);
		DrawCircle(center, radius - 6f, new Color(0.06f, 0.04f, 0.15f));

		// The helmet at 4x, so its pixels stay even; it fits inside the inner circle.
		var face_size = FaceRegion.Size.X * 4f;
		var face_rect = new Rect2(center - new Vector2(face_size, face_size) / 2f, face_size, face_size);
		if (knight != null)
			DrawTextureRectRegion(knight, face_rect, FaceRegion);

		if (level < 0)
			return;

		// Level badge over the bottom of the ring.
		var font = PlayerHud.PixelFont;
		var text = $"Lv {level}";
		const int font_size = 16;
		var text_size = font.GetStringSize(text, HorizontalAlignment.Left, -1, font_size);
		var badge_size = new Vector2(text_size.X + 16f, BadgeHeight);
		var badge = new Rect2(new Vector2(center.X - badge_size.X / 2f, FrameSize - badge_size.Y / 2f - 2f), badge_size);

		var badge_style = PlayerHud.PanelStyle();
		badge_style.SetBorderWidthAll(2);
		badge_style.SetCornerRadiusAll(6);
		badge_style.BgColor = new Color(0.06f, 0.04f, 0.15f, 1f);
		DrawStyleBox(badge_style, badge);

		var baseline = new Vector2(badge.Position.X + 8f, badge.Position.Y + (badge.Size.Y + font.GetAscent(font_size) - font.GetDescent(font_size)) / 2f);
		DrawStringOutline(font, baseline, text, HorizontalAlignment.Left, -1, font_size, 4, PlayerHud.OutlineColor);
		DrawString(font, baseline, text, HorizontalAlignment.Left, -1, font_size, PlayerHud.HeadingColor);
	}
}
