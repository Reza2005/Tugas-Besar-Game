using System.Collections.Generic;
using System.Linq;
using Godot;

// Save files 1-3 (like a classic J-RPG file select), plus carrying the player's progress
// from one map to the next.
//
// This is a plain static class, not an autoload, so it needs no entry in project.godot.
// Loading and travelling both work in two steps: this class stores the data in "pending"
// and changes the scene, then PlayerCombat picks the data up in its _Ready with TakePending().
//
// The game saves only when the player rests at a campfire. Starting a new game also writes
// a level 1 file straight away, so the chosen file is taken right from the start.
public static class SaveGame
{
	public const int SlotCount = 3;
	private const int SaveVersion = 2;

	// The map a new game starts on: the knight wakes up in the Old Cave
	// (where the Player node stands in that scene).
	public const string FirstMapPath = "res://scenes/old_cave.tscn";

	public class Data
	{
		public string map_path = FirstMapPath;
		public string area = "";
		public int level = 1;
		public int xp;
		public int hp; // 0 = full HP
		public double play_seconds;
		public int enemies_defeated;

		// Where the player appears: a saved position, or else a Marker2D in the map with this name.
		public Vector2 position;
		public bool use_position;
		public string spawn_name = "";

		// How the player arrives, e.g. "fall" through a pitfall (plays the landing animation).
		public string arrival = "";

		public string[] flags = System.Array.Empty<string>();
	}

	// Things that happened in the world, like a solved puzzle ("cave_1_switches").
	// Kept through doors, saved with the file at the campfire, cleared by a new game.
	private static readonly HashSet<string> world_flags = new();

	public static bool HasFlag(string name) => world_flags.Contains(name);

	// Fires the first time a flag is set, so things in the map can react straight away
	// (e.g. the King Slime rising when the puzzle is solved).
	public static event System.Action<string> FlagSet;

	public static void SetFlag(string name)
	{
		if (world_flags.Add(name))
			FlagSet?.Invoke(name);
	}

	// Set when the player reaches THE END. A file with it unlocks the credits on the title screen.
	public const string GameFinishedFlag = "game_finished";

	// Marks the file being played as finished. Only the flag is added to the file on disk;
	// the rest of it stays as it was at the last campfire.
	public static void MarkFinished()
	{
		SetFlag(GameFinishedFlag);

		var config = new ConfigFile();
		if (!SlotExists(CurrentSlot) || config.Load(path_for(CurrentSlot)) != Error.Ok)
			return;

		var flags = config.GetValue("world", "flags", System.Array.Empty<string>()).AsStringArray();
		if (flags.Contains(GameFinishedFlag))
			return;

		config.SetValue("world", "flags", flags.Append(GameFinishedFlag).ToArray());
		var error = config.Save(path_for(CurrentSlot));
		if (error != Error.Ok)
			GD.PushError($"Could not mark file {CurrentSlot} as finished: {error}");
	}

	// Which ending was reached last, from any file. Kept in its own small file, so the credits
	// on the title screen can show that ending's line.
	private const string LastEndingPath = "user://last_ending.cfg";

	public static void RecordEnding(bool knight_stayed)
	{
		var config = new ConfigFile();
		config.SetValue("ending", "knight_stayed", knight_stayed);
		var error = config.Save(LastEndingPath);
		if (error != Error.Ok)
			GD.PushError($"Could not save the last ending: {error}");
	}

	// True if the last ending reached was the one where the knight stayed behind.
	public static bool LastEndingKnightStayed()
	{
		var config = new ConfigFile();
		return config.Load(LastEndingPath) == Error.Ok
			&& config.GetValue("ending", "knight_stayed", false).AsBool();
	}

	// True if any of the save files has been played to THE END.
	public static bool AnyFileFinished()
	{
		for (var slot = 1; slot <= SlotCount; slot++)
		{
			var data = ReadSlot(slot);
			if (data != null && data.flags.Contains(GameFinishedFlag))
				return true;
		}
		return false;
	}

	// The file being played. Campfires save into it; Play Again reloads it.
	public static int CurrentSlot { get; private set; } = 1;

	// Name of the map the player is on, set by each map's WorldController. Shown on the file select screen.
	public static string CurrentArea { get; set; } = "";

	// Play time = time loaded from the file + time since this session started.
	private static double play_seconds_base;
	private static ulong play_started_ms;
	public static double PlaySeconds => play_seconds_base + (Time.GetTicksMsec() - play_started_ms) / 1000.0;

	// Filled before a scene change, emptied by the player once it has applied it.
	private static Data pending;

	private static string path_for(int slot) => $"user://save_{slot}.cfg";

	public static bool SlotExists(int slot) => FileAccess.FileExists(path_for(slot));

	// Saves into the file being played.
	public static bool Save(PlayerCombat player, Vector2 position, string map_path)
	{
		return SaveTo(CurrentSlot, player, position, map_path);
	}

	// Called by the campfire's file menu. The chosen file becomes the file being played,
	// so Play Again after a Game Over reloads it.
	public static bool SaveTo(int slot, PlayerCombat player, Vector2 position, string map_path)
	{
		CurrentSlot = slot;
		return write(slot, new Data
		{
			map_path = map_path,
			area = CurrentArea,
			level = player.level,
			xp = player.xp,
			hp = player.currentHP,
			play_seconds = PlaySeconds,
			enemies_defeated = RunStats.EnemiesDefeated,
			position = position,
			use_position = true,
			flags = world_flags.ToArray()
		});
	}

	// Reads a file for the file select screen. Returns null if the file is empty.
	public static Data ReadSlot(int slot)
	{
		var config = new ConfigFile();
		if (!SlotExists(slot) || config.Load(path_for(slot)) != Error.Ok)
			return null;

		var data = new Data
		{
			map_path = config.GetValue("save", "map", FirstMapPath).AsString(),
			area = config.GetValue("save", "area", "").AsString(),
			play_seconds = Mathf.Max(0.0, config.GetValue("save", "play_seconds", 0.0).AsDouble()),
			enemies_defeated = Mathf.Max(0, config.GetValue("save", "enemies_defeated", 0).AsInt32()),
			level = Mathf.Max(1, config.GetValue("player", "level", 1).AsInt32()),
			xp = Mathf.Max(0, config.GetValue("player", "xp", 0).AsInt32()),
			hp = config.GetValue("player", "hp", 0).AsInt32(),
			use_position = config.HasSectionKey("player", "position"),
			flags = config.GetValue("world", "flags", System.Array.Empty<string>()).AsStringArray()
		};
		if (data.use_position)
			data.position = config.GetValue("player", "position", Vector2.Zero).AsVector2();

		// A map that was renamed or removed falls back to the first map and its start position.
		if (!ResourceLoader.Exists(data.map_path))
		{
			data.map_path = FirstMapPath;
			data.use_position = false;
		}

		return data;
	}

	// Plays a file: continues it if it has a save, or starts a new game in it if it is empty.
	public static void LoadSlot(SceneTree tree, int slot)
	{
		CurrentSlot = slot;
		Continue(tree);
	}

	// Reloads the current file from its last save (Play Again on Game Over and Victory).
	public static void Continue(SceneTree tree)
	{
		var data = ReadSlot(CurrentSlot);
		if (data == null)
		{
			NewGame(tree, CurrentSlot);
			return;
		}

		pending = data;
		start_clock(data.play_seconds);
		RunStats.EnemiesDefeated = data.enemies_defeated;
		SlimeEnemy.ForgetAllDefeated();
		world_flags.Clear();
		world_flags.UnionWith(data.flags);
		tree.Paused = false;
		tree.ChangeSceneToFile(data.map_path);
	}

	// Starts at level 1 on the first map, in the given file.
	public static void NewGame(SceneTree tree, int slot)
	{
		CurrentSlot = slot;
		pending = null;
		start_clock(0.0);
		RunStats.EnemiesDefeated = 0;
		SlimeEnemy.ForgetAllDefeated();
		world_flags.Clear();
		write(slot, new Data { area = "Start" });
		tree.Paused = false;
		tree.ChangeSceneToFile(FirstMapPath);
	}

	// Goes to another map (e.g. through a door), keeping level, XP and HP.
	// The player appears at the Marker2D called spawn_name in the new map.
	public static void Travel(SceneTree tree, PlayerCombat player, string map_path, string spawn_name, string arrival = "")
	{
		pending = new Data
		{
			map_path = map_path,
			level = player.level,
			xp = player.xp,
			hp = player.currentHP,
			spawn_name = spawn_name,
			arrival = arrival
		};

		// Into another area (e.g. forest -> cave): black screen with a tip first.
		var from_map = tree.CurrentScene?.SceneFilePath ?? "";
		if (AreaTransition.ChangesArea(from_map, map_path))
			AreaTransition.Play(tree, () => tree.ChangeSceneToFile(map_path));
		else
			tree.ChangeSceneToFile(map_path);
	}

	public static void Erase(int slot)
	{
		if (SlotExists(slot))
			DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path_for(slot)));
	}

	// Returns the pending data once, then forgets it, so a later new game starts clean.
	public static Data TakePending()
	{
		var data = pending;
		pending = null;
		return data;
	}

	// 3725 seconds -> "1:02:05"
	public static string FormatTime(double seconds)
	{
		var total = (long)seconds;
		return $"{total / 3600}:{total / 60 % 60:00}:{total % 60:00}";
	}

	private static void start_clock(double seconds)
	{
		play_seconds_base = seconds;
		play_started_ms = Time.GetTicksMsec();
	}

	private static bool write(int slot, Data data)
	{
		var config = new ConfigFile();
		config.SetValue("save", "version", SaveVersion);
		config.SetValue("save", "map", data.map_path);
		config.SetValue("save", "area", data.area);
		config.SetValue("save", "play_seconds", data.play_seconds);
		config.SetValue("save", "enemies_defeated", data.enemies_defeated);
		config.SetValue("player", "level", data.level);
		config.SetValue("player", "xp", data.xp);
		config.SetValue("player", "hp", data.hp);
		if (data.use_position)
			config.SetValue("player", "position", data.position);
		config.SetValue("world", "flags", data.flags);

		var error = config.Save(path_for(slot));
		if (error != Error.Ok)
			GD.PushError($"Could not save file {slot}: {error}");
		return error == Error.Ok;
	}
}
