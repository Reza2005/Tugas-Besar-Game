using Godot;

public partial class PlayerController : CharacterBody2D
{
	private const float WALK_SPEED = 65.0f;
	private const float SPRINT_SPEED = 135.0f;
	private AnimatedSprite2D sprite;

	public override void _Ready() => sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");

	public override void _PhysicsProcess(double delta)
	{
		var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
		var moving = !direction.IsZeroApprox();
		var sprinting = moving && Input.IsActionPressed("sprint");

		if (direction.X < 0)
			sprite.FlipH = true;
		else if (direction.X > 0)
			sprite.FlipH = false;

		Velocity = direction * (sprinting ? SPRINT_SPEED : WALK_SPEED);
		var animation_name = sprinting ? "sprintanim" : moving ? "walkanim" : "idle";
		if (sprite.Animation != animation_name)
			sprite.Play(animation_name);

		MoveAndSlide();
	}
}
