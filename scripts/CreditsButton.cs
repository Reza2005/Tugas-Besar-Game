using Godot;

// Title screen button that shows the credits (Credits.tscn goes back to the title when done).
public partial class CreditsButton : Button
{
	public void _on_pressed() => GetTree().ChangeSceneToFile("res://scenes/Credits.tscn");
}
