using Godot;

public partial class MainMenuLegacy : Node2D
{
	public void _on_start_pressed() => GetTree().ChangeSceneToFile("res://scenes/Game.tscn");
	public void _on_options_pressed() { }
	public void _on_quit_pressed() => GetTree().Quit();
}
