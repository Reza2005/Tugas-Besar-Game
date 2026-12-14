using Godot;

// The chest beside the old man's house. It is his reward for his quest (reach
// Objectives.TargetLevel). Before that, trying to open it plays a short scene: the knight
// freezes, a "!" pops over the old man, he walks over and scolds the knight, then walks back.
// After the first time on a visit he only shouts from where he stands.
// Once the knight has the level, the chest still stays shut: the old man opens it himself
// and gives it away when the knight talks to him (OldManNpc). Until then he shouts
// "talk to me first".
[Tool]
public partial class OldMansChest : Chest
{
	[Export] public NodePath old_man_path { get; set; } = "../OldMan";

	[Export(PropertyHint.MultilineText)] public string scold_text { get; set; } =
		"OLD MAN: Hey! Hands off my chest, young knight!\n\n"
		+ "That isn't yours... not yet.\n\n"
		+ "Grow stronger first. Come back when you've reached level 4, and then we'll talk.";

	[Export(PropertyHint.MultilineText)] public string scold_again_text { get; set; } =
		"OLD MAN: I can see you from here, you know!\n\n"
		+ "Not until you're stronger.";

	[Export(PropertyHint.MultilineText)] public string talk_first_text { get; set; } =
		"OLD MAN: Not so fast, young knight!\n\n"
		+ "Come and talk to me first. That chest isn't going anywhere.";

	private const float WalkSpeed = 45f;
	// How far below the knight the old man stops.
	private const float StopDistance = 20f;

	private bool in_scene;
	private bool scolded_this_visit;

	protected override bool try_open(PlayerCombat player)
	{
		if (in_scene)
			return false;

		if (player.level >= Objectives.TargetLevel)
			shout_talk_first(player);
		else
			play_scold(player);
		return false;
	}

	// He stays where he is and calls the knight over.
	private void shout_talk_first(PlayerCombat player)
	{
		var knight = player.GetParent<Node2D>();
		var old_man = GetNodeOrNull<Node2D>(old_man_path);
		in_scene = true;
		AudioManager.Instance?.PlayTalkMusic();
		knight.SetPhysicsProcess(false);
		if (knight is CharacterBody2D character)
			character.Velocity = Vector2.Zero;

		if (old_man != null)
		{
			pop_exclamation(old_man);
			(old_man as OldManNpc)?.FaceToward(knight.GlobalPosition);
		}
		say(talk_first_text, () =>
		{
			(old_man as OldManNpc)?.FaceDown();
			finish(knight);
		});
	}

	private void play_scold(PlayerCombat player)
	{
		var knight = player.GetParent<Node2D>();
		var old_man = GetNodeOrNull<Node2D>(old_man_path);
		in_scene = true;
		// He is talking, so his talk song plays (see OldManNpc).
		AudioManager.Instance?.PlayTalkMusic();

		// The knight stands still for the whole scene (his AnimationTree switches to idle).
		knight.SetPhysicsProcess(false);
		if (knight is CharacterBody2D character)
			character.Velocity = Vector2.Zero;

		if (old_man == null)
		{
			say(scold_text, () => finish(knight));
			return;
		}

		var walk = !scolded_this_visit;
		scolded_this_visit = true;
		var home = old_man.GlobalPosition;

		// While he walks, he doesn't block the knight and doesn't offer "talk".
		var old_body = old_man.GetNodeOrNull<CollisionObject2D>("Body");
		var body_layer = old_body?.CollisionLayer ?? 0;
		if (old_body != null)
			old_body.CollisionLayer = 0;
		if (old_man is Area2D area)
			area.SetDeferred(Area2D.PropertyName.Monitoring, false);

		var tween = CreateTween();
		tween.TweenCallback(Callable.From(() => pop_exclamation(old_man)));
		tween.TweenInterval(0.6);

		Vector2 spot = home;
		if (walk)
		{
			// Stop just below the knight: the chest stands against the house, so a spot to the
			// left would put him inside its wall.
			spot = knight.GlobalPosition + new Vector2(0f, StopDistance);
			tween.TweenProperty(old_man, "global_position", spot, home.DistanceTo(spot) / WalkSpeed);
		}

		// He looks at the knight while he scolds (his sprite plays the walk on its own).
		var npc = old_man as OldManNpc;
		tween.TweenCallback(Callable.From(() => npc?.FaceToward(knight.GlobalPosition)));

		tween.TweenCallback(Callable.From(() => say(walk ? scold_text : scold_again_text, () =>
		{
			var back = CreateTween();
			if (walk)
				back.TweenProperty(old_man, "global_position", home, home.DistanceTo(spot) / WalkSpeed);
			back.TweenCallback(Callable.From(() =>
			{
				npc?.FaceDown();
				if (old_body != null)
					old_body.CollisionLayer = body_layer;
				if (old_man is Area2D a)
					a.Monitoring = true;
				finish(knight);
			}));
		})));
	}

	// Shows the text in the chest's box and calls then() once it is closed.
	private void say(string text, System.Action then)
	{
		void on_closed()
		{
			box.Closed -= on_closed;
			box.voice = TalkVoice.Plain;
			then();
		}
		box.Closed += on_closed;
		// The scold is the old man talking; the chest's own messages stay plain.
		box.voice = TalkVoice.OldMan;
		box.ShowText(text);
	}

	private void finish(Node2D knight)
	{
		knight.SetPhysicsProcess(true);
		in_scene = false;
		AudioManager.Instance?.StopTalkMusic();
	}

	// A "!" that pops up over the old man's head and fades.
	private static void pop_exclamation(Node2D old_man)
	{
		var mark = new Label
		{
			Text = "!",
			ZIndex = 20,
			HorizontalAlignment = HorizontalAlignment.Center,
			Position = new Vector2(-10f, -34f),
			Size = new Vector2(80f, 40f),
			Scale = new Vector2(0.25f, 0.25f)
		};
		mark.AddThemeFontSizeOverride("font_size", 36);
		mark.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.3f));
		mark.AddThemeColorOverride("font_outline_color", Colors.Black);
		mark.AddThemeConstantOverride("outline_size", 10);
		old_man.AddChild(mark);

		var tween = mark.CreateTween();
		tween.TweenProperty(mark, "position:y", -38f, 0.12).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(mark, "position:y", -34f, 0.12).SetEase(Tween.EaseType.In);
		tween.TweenInterval(0.9);
		tween.TweenProperty(mark, "modulate:a", 0f, 0.3);
		tween.TweenCallback(Callable.From(mark.QueueFree));
	}
}
