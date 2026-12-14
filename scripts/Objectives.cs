using System.Collections.Generic;
using Godot;

// The main story path as a list of objectives, shown in the top right corner with an arrow
// next to the knight (see ObjectiveGuide). A plain static class, not an autoload, so it needs
// no entry in project.godot.
//
// Progress comes from world flags (SaveGame), so it is saved at the campfire with everything
// else. The current objective is the first one in the list that isn't done yet. Steps the
// player already did out of order (e.g. went underground before talking to the old man) are
// checked too, so once the earlier step is done they are skipped straight away.
//
// Each objective says where the arrow points on each map: a node name in that map, or the
// door that leads toward the goal when the goal is on another map.
public static class Objectives
{
	private const string OldCave = "res://scenes/old_cave.tscn";
	private const string Forest = "res://scenes/Game.tscn";
	private const string House = "res://scenes/house1_interior.tscn";
	private const string Cave1 = "res://scenes/cave_1.tscn";
	private const string Cave2 = "res://scenes/cave_2.tscn";
	private const string Library = "res://scenes/secret_library.tscn";

	// The old man's quest: grow to this level. The King Slime is too strong below it.
	// After it, the old man opens his chest for the knight and sends them underground (OldManNpc).
	public const int TargetLevel = 4;
	// Index of that quest in the steps below.
	private const int LevelStep = 1;
	// Going back to the old man for his chest, right after it.
	private const int ReturnStep = 2;

	// Flags set only for the objectives (the rest come from the puzzles, chest, boss and key).
	public const string TalkedToOldManFlag = "talked_old_man";
	// Set the first time the knight reaches the first cave (the old man's cave quest checks it).
	public const string VisitedCave1Flag = "visited_cave_1";
	private static readonly Dictionary<string, string> visited_flags = new()
	{
		{ Cave1, VisitedCave1Flag },
		{ Cave2, "visited_cave_2" },
		{ Library, "visited_library" }
	};

	// Marker the arrow uses for "the nearest slime" instead of a node name.
	private const string NearestSlime = "*slime";
	// Marker for "the key lying on the floor" (it only exists after the King Slime is beaten).
	private const string KeyOnFloor = "*key";

	private class Step
	{
		public System.Func<PlayerCombat, string> text;
		public System.Func<PlayerCombat, bool> done;
		// Map path -> node name in that map.
		public System.Func<Dictionary<string, string>> targets;
	}

	private static readonly Step[] steps =
	{
		new()
		{
			text = _ => "Talk to the old man in the woods.",
			done = _ => SaveGame.HasFlag(TalkedToOldManFlag),
			// Underground (a player who went down first), the arrow shows the way back up.
			targets = toward_old_man
		},
		new()
		{
			// Kept vague on purpose and without an arrow: the player finds their own way to grow.
			text = player => $"Grow stronger (Lv {Mathf.Min(player.level, TargetLevel)}/{TargetLevel}).\n"
				+ "Hint: defeating enemies and opening chests makes you stronger.",
			done = player => player.level >= TargetLevel,
			targets = () => new()
		},
		new()
		{
			text = _ => "Return to the old man. He has something for you.",
			done = _ => SaveGame.HasFlag(OldManNpc.ChestGivenFlag),
			targets = toward_old_man
		},
		new()
		{
			text = _ => "Find the key under the earth.",
			done = _ => SaveGame.HasFlag(visited_flags[Cave1]),
			targets = toward_cave_1
		},
		new()
		{
			text = _ => "Solve the floor switch puzzle. The stone tablet has a hint.",
			done = _ => SaveGame.HasFlag("cave_1_switches"),
			targets = () => with(toward_cave_1(), Cave1, "StoneTablet")
		},
		new()
		{
			text = _ => "Open the chest behind the gate.",
			done = _ => SaveGame.HasFlag("cave_1_chest"),
			targets = () => with(toward_cave_1(), Cave1, "RewardChest")
		},
		new()
		{
			text = _ => "Climb down the hole to the deeper cave.",
			done = _ => SaveGame.HasFlag(visited_flags[Cave2]),
			targets = toward_cave_2
		},
		new()
		{
			text = _ => "Solve the switch puzzle in the deep cave.",
			done = _ => SaveGame.HasFlag("cave_2_switches"),
			targets = () => with(toward_cave_2(), Cave2, "StoneTablet")
		},
		new()
		{
			text = _ => "Enter the hidden library.",
			done = _ => SaveGame.HasFlag(visited_flags[Library]),
			targets = toward_library
		},
		new()
		{
			text = _ => "Defeat the King Slime.",
			done = _ => SaveGame.HasFlag("king_slime_defeated"),
			targets = () => with(toward_library(), Library, "KingSlime")
		},
		new()
		{
			text = _ => "Pick up the key.",
			done = _ => SaveGame.HasFlag("cave_key"),
			targets = () => with(toward_library(), Library, KeyOnFloor)
		},
		new()
		{
			text = _ => "Bring the key to the old man.",
			done = _ => SaveGame.HasFlag(OldManNpc.KeyKeptFlag),
			targets = toward_old_man
		},
		new()
		{
			text = _ => "Open the old iron door in the cave at the top of the woods.",
			done = _ => false,
			targets = () => new()
			{
				{ Library, "ExitDoor" },
				{ Cave2, "LadderUp" },
				{ Cave1, "LadderUp" },
				{ House, "ExitDoor" },
				{ Forest, "SealedCaveDoor" },
				{ OldCave, "OldDoor" }
			}
		}
	};

	// The old man, or the way back up to him.
	private static Dictionary<string, string> toward_old_man() => new()
	{
		{ OldCave, "ExitToForest" },
		{ Forest, "OldMan" },
		{ House, "ExitDoor" },
		{ Cave1, "LadderUp" },
		{ Cave2, "LadderUp" },
		{ Library, "ExitDoor" }
	};

	// The way down: the pitfall at first, the house trapdoor once the cave_1 puzzle opened it
	// (the pitfall leaves the knight at 1 HP).
	private static Dictionary<string, string> toward_cave_1()
	{
		var trapdoor_open = SaveGame.HasFlag("cave_1_switches");
		return new()
		{
			{ OldCave, "ExitToForest" },
			{ Forest, trapdoor_open ? "HouseDoor" : "Pitfall" },
			{ House, trapdoor_open ? "TrapdoorDown" : "ExitDoor" }
		};
	}

	private static Dictionary<string, string> toward_cave_2() => with(toward_cave_1(), Cave1, "HoleDown");

	private static Dictionary<string, string> toward_library() => with(toward_cave_2(), Cave2, "LibraryEntrance");

	private static Dictionary<string, string> with(Dictionary<string, string> targets, string map, string node)
	{
		targets[map] = node;
		return targets;
	}

	// Called when a map loads: reaching some maps counts as an objective.
	public static void OnMapEntered(string map_path)
	{
		if (visited_flags.TryGetValue(map_path, out var flag))
			SaveGame.SetFlag(flag);
	}

	// Which objective is current (its place in the list), so a change can be noticed.
	public static int CurrentIndex(PlayerCombat player) => current_index(player);

	// The first step not done yet (the last step, the iron door, stays once everything else is).
	private static int current_index(PlayerCombat player)
	{
		for (var i = 0; i < steps.Length - 1; i++)
		{
			if (!is_done(i, player))
				return i;
		}
		return steps.Length - 1;
	}

	// The old man's level quest, and going back to him for the chest, also count as done once
	// the King Slime is beaten anyway (a player who went ahead without him).
	private static bool is_done(int index, PlayerCombat player) =>
		steps[index].done(player)
		|| ((index == LevelStep || index == ReturnStep) && SaveGame.HasFlag("king_slime_defeated"));

	// The current objective's text, and the node on this map the arrow should point at
	// (null = no arrow on this map).
	public static string Current(PlayerCombat player, Node map, out Node2D target)
	{
		var step = steps[current_index(player)];
		target = null;

		if (map != null && step.targets().TryGetValue(map.SceneFilePath, out var name))
		{
			target = name switch
			{
				NearestSlime => nearest_slime(map, player.GetParent<Node2D>()),
				KeyOnFloor => first_key(map),
				_ => map.GetNodeOrNull<Node2D>(name)
			};
		}

		return step.text(player);
	}

	private static Node2D nearest_slime(Node map, Node2D from)
	{
		SlimeEnemy best = null;
		var best_distance = float.MaxValue;
		// The type filter of FindChildren only knows engine classes, so C# classes are checked with "is".
		foreach (var node in map.FindChildren("*", "", true, false))
		{
			if (node is not SlimeEnemy slime || !slime.IsAlive || slime.talk_text != "")
				continue;

			var distance = from.GlobalPosition.DistanceSquaredTo(slime.GlobalPosition);
			if (distance < best_distance)
			{
				best = slime;
				best_distance = distance;
			}
		}
		return best;
	}

	private static Node2D first_key(Node map)
	{
		foreach (var node in map.FindChildren("*", "", true, false))
		{
			if (node is KeyPickup key)
				return key;
		}
		return null;
	}
}
