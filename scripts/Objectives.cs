using System.Collections.Generic;
using Godot;

// The main story path as a list of objectives, shown in the top right corner with an arrow
// next to the knight (see ObjectiveGuide). A plain static class, not an autoload, so it needs
// no entry in project.godot.
//
// Progress comes from world flags (SaveGame), so it is saved at the campfire with everything
// else. The current objective is the one after the furthest objective already done, so a
// player who skips a step (e.g. goes underground before talking to the old man) still gets
// the right next step.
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
	// Reaching it also opens the old man's chest (OldMansChest).
	public const int TargetLevel = 4;
	// Index of that quest in the steps below.
	private const int LevelStep = 1;

	// Flags set only for the objectives (the rest come from the puzzles, chest, boss and key).
	public const string TalkedToOldManFlag = "talked_old_man";
	private static readonly Dictionary<string, string> visited_flags = new()
	{
		{ Cave1, "visited_cave_1" },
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
			targets = () => new() { { OldCave, "ExitToForest" }, { Forest, "OldMan" }, { House, "ExitDoor" } }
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
			text = _ => "Find a way under the earth.",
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

	private static int current_index(PlayerCombat player)
	{
		// The furthest story step done. The level quest is left out: it is not a place
		// on the path, the player can reach it at any time.
		var furthest = -1;
		for (var i = steps.Length - 1; i >= 0; i--)
		{
			if (i != LevelStep && steps[i].done(player))
			{
				furthest = i;
				break;
			}
		}

		// Once the old man gave his quest, it stays the objective until it is done, even for
		// a player who explores ahead (caves, puzzles) first: the King Slime needs that level.
		if (furthest >= 0 && !steps[LevelStep].done(player) && !SaveGame.HasFlag("king_slime_defeated"))
			return LevelStep;

		var next = furthest + 1;
		if (next == LevelStep)
			next++;
		return Mathf.Min(next, steps.Length - 1);
	}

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
