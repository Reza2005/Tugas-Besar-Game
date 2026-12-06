using Godot;

// Title screen button that shows the credits (Credits.tscn goes back to the title when done).
// Hidden until a save file has been played to THE END (see SaveGame.MarkFinished).
public partial class CreditsButton : Button
{
	public override void _Ready() => Visible = SaveGame.AnyFileFinished();

	public void _on_pressed() => GetTree().ChangeSceneToFile("res://scenes/Credits.tscn");
}
