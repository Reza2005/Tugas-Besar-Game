using Godot;

// Opened by the campfire: pick which save file (1-3) to save into.
// Picking another file that already has a save asks "Overwrite?" first.
// Cancel, Esc or E on Cancel closes it without saving. The game is paused while it is open.
// The UI is built here in code, in the same style as the pause menu.
public partial class SaveSlotMenu : CanvasLayer
{
	private const string ThemePath = "res://assets/ui elements/new_theme.tres";

	// slot 1-3 when a file was chosen, 0 when cancelled.
	[Signal]
	public delegate void ChosenEventHandler(int slot);

	private readonly Button[] slot_buttons = new Button[SaveGame.SlotCount];
	private int overwrite_armed;
	private bool done;

	public override void _Ready()
	{
		Layer = 12;
		ProcessMode = ProcessModeEnum.Always;
		GetTree().Paused = true;
		build_ui();
		refresh();
		slot_buttons[Mathf.Clamp(SaveGame.CurrentSlot, 1, SaveGame.SlotCount) - 1].GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("ui_cancel") || @event.IsActionPressed("pause"))
		{
			GetViewport().SetInputAsHandled();
			finish(0);
			return;
		}

		// E works like Enter on the highlighted button.
		if (@event.IsActionPressed("interact"))
		{
			GetViewport().SetInputAsHandled();
			if (GetViewport().GuiGetFocusOwner() is Button focused)
				focused.EmitSignal(BaseButton.SignalName.Pressed);
		}
	}

	private void build_ui()
	{
		var root = new Control();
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

		var panel = new PanelContainer();
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 40);
		margin.AddThemeConstantOverride("margin_right", 40);
		margin.AddThemeConstantOverride("margin_top", 28);
		margin.AddThemeConstantOverride("margin_bottom", 28);
		panel.AddChild(margin);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 14);
		margin.AddChild(column);

		var title = new Label { Text = "SAVE TO WHICH FILE?", HorizontalAlignment = HorizontalAlignment.Center };
		title.AddThemeFontSizeOverride("font_size", 36);
		column.AddChild(title);

		for (var i = 0; i < SaveGame.SlotCount; i++)
		{
			var slot = i + 1;
			var button = new Button { CustomMinimumSize = new Vector2(640f, 64f) };
			button.Pressed += () => on_slot_pressed(slot);
			column.AddChild(button);
			slot_buttons[i] = button;
		}

		var cancel = new Button
		{
			Text = "Cancel",
			CustomMinimumSize = new Vector2(300f, 56f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
		};
		cancel.Pressed += () => finish(0);
		column.AddChild(cancel);
	}

	private void refresh()
	{
		for (var i = 0; i < SaveGame.SlotCount; i++)
		{
			var slot = i + 1;
			var info = SaveGame.ReadSlot(slot);
			var text = info == null
				? $"FILE {slot}    - Empty -"
				: $"FILE {slot}    Lv {info.level}    {info.area}    {SaveGame.FormatTime(info.play_seconds)}";

			if (overwrite_armed == slot)
				text = $"FILE {slot}    Overwrite? Press again";
			else if (slot == SaveGame.CurrentSlot)
				text += "    (current)";

			slot_buttons[i].Text = text;
		}
	}

	private void on_slot_pressed(int slot)
	{
		// Saving over a different file that has a save needs a second press.
		var needs_confirm = slot != SaveGame.CurrentSlot && SaveGame.SlotExists(slot);
		if (needs_confirm && overwrite_armed != slot)
		{
			overwrite_armed = slot;
			refresh();
			return;
		}

		finish(slot);
	}

	private void finish(int slot)
	{
		if (done)
			return;

		done = true;
		GetTree().Paused = false;
		EmitSignal(SignalName.Chosen, slot);
		QueueFree();
	}
}
