using Godot;

// The play summary shown on the Game Over and THE END screens: time played, enemies
// defeated, level and total XP.
//
// It lives here, in a static class, and not on the knight, so it survives the knight being
// removed when he dies or the scene changes. Enemies defeated and time played are stored in
// the save file (see SaveGame), so they count for the whole file, like level and XP.
public static class RunStats
{
	// Beaten enemies in this save file. Set when a file is loaded or a new game starts.
	public static int EnemiesDefeated { get; set; }

	// The knight's numbers the last time he left a scene (death, a door, the ending).
	public static int Level { get; private set; } = 1;
	public static int TotalXp { get; private set; }
	public static double PlaySeconds { get; private set; }

	// Called by PlayerCombat when the knight leaves the scene.
	public static void Capture(PlayerCombat player)
	{
		Level = player.level;
		TotalXp = TotalXpFor(player.level, player.xp);
		PlaySeconds = SaveGame.PlaySeconds;
	}

	// Level L needs 20 * L XP to reach L + 1, so reaching level L took 20 * (1 + ... + (L - 1)).
	public static int TotalXpFor(int level, int xp) => 10 * level * (level - 1) + xp;

	public static string Summary() =>
		$"Time played {SaveGame.FormatTime(PlaySeconds)}    Enemies defeated {EnemiesDefeated}\n" +
		$"Level {Level}    Total XP {TotalXp}";
}
