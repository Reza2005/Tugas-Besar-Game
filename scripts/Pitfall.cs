using Godot;

// A hole in the ground. Walking onto it makes the player fall through to target_map
// (a lower level), landing at the Marker2D named target_spawn with a landing animation.
public partial class Pitfall : Area2D
{
	[Export(PropertyHint.File, "*.tscn")] public string target_map { get; set; } = "";
	[Export] public string target_spawn { get; set; } = "";

	private const double SinkSeconds = 0.7;
	private const float DropHeight = 60f;

	private bool falling;

	public override void _Ready() => BodyEntered += on_body_entered;

	private void on_body_entered(Node2D body)
	{
		if (falling || target_map == "")
			return;

		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null || player.in_battle)
			return;

		falling = true;

		// Take away control while falling.
		body.SetPhysicsProcess(false);
		if (body is CharacterBody2D character)
			character.Velocity = Vector2.Zero;

		// With physics off, the knight's AnimationTree switches to idle by itself.
		var sprite = body.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		AudioManager.Instance?.PlayStream(SfxSynth.FallWhistle());

		// Slide to the middle of the hole, then sink into it: spinning, shrinking and going dark.
		var tween = CreateTween();
		tween.TweenProperty(body, "global_position", GlobalPosition, 0.15);
		if (sprite != null)
		{
			tween.TweenProperty(sprite, "position", Vector2.Zero, SinkSeconds)
				.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			tween.Parallel().TweenProperty(sprite, "scale", Vector2.Zero, SinkSeconds)
				.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			tween.Parallel().TweenProperty(sprite, "rotation", Mathf.Tau * 2f, SinkSeconds);
			tween.Parallel().TweenProperty(sprite, "modulate", new Color(0.15f, 0.15f, 0.15f), SinkSeconds);
		}
		tween.TweenInterval(0.3);
		tween.TweenCallback(Callable.From(() =>
		{
			// A fall always leaves the knight with 1 HP.
			player.currentHP = 1;
			SaveGame.Travel(GetTree(), player, target_map, target_spawn, "fall");
		}));
	}

	// The other half, in the map below: the player drops in from above, hits the ground
	// with a thud and a squash, the camera shakes, and then control comes back.
	public static void PlayLanding(Node2D body)
	{
		var sprite = body.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		if (sprite == null)
			return;

		body.SetPhysicsProcess(false);
		var rest_position = sprite.Position;
		sprite.Position = rest_position + new Vector2(0f, -DropHeight);

		var tween = body.CreateTween();
		tween.TweenProperty(sprite, "position", rest_position, 0.45)
			.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		tween.TweenCallback(Callable.From(() =>
		{
			AudioManager.Instance?.PlayStream(SfxSynth.Thud());
			shake_camera(body);
		}));
		tween.TweenProperty(sprite, "scale", new Vector2(1.35f, 0.65f), 0.06);
		tween.TweenCallback(Callable.From(() =>
		{
			AudioManager.Instance?.PlaySfx("hurt");
			flash_red(sprite);
		}));
		tween.TweenProperty(sprite, "scale", Vector2.One, 0.25)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		tween.TweenCallback(Callable.From(() => body.SetPhysicsProcess(true)));
	}

	// Same red flash as getting hit in battle, twice.
	private static void flash_red(CanvasItem sprite)
	{
		var tween = sprite.CreateTween();
		for (var i = 0; i < 2; i++)
		{
			tween.TweenProperty(sprite, "modulate", new Color(1f, 0.35f, 0.35f), 0.08);
			tween.TweenProperty(sprite, "modulate", Colors.White, 0.2);
		}
	}

	private static void shake_camera(Node2D body)
	{
		var camera = body.GetNodeOrNull<Camera2D>("Camera2D");
		if (camera == null)
			return;

		var tween = camera.CreateTween();
		tween.TweenProperty(camera, "offset", new Vector2(3f, 2f), 0.04);
		tween.TweenProperty(camera, "offset", new Vector2(-3f, -1f), 0.04);
		tween.TweenProperty(camera, "offset", new Vector2(2f, -2f), 0.04);
		tween.TweenProperty(camera, "offset", new Vector2(-1f, 1f), 0.04);
		tween.TweenProperty(camera, "offset", Vector2.Zero, 0.04);
	}
}
