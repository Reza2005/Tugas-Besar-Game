using Godot;
using System.Collections.Generic;

// Settings screen: Master / Music / Sound FX volume, fullscreen and reset to defaults.
// It builds its own UI in code so it can be dropped into any scene
// (the title screen and the pause menu both use it).
public partial class OptionsMenu : Control
{
	private const string ThemePath = "res://assets/ui elements/new_theme.tres";

	[Signal]
	public delegate void ClosedEventHandler();

	private GameSettings settings;
	private CheckButton fullscreen_toggle;
	private Button back_button;
	private int row_font_size;
	private bool closing;

	// Each entry moves one slider back to the current setting (used by Reset to Defaults).
	private readonly List<System.Action> refreshers = new();

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (ResourceLoader.Exists(ThemePath))
			Theme = GD.Load<Theme>(ThemePath);

		settings = GetNode<GameSettings>("/root/GameSettings");
		row_font_size = GetThemeFontSize("font_size", "CheckButton");
		build_ui();
		back_button.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel") && !@event.IsActionPressed("pause"))
			return;

		GetViewport().SetInputAsHandled();
		close();
	}

	private void build_ui()
	{
		var dim = new ColorRect
		{
			Color = new Color(0f, 0f, 0f, 0.65f),
			MouseFilter = MouseFilterEnum.Stop
		};
		dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(dim);

		var center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(center);

		var panel = new PanelContainer();
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 40);
		margin.AddThemeConstantOverride("margin_right", 40);
		margin.AddThemeConstantOverride("margin_top", 32);
		margin.AddThemeConstantOverride("margin_bottom", 32);
		panel.AddChild(margin);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 14);
		margin.AddChild(column);

		var title = new Label
		{
			Text = "SETTINGS",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		title.AddThemeFontSizeOverride("font_size", 40);
		column.AddChild(title);

		add_volume_row(column, "Master", () => settings.MasterVolume, value => settings.MasterVolume = value, false);
		add_volume_row(column, "Music", () => settings.MusicVolume, value => settings.MusicVolume = value, false);
		add_volume_row(column, "Sound FX", () => settings.SfxVolume, value => settings.SfxVolume = value, true);

		fullscreen_toggle = new CheckButton
		{
			Text = "Fullscreen",
			ButtonPressed = settings.Fullscreen
		};
		fullscreen_toggle.Toggled += on_fullscreen_toggled;
		column.AddChild(fullscreen_toggle);

		add_controls_list(column);

		var buttons = new HBoxContainer();
		buttons.AddThemeConstantOverride("separation", 16);
		column.AddChild(buttons);

		var reset_button = new Button
		{
			Text = "Reset to Defaults",
			CustomMinimumSize = new Vector2(0f, 64f),
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		reset_button.Pressed += reset_defaults;
		buttons.AddChild(reset_button);

		back_button = new Button
		{
			Text = "Back",
			CustomMinimumSize = new Vector2(0f, 64f),
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		back_button.Pressed += close;
		buttons.AddChild(back_button);
	}

	// One row: a label, a 0-100% slider and the current percentage.
	private void add_volume_row(Container parent, string label_text, System.Func<float> get_value, System.Action<float> set_value, bool click_on_release)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 16);
		parent.AddChild(row);

		var label = new Label { Text = label_text, CustomMinimumSize = new Vector2(180f, 0f) };
		apply_row_font(label);
		row.AddChild(label);

		var slider = new HSlider
		{
			MinValue = 0.0,
			MaxValue = 1.0,
			Step = 0.05,
			Value = get_value(),
			CustomMinimumSize = new Vector2(300f, 32f),
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};
		row.AddChild(slider);

		var value_label = new Label
		{
			Text = percent_text(get_value()),
			CustomMinimumSize = new Vector2(100f, 0f)
		};
		apply_row_font(value_label);
		row.AddChild(value_label);

		slider.ValueChanged += value =>
		{
			set_value((float)value);
			settings.Apply();
			value_label.Text = percent_text((float)value);
		};

		// Lets you hear the new sound effect level when you let go of the slider.
		if (click_on_release)
			slider.DragEnded += changed => AudioManager.Instance?.PlaySfx("tap");

		refreshers.Add(() =>
		{
			slider.SetValueNoSignal(get_value());
			value_label.Text = percent_text(get_value());
		});
	}

	// Key list, so players can check the controls any time from Settings.
	private void add_controls_list(Container parent)
	{
		// A bit smaller than the setting rows so the panel still fits the screen.
		int small_font = Mathf.RoundToInt(row_font_size * 0.8f);
		void use_small_font(Label label)
		{
			if (small_font > 0)
				label.AddThemeFontSizeOverride("font_size", small_font);
		}

		var heading = new Label { Text = "Controls" };
		use_small_font(heading);
		parent.AddChild(heading);

		var grid = new GridContainer { Columns = 4 };
		grid.AddThemeConstantOverride("h_separation", 24);
		grid.AddThemeConstantOverride("v_separation", 2);
		parent.AddChild(grid);

		string[][] keys =
		{
			new[] { "WASD / Arrows", "Walk" },
			new[] { "Shift (hold)", "Run" },
			new[] { "E", "Interact" },
			new[] { "Esc", "Pause / Back" }
		};
		foreach (var pair in keys)
		{
			var key = new Label { Text = pair[0], Modulate = new Color(1f, 0.85f, 0.45f) };
			use_small_font(key);
			grid.AddChild(key);

			var action = new Label { Text = pair[1] };
			use_small_font(action);
			grid.AddChild(action);
		}
	}

	private void apply_row_font(Label label)
	{
		if (row_font_size > 0)
			label.AddThemeFontSizeOverride("font_size", row_font_size);
	}

	private void on_fullscreen_toggled(bool pressed)
	{
		settings.Fullscreen = pressed;
		settings.Apply();
	}

	private void reset_defaults()
	{
		settings.ResetToDefaults();
		foreach (var refresh in refreshers)
			refresh();
		fullscreen_toggle.SetPressedNoSignal(settings.Fullscreen);
	}

	private static string percent_text(float value)
	{
		return Mathf.RoundToInt(value * 100f) + "%";
	}

	private void close()
	{
		if (closing)
			return;

		closing = true;
		settings.Save();
		EmitSignal(SignalName.Closed);
		QueueFree();
	}
}
