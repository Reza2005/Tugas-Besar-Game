using Godot;

// The old villager near the start. Talks like a Sign (stand next to him, press E, read page by
// page). His look is the "Sprite" child: assets/sprites/old_man_sheet.png, 5 columns (stand +
// 4 walk frames) by 4 rows (down, up, left, right).
// Standing, he only faces up or down (towards whoever he talks to); left and right are only
// used while he walks. He walks whenever something moves him (the chest scold scene tweens
// his position), so the walk frames play on their own.
[Tool]
public partial class OldManNpc : Sign
{
	// What he says once the knight reached the level of his quest (Objectives.TargetLevel):
	// the chest beside his house is the reward.
	[Export(PropertyHint.MultilineText)] public string quest_done_text { get; set; } =
		"Look at you! You've grown strong, knight. I can see it.\n\n"
		+ "That chest beside my house... it's yours now. You've earned it.\n\n"
		+ "They say the key sleeps under the earth, with a king who has forgotten his name.";

	// Rows of the sprite sheet.
	private enum Facing { Down = 0, Up = 1, Left = 2, Right = 3 }
	private const int Columns = 5;
	private const float WalkFrameTime = 0.15f;
	// A frame without movement in the middle of a walk does not count as stopping.
	private const float StopDelay = 0.1f;
	// How long each half of his idle breathing lasts.
	private const float IdleFrameTime = 0.6f;
	// The knight must be this much higher before he looks up (beside him counts as below).
	private const float LookUpMargin = 4f;

	private Sprite2D sprite;
	private Facing standing_facing = Facing.Down;
	private Vector2 last_position;
	private float walk_time;
	private float still_time;
	private PlayerCombat talking_to;

	public override void _Ready()
	{
		base._Ready();
		sprite = GetNodeOrNull<Sprite2D>("Sprite");
		last_position = GlobalPosition;
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint() || sprite == null)
			return;

		var moved = GlobalPosition - last_position;
		last_position = GlobalPosition;
		if (moved.LengthSquared() > 0.0001f)
		{
			still_time = 0f;
			walk_time += (float)delta;
			var dir = Mathf.Abs(moved.X) > Mathf.Abs(moved.Y)
				? (moved.X < 0f ? Facing.Left : Facing.Right)
				: (moved.Y < 0f ? Facing.Up : Facing.Down);
			sprite.Frame = (int)dir * Columns + 1 + (int)(walk_time / WalkFrameTime) % 4;
			return;
		}

		still_time += (float)delta;
		if (still_time < StopDelay)
			return;
		walk_time = 0f;
		// Breathing: his body slowly rises 1 px and sinks again, feet planted. The raised pose
		// is the walk's "pass" frame (column 2), which for up/down keeps both feet on the ground.
		var raised = (int)((still_time - StopDelay) / IdleFrameTime) % 2 == 1;
		sprite.Frame = (int)standing_facing * Columns + (raised ? 2 : 0);
	}

	// Look up if the point is above him, otherwise down.
	public void FaceToward(Vector2 global_point) =>
		standing_facing = global_point.Y < GlobalPosition.Y - LookUpMargin ? Facing.Up : Facing.Down;

	public void FaceDown() => standing_facing = Facing.Down;

	protected override TalkVoice talk_voice => TalkVoice.OldMan;

	protected override string text_for(PlayerCombat player)
	{
		talking_to = player;
		if (player != null && player.level >= Objectives.TargetLevel && quest_done_text != "")
			return quest_done_text;
		return text;
	}

	// Talking to him is the first objective. His talk has its own song.
	protected override void on_read()
	{
		SaveGame.SetFlag(Objectives.TalkedToOldManFlag);
		AudioManager.Instance?.PlayTalkMusic();
		var knight = talking_to?.GetParent<Node2D>();
		if (knight != null)
			FaceToward(knight.GlobalPosition);
	}

	protected override void on_closed()
	{
		AudioManager.Instance?.StopTalkMusic();
		FaceDown();
	}

	// The sprite draws him; this stops Sign from drawing its stone slab under him.
	public override void _Draw() { }
}
