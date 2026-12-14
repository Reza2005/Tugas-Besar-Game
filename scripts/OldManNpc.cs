using System;
using Godot;

// The old villager near the start. Talks like a Sign (stand next to him, press E, read page by
// page). His look is the "Sprite" child: assets/sprites/old_man_sheet.png, 5 columns (stand +
// 4 walk frames) by 4 rows (down, up, left, right).
// Standing, he only faces up or down (towards whoever he talks to); left and right are only
// used while he walks. He walks whenever something moves him (his scenes tween his position),
// so the walk frames play on their own.
//
// His part of the story, in order:
//   1. "text": the first talk. Grow to Objectives.TargetLevel.
//   2. At that level: he walks to his chest, opens it for the knight and sends them under the
//      earth for the key of the old iron door ("bring it to me first").
//   3. With the key: he asks for it (a Yes/No choice).
//      Keep it -> he tells the knight to open the door (the canon ending, THE END in the Old Cave).
//      Give it -> only one can leave through that door: he takes the key and goes, and the knight
//      stays behind to keep the woods until the next knight comes (TheEnd.KnightStayed).
[Tool]
public partial class OldManNpc : Sign
{
	// Flags of his story (saved with the file like every world flag).
	public const string ChestGivenFlag = "old_man_chest";
	public const string KeyFlag = "cave_key";
	public const string KeyKeptFlag = "kept_cave_key";

	[Export] public NodePath chest_path { get; set; } = "../OldMansChest";

	// 2. At the quest level, before he walks to the chest.
	[Export(PropertyHint.MultilineText)] public string chest_intro_text { get; set; } =
		"Look at you! You've grown strong, knight. I can see it.\n\n"
		+ "Come with me. I promised you something.";

	// 2. After the chest: the new quest, for a knight who hasn't been under the earth yet.
	[Export(PropertyHint.MultilineText)] public string cave_quest_text { get; set; } =
		"That gear was mine, a long time ago. Yes, I was a knight once. "
		+ "I came out of that same cave at the top of the woods.\n\n"
		+ "Now, would you do something for an old man? There is a key somewhere under the earth.\n\n"
		+ "Could you find it for me? And when you have it... bring it to me first.";

	// The same quest for a knight who already went under the earth before reaching the level.
	[Export(PropertyHint.MultilineText)] public string cave_quest_visited_text { get; set; } =
		"That gear was mine, a long time ago. Yes, I was a knight once. "
		+ "I came out of that same cave at the top of the woods.\n\n"
		+ "Hm. You've already been under the earth, haven't you? I can smell the cave on you.\n\n"
		+ "Then you can go back down. There is a key somewhere down there. "
		+ "Could you find it for me? And when you have it... bring it to me first.";

	// Talking to him again while the key is still underground.
	[Export(PropertyHint.MultilineText)] public string quest_reminder_text { get; set; } =
		"Have you found the key yet? It is somewhere under the earth.\n\n"
		+ "Take your time, knight. Rest by the fire when you're hurt... I'll be right here waiting for you.";

	// 3. With the key. The last page is the question (keep it one line).
	[Export(PropertyHint.MultilineText)] public string key_ask_text { get; set; } =
		"That key... so the forgotten king gave it to you.\n\n"
		+ "I waited for him to wake for a long, long time. He never did. Not for me.\n\n"
		+ "Listen, knight. That door lets out only one, each time the sun comes back. "
		+ "The one who stays keeps these woods until the next knight comes.\n\n"
		+ "I have kept them long enough.\n\n"
		+ "Will you give me the key?";

	[Export] public string give_option { get; set; } = "Give him the key";
	[Export] public string keep_option { get; set; } = "Keep it";

	// Asked after either option, before it counts (keep it one line). No goes back to the question.
	[Export] public string confirm_text { get; set; } = "Are you sure? You can't take this back.";
	[Export] public string confirm_yes { get; set; } = "Yes";
	[Export] public string confirm_no { get; set; } = "No";

	[Export(PropertyHint.MultilineText)] public string key_kept_text { get; set; } =
		"...I see. I would have done the same, once.\n\n"
		+ "Then go. Open the door yourself, and don't look back.";

	// Talking to him again after keeping the key.
	[Export(PropertyHint.MultilineText)] public string door_waiting_text { get; set; } =
		"The door is waiting for you, knight. Go on.";

	[Export(PropertyHint.MultilineText)] public string key_given_text { get; set; } =
		"Thank you, knight. Truly.\n\n"
		+ "I came out of that cave once, just like you. The old man who lived here asked me for my key.\n\n"
		+ "I said yes. Just like you did.\n\n"
		+ "Keep the campfire lit. When the sun comes back, another knight will come.\n\n"
		+ "And then it will be your turn to ask.";

	// Where he walks when he leaves with the key (global points, in order): out through the gap
	// in the bottom fence of his yard, right along the outside of the fence and past the big
	// rock, up to the cave at the top of the woods, and into its mouth (the SealedCaveDoor).
	// He fades out over the last two legs, as he steps into the cave.
	[Export] public Vector2[] leave_path { get; set; } =
	{
		new(-400f, -76f),
		new(-400f, -20f),
		new(-240f, -20f),
		new(-240f, -165f),
		new(-195f, -165f),
		new(-195f, -192f)
	};

	private const string EndScenePath = "res://scenes/the_end.tscn";
	private const float WalkSpeed = 45f;
	// Where he stands to open the chest: this far below it.
	private const float ChestFrontDistance = 18f;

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
	// True while one of his scenes plays (the knight can't move, E doesn't start a new talk).
	private bool in_scene;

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

		// No "E: talk" while he is busy with a scene (or walking past the knight).
		if (in_scene && prompt != null)
			prompt.Visible = false;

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

	protected override void talk(PlayerCombat player)
	{
		if (in_scene)
			return;

		talking_to = player;
		var chest = GetNodeOrNull<Chest>(chest_path);
		if (player.level >= Objectives.TargetLevel && !SaveGame.HasFlag(ChestGivenFlag) && chest != null)
			play_chest_scene(player, chest);
		else if (SaveGame.HasFlag(KeyFlag) && !SaveGame.HasFlag(KeyKeptFlag))
			play_key_scene(player);
		else
			base.talk(player);
	}

	// A normal talk: what he says depends on how far the story is.
	protected override string text_for(PlayerCombat player)
	{
		if (SaveGame.HasFlag(KeyKeptFlag))
			return door_waiting_text;
		if (SaveGame.HasFlag(ChestGivenFlag))
			return quest_reminder_text;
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
		// In a scene, each line moves the scene on by itself (see say).
		if (in_scene)
			return;
		AudioManager.Instance?.StopTalkMusic();
		FaceDown();
	}

	// ---- scenes ----------------------------------------------------------------------------

	// He walks to his chest, opens it for the knight, gives the cave quest and walks back.
	private void play_chest_scene(PlayerCombat player, Chest chest)
	{
		var knight = begin_scene(player);
		var home = GlobalPosition;
		var corner = new Vector2(chest.GlobalPosition.X, home.Y);
		var front = chest.GlobalPosition + new Vector2(0f, ChestFrontDistance);

		say(chest_intro_text, () =>
		{
			var body_layer = set_solid(0);
			var tween = CreateTween();
			walk_to(tween, home, corner);
			walk_to(tween, corner, front);
			tween.TweenCallback(Callable.From(() =>
			{
				standing_facing = Facing.Up;
				chest.OpenFor(player, () =>
				{
					FaceToward(knight.GlobalPosition);
					var quest = SaveGame.HasFlag(Objectives.VisitedCave1Flag) ? cave_quest_visited_text : cave_quest_text;
					say(quest, () =>
					{
						var back = CreateTween();
						walk_to(back, front, corner);
						walk_to(back, corner, home);
						back.TweenCallback(Callable.From(() =>
						{
							set_solid(body_layer);
							end_scene(knight);
						}));
					});
				});
			}));
		});
	}

	// He asks for the key: keep it (the canon way) or give it to him (the other ending).
	private void play_key_scene(PlayerCombat player)
	{
		var knight = begin_scene(player);
		ask_for_key(knight, key_ask_text);
	}

	// Shows the question (the whole speech the first time, only its last page after a "No"),
	// then "Are you sure?" for the picked option.
	private void ask_for_key(Node2D knight, string text)
	{
		box.ShowChoice(text, new[] { give_option, keep_option }, chosen =>
		{
			// The confirmation is the game asking, not him: plain blips.
			box.voice = TalkVoice.Plain;
			box.ShowChoice(confirm_text, new[] { confirm_yes, confirm_no }, sure =>
			{
				box.voice = TalkVoice.OldMan;
				if (sure != 0)
				{
					ask_for_key(knight, last_page(key_ask_text));
					return;
				}

				if (chosen == 0)
				{
					say(key_given_text, () => leave_with_key(knight));
					return;
				}

				SaveGame.SetFlag(KeyKeptFlag);
				say(key_kept_text, () => end_scene(knight));
			});
		});
	}

	// The last page of a text (pages are split by empty lines).
	private static string last_page(string text)
	{
		var pages = text.Split("\n\n");
		return pages[pages.Length - 1];
	}

	// The other ending: he walks off toward the cave and fades away, the screen goes dark, and
	// THE END tells the knight's side of it.
	private void leave_with_key(Node2D knight)
	{
		set_solid(0);

		// Walks each point of leave_path in turn; the fade starts with the second-to-last leg.
		var fade_from = Math.Max(0, leave_path.Length - 2);
		var fade_time = 0f;
		for (var i = fade_from; i < leave_path.Length; i++)
			fade_time += (i == 0 ? GlobalPosition : leave_path[i - 1]).DistanceTo(leave_path[i]) / WalkSpeed;

		var tween = CreateTween();
		var from = GlobalPosition;
		for (var i = 0; i < leave_path.Length; i++)
		{
			if (i == fade_from)
				tween.TweenCallback(Callable.From(() =>
					CreateTween().TweenProperty(this, "modulate:a", 0.0, Math.Max(0.3f, fade_time))));
			walk_to(tween, from, leave_path[i]);
			from = leave_path[i];
		}
		tween.TweenCallback(Callable.From(() => AudioManager.Instance?.StopTalkMusic()));
		tween.TweenInterval(1.0);
		tween.TweenCallback(Callable.From(() => fade_to_ending()));
	}

	private void fade_to_ending()
	{
		var layer = new CanvasLayer { Layer = 50 };
		var black = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
		black.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(black);
		GetTree().CurrentScene.AddChild(layer);

		var tree = GetTree();
		var tween = black.CreateTween();
		tween.TweenProperty(black, "color:a", 1.0, 2.5);
		tween.TweenInterval(0.8);
		tween.TweenCallback(Callable.From(() =>
		{
			TheEnd.KnightStayed = true;
			tree.ChangeSceneToFile(EndScenePath);
		}));
	}

	// Stops the knight for the scene and turns to them.
	private Node2D begin_scene(PlayerCombat player)
	{
		in_scene = true;
		SaveGame.SetFlag(Objectives.TalkedToOldManFlag);
		AudioManager.Instance?.PlayTalkMusic();

		var knight = player.GetParent<Node2D>();
		knight.SetPhysicsProcess(false);
		if (knight is CharacterBody2D character)
			character.Velocity = Vector2.Zero;
		FaceToward(knight.GlobalPosition);
		return knight;
	}

	private void end_scene(Node2D knight)
	{
		FaceDown();
		knight.SetPhysicsProcess(true);
		AudioManager.Instance?.StopTalkMusic();
		in_scene = false;
	}

	// Shows one line of a scene and calls then() once it is closed.
	private void say(string line, Action then)
	{
		void on_box_closed()
		{
			box.Closed -= on_box_closed;
			then();
		}
		box.Closed += on_box_closed;
		box.ShowText(line);
	}

	private void walk_to(Tween tween, Vector2 from, Vector2 to)
	{
		if (from.DistanceTo(to) > 0.5f)
			tween.TweenProperty(this, "global_position", to, from.DistanceTo(to) / WalkSpeed);
	}

	// While he walks around, the knight can pass through him. Returns the old layer.
	private uint set_solid(uint layer)
	{
		var body = GetNodeOrNull<CollisionObject2D>("Body");
		if (body == null)
			return 0;
		var old = body.CollisionLayer;
		body.CollisionLayer = layer;
		return old;
	}

	// The sprite draws him; this stops Sign from drawing its stone slab under him.
	public override void _Draw() { }
}
