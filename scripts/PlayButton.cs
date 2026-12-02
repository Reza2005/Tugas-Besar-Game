using Godot;

// Title screen (Play): opens the file select screen.
// Game Over and Victory (Play Again?): reload the current file from its last save.
public partial class PlayButton : Button
{
	private const string FileSelectScenePath = "res://scenes/File_Select.tscn";

	// On for the title screen's button only.
	[Export] public bool opens_file_select { get; set; }

	public void _on_pressed()
	{
		if (opens_file_select)
			GetTree().ChangeSceneToFile(FileSelectScenePath);
		else
			SaveGame.Continue(GetTree());
	}
}
