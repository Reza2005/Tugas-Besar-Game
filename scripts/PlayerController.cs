using Godot;

public partial class PlayerController : CharacterBody2D
{
	private const float WALK_SPEED = 65.0f;
	private const float SPRINT_SPEED = 135.0f;

	// Animation thresholds on speed / WALK_SPEED (walking = 1, sprinting about 2).
	// Each switch uses two thresholds, so the clip doesn't flicker when the speed sits right at one.
	private const float StartWalking = 0.1f;
	private const float StopWalking = 0.05f;
	private const float StartSprinting = 1.5f;
	private const float StopSprinting = 1.3f;

	private AnimatedSprite2D sprite;
	private AnimationTree animation_tree;
	private bool anim_moving;
	private bool anim_sprinting;

	public override void _Ready()
	{
		sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		animation_tree = GetNodeOrNull<AnimationTree>("AnimationTree");
	}

	public override void _PhysicsProcess(double delta)
	{
		var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
		var moving = !direction.IsZeroApprox();
		var sprinting = moving && Input.IsActionPressed("sprint");

		// Face the way the knight walks (the sprite looks right by default).
		if (direction.X < 0)
			sprite.FlipH = true;
		else if (direction.X > 0)
			sprite.FlipH = false;

		Velocity = direction * (sprinting ? SPRINT_SPEED : WALK_SPEED);
		MoveAndSlide();
	}

	// The AnimationTree's state machine (idle / walk / sprint) picks the clip; this only sets
	// its parameters, every frame. It runs in _Process, not _PhysicsProcess, because cutscenes
	// (a fall, the old man walking over) turn physics off, and then the knight should stand idle.
	public override void _Process(double delta)
	{
		if (animation_tree == null)
			return;

		var speed = IsPhysicsProcessing() ? Velocity.Length() / WALK_SPEED : 0f;
		var was = anim_sprinting ? "sprint" : anim_moving ? "walk" : "idle";
		anim_moving = anim_moving ? speed > StopWalking : speed > StartWalking;
		anim_sprinting = anim_moving && (anim_sprinting ? speed > StopSprinting : speed > StartSprinting);
		var now = anim_sprinting ? "sprint" : anim_moving ? "walk" : "idle";
		if (now != was)
			GD.Print($"[Knight] animation {was} -> {now} (speed {speed:0.00})");
		// Exactly one condition is true, so only one transition can fire.
		animation_tree.Set("parameters/conditions/idle", !anim_moving);
		animation_tree.Set("parameters/conditions/walking", anim_moving && !anim_sprinting);
		animation_tree.Set("parameters/conditions/sprinting", anim_sprinting);
	}
}
