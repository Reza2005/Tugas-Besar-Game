using Godot;

public partial class ItemPickup : AnimatableBody2D
{
	[Export] public EnemyData monster_data { get; set; }

	public override void _Ready()
	{
		GetNode<Area2D>("Area2D").BodyEntered += _on_detection_area_body_entered;
	}

	private void _on_detection_area_body_entered(Node2D body)
	{
		if (body.IsInGroup("Player"))
		{
			AudioManager.Instance?.PlaySfx("coin");
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Victory_Screen.tscn");
		}
	}
}
