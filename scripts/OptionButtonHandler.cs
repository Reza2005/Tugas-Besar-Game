using Godot;

public partial class OptionButtonHandler : Button
{
	// Opens the options screen on top of whatever scene this button is in.
	public void _on_pressed()
	{
		var scene = GetTree().CurrentScene;
		if (scene == null || scene.GetNodeOrNull("OptionsLayer") != null)
			return;

		var layer = new CanvasLayer { Name = "OptionsLayer", Layer = 20 };
		var options = new OptionsMenu();
		options.Closed += layer.QueueFree;
		layer.AddChild(options);
		scene.AddChild(layer);
	}
}
