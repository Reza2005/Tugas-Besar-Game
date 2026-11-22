using Godot;

public partial class MainMenu : Node
{
	public void _on_play_pressed() => GetTree().ChangeSceneToFile("res://scenes/world.tscn");
	public void _on_quit_pressed() => GetTree().Quit();
}
