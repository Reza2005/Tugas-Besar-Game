using Godot;

// Press Esc to pause the game. Created by WorldController, so it only exists
// in the game scene. It builds its own UI in code.
public partial class PauseMenu : CanvasLayer
{
	// Same look as the title and file select screens.
	private const string ThemePath = "res://assets/ui elements/title_theme.tres";
	private const string TitleFontPath = "res://assets/fonts/PixelOperator8-Bold.ttf";
	private const string TitleScenePath = "res://scenes/Title_Screen.tscn";

	private Control root;
	private Control menu_panel;
	private Button resume_button;
	private OptionsMenu options;
	private bool is_open;

	public override void _Ready()
	{
		Layer = 10;
		ProcessMode = ProcessModeEnum.Always;
		build_ui();
		root.Visible = false;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		// The options screen handles its own Esc press.
		if (!@event.IsActionPressed("pause") || options != null)
			return;

		if (is_open)
			close_menu();
		else if (!GetTree().Paused) // already paused means a battle is running
			open_menu();
		else
			return;

		GetViewport().SetInputAsHandled();
	}

	private void build_ui()
	{
		root = new Control();
		root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		if (ResourceLoader.Exists(ThemePath))
			root.Theme = GD.Load<Theme>(ThemePath);
		AddChild(root);

		var dim = new ColorRect
		{
			Color = new Color(0f, 0f, 0f, 0.65f),
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(dim);

		var center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(center);
		menu_panel = center;

		// The navy panel with the gold border, like the HUD's objective box.
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", PlayerHud.PanelStyle());
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 48);
		margin.AddThemeConstantOverride("margin_right", 48);
		margin.AddThemeConstantOverride("margin_top", 32);
		margin.AddThemeConstantOverride("margin_bottom", 32);
		panel.AddChild(margin);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 16);
		margin.AddChild(column);

		var title = new Label
		{
			Text = "PAUSED",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		title.AddThemeFontSizeOverride("font_size", 48);
		title.AddThemeColorOverride("font_color", PlayerHud.HeadingColor);
		title.AddThemeColorOverride("font_outline_color", new Color(0.102f, 0.043f, 0.18f));
		title.AddThemeConstantOverride("outline_size", 10);
		if (ResourceLoader.Exists(TitleFontPath))
			title.AddThemeFontOverride("font", GD.Load<Font>(TitleFontPath));
		column.AddChild(title);

		resume_button = add_button(column, "Resume", close_menu);
		add_button(column, "Settings", open_options);
		add_button(column, "Main Menu", go_to_title);
		add_button(column, "Quit Game", () => GetTree().Quit());
	}

	private Button add_button(Container parent, string text, System.Action on_pressed)
	{
		var button = new Button { Text = text, CustomMinimumSize = new Vector2(360f, 64f) };
		button.Pressed += on_pressed;
		parent.AddChild(button);
		return button;
	}

	private void open_menu()
	{
		is_open = true;
		GetTree().Paused = true;
		root.Visible = true;
		menu_panel.Visible = true;
		resume_button.GrabFocus();
	}

	private void close_menu()
	{
		is_open = false;
		GetTree().Paused = false;
		root.Visible = false;
	}

	private void open_options()
	{
		if (options != null)
			return;

		menu_panel.Visible = false;
		options = new OptionsMenu();
		options.Closed += on_options_closed;
		AddChild(options);
	}

	private void on_options_closed()
	{
		options = null;
		menu_panel.Visible = true;
		resume_button.GrabFocus();
	}

	private void go_to_title()
	{
		GetTree().Paused = false;
		GetTree().ChangeSceneToFile(TitleScenePath);
	}
}
