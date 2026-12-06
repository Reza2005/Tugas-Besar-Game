using Godot;

// The old villager near the start. Talks like a Sign (stand next to him, press E, read page by
// page) but is drawn as a small old man with a white beard and a cane. There is no villager
// sprite in the assets, so he is drawn in code; [Tool] shows him in the editor.
[Tool]
public partial class OldManNpc : Sign
{
	// What he says once the knight reached the level of his quest (Objectives.TargetLevel):
	// the chest beside his house is the reward.
	[Export(PropertyHint.MultilineText)] public string quest_done_text { get; set; } =
		"Look at you! You've grown strong, knight. I can see it.\n\n"
		+ "That chest beside my house... it's yours now. You've earned it.\n\n"
		+ "They say the key sleeps under the earth, with a king who has forgotten his name.";

	protected override string text_for(PlayerCombat player)
	{
		if (player != null && player.level >= Objectives.TargetLevel && quest_done_text != "")
			return quest_done_text;
		return text;
	}

	// Talking to him is the first objective. His talk has its own song.
	protected override void on_read()
	{
		SaveGame.SetFlag(Objectives.TalkedToOldManFlag);
		AudioManager.Instance?.PlayTalkMusic();
	}

	protected override void on_closed() => AudioManager.Instance?.StopTalkMusic();

	public override void _Draw()
	{
		var robe = new Color(0.42f, 0.29f, 0.2f);
		var robe_dark = new Color(0.29f, 0.19f, 0.12f);
		var skin = new Color(0.93f, 0.76f, 0.6f);
		var white = new Color(0.93f, 0.93f, 0.9f);
		var dark = new Color(0.1f, 0.08f, 0.08f);
		var wood = new Color(0.55f, 0.38f, 0.2f);

		// Feet at y = 0.
		DrawRect(new Rect2(-4f, -1f, 3f, 1f), dark);
		DrawRect(new Rect2(1f, -1f, 3f, 1f), dark);
		DrawRect(new Rect2(-5f, -10f, 10f, 9f), robe);
		DrawRect(new Rect2(-5f, -10f, 1f, 9f), robe_dark);
		DrawRect(new Rect2(-5f, -6f, 10f, 1f), robe_dark);

		DrawRect(new Rect2(-3f, -16f, 6f, 6f), skin);
		DrawRect(new Rect2(-3f, -17f, 6f, 2f), white);
		DrawRect(new Rect2(-4f, -16f, 1f, 3f), white);
		DrawRect(new Rect2(3f, -16f, 1f, 3f), white);
		DrawRect(new Rect2(-3f, -12f, 6f, 4f), white);
		DrawRect(new Rect2(-2f, -14f, 1f, 1f), dark);
		DrawRect(new Rect2(1f, -14f, 1f, 1f), dark);

		DrawRect(new Rect2(6f, -12f, 1f, 12f), wood);
		DrawRect(new Rect2(5f, -13f, 2f, 1f), wood);
		DrawRect(new Rect2(5f, -8f, 1f, 2f), skin);
	}
}
