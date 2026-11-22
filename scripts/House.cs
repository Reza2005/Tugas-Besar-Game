using Godot;

public partial class House : StaticBody2D
{
	public override void _Ready()
	{
		GetNode<AnimatedSprite2D>("AnimatedSprite2D").Play("house1");
	}
}
