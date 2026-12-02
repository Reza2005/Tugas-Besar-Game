using Godot;

// File select screen with three save files, like a classic J-RPG.
// Picking a file with a save continues it; picking an empty file starts a new game in it.
// Erase asks once more ("Sure?") before deleting a file.
// The background comes from the scene; the rest of the UI is built here in code.
public partial class FileSelectMenu : Control
{
	private const string TitleScenePath = "res://scenes/Title_Screen.tscn";

	private readonly Button[] slot_buttons = new Button[SaveGame.SlotCount];
	private readonly Button[] erase_buttons = new Button[SaveGame.SlotCount];

	// The file whose Erase button is showing "Sure?" (0 = none).
	private int erase_armed;

	public override void _Ready()
	{
		build_ui();
		refresh();
		slot_buttons[0].GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		go_back();
	}

	private void build_ui()
	{
		var center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(center);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 16);
		center.AddChild(column);

		var title = new Label { Text = "SELECT A FILE", HorizontalAlignment = HorizontalAlignment.Center };
		title.AddThemeFontSizeOverride("font_size", 40);
		column.AddChild(title);

		for (var i = 0; i < SaveGame.SlotCount; i++)
		{
			var slot = i + 1;

			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 12);
			column.AddChild(row);

			var slot_button = new Button { CustomMinimumSize = new Vector2(640f, 80f) };
			slot_button.Pressed += () => on_slot_pressed(slot);
			row.AddChild(slot_button);
			slot_buttons[i] = slot_button;

			var erase_button = new Button { CustomMinimumSize = new Vector2(160f, 80f) };
			erase_button.Pressed += () => on_erase_pressed(slot);
			row.AddChild(erase_button);
			erase_buttons[i] = erase_button;
		}

		var back = new Button
		{
			Text = "Back",
			CustomMinimumSize = new Vector2(300f, 64f),
			SizeFlagsHorizontal = SizeFlags.ShrinkCenter
		};
		back.Pressed += go_back;
		column.AddChild(back);
	}

	private void refresh()
	{
		for (var i = 0; i < SaveGame.SlotCount; i++)
		{
			var slot = i + 1;
			var info = SaveGame.ReadSlot(slot);

			slot_buttons[i].Text = info == null
				? $"FILE {slot}    - New Game -"
				: $"FILE {slot}    Lv {info.level}    {info.area}    {SaveGame.FormatTime(info.play_seconds)}";

			// An empty file has nothing to erase. The button stays invisible instead of
			// being removed, so all rows keep the same width.
			var has_save = info != null;
			erase_buttons[i].Text = erase_armed == slot ? "Sure?" : "Erase";
			erase_buttons[i].Disabled = !has_save;
			erase_buttons[i].FocusMode = has_save ? FocusModeEnum.All : FocusModeEnum.None;
			erase_buttons[i].Modulate = has_save ? Colors.White : Colors.Transparent;
		}
	}

	private void on_slot_pressed(int slot)
	{
		erase_armed = 0;
		SaveGame.LoadSlot(GetTree(), slot);
	}

	private void on_erase_pressed(int slot)
	{
		if (erase_armed != slot)
		{
			erase_armed = slot;
			refresh();
			return;
		}

		erase_armed = 0;
		SaveGame.Erase(slot);
		refresh();
		slot_buttons[slot - 1].GrabFocus();
	}

	private void go_back() => GetTree().ChangeSceneToFile(TitleScenePath);
}
