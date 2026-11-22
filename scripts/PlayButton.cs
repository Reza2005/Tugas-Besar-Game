using Godot;

public partial class PlayButton : Button
{
	public void _on_pressed() => GetTree().ChangeSceneToFile("res://scenes/Game.tscn");
}
