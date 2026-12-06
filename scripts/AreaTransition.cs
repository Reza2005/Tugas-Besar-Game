using System.Collections.Generic;
using Godot;

// Going to another area (forest, caves, library) fades the screen to black, shows a random tip
// for a moment, then slowly brings the color back. Maps in the same area (the forest and the
// old man's house, the cave rooms) still change at once. Used by SaveGame.Travel.
public static class AreaTransition
{
	// Map -> area. A map not listed here counts as its own area.
	private static readonly Dictionary<string, string> areas = new()
	{
		["res://scenes/Game.tscn"] = "forest",
		["res://scenes/house1_interior.tscn"] = "forest",
		["res://scenes/old_cave.tscn"] = "cave",
		["res://scenes/cave_1.tscn"] = "cave",
		["res://scenes/cave_2.tscn"] = "cave",
		["res://scenes/secret_library.tscn"] = "library",
	};

	private static readonly string[] tips =
	{
		"You can restore HP and save your game when resting at a campfire.",
		"Leveling up increases your base HP and Attack."
	};

	private const double FadeOutSeconds = 0.6;
	private const double TipFadeSeconds = 0.4;
	private const double TipSeconds = 2.5;
	private const double FadeInSeconds = 1.5;

	// True from the first fade until the color is fully back.
	public static bool Playing { get; private set; }
	// Fires once the color is fully back (e.g. so the objective sound waits for it).
	public static event System.Action Finished;

	public static bool ChangesArea(string from_map, string to_map) => area_of(from_map) != area_of(to_map);

	private static string area_of(string map_path) => areas.TryGetValue(map_path, out var area) ? area : map_path;

	// Fades to black, calls change_scene while the screen is black, shows a tip, then fades
	// back in. The game is paused until the tip is gone, so nothing moves under the black.
	public static void Play(SceneTree tree, System.Action change_scene)
	{
		// On the root, so it stays while the map under it changes.
		var layer = new CanvasLayer { Layer = 60, ProcessMode = Node.ProcessModeEnum.Always };
		var black = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = Control.MouseFilterEnum.Stop };
		black.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(black);

		var tip = new VBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Modulate = new Color(1f, 1f, 1f, 0f)
		};
		tip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		tip.OffsetLeft = 120f;
		tip.OffsetRight = -120f;
		tip.AddThemeConstantOverride("separation", 16);
		layer.AddChild(tip);

		var heading = PlayerHud.MakeLabel(20, PlayerHud.HeadingColor);
		heading.Text = "TIP";
		heading.HorizontalAlignment = HorizontalAlignment.Center;
		tip.AddChild(heading);

		var text = PlayerHud.MakeLabel(20, PlayerHud.TextColor);
		text.Text = tips[GD.Randi() % (uint)tips.Length];
		text.HorizontalAlignment = HorizontalAlignment.Center;
		text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		tip.AddChild(text);

		tree.Root.AddChild(layer);
		tree.Paused = true;
		Playing = true;

		var tween = layer.CreateTween();
		tween.TweenProperty(black, "color:a", 1.0, FadeOutSeconds);
		tween.TweenCallback(Callable.From(change_scene));
		tween.TweenProperty(tip, "modulate:a", 1.0, TipFadeSeconds);
		tween.TweenInterval(TipSeconds);
		tween.TweenProperty(tip, "modulate:a", 0.0, TipFadeSeconds);
		tween.TweenCallback(Callable.From(() => layer.GetTree().Paused = false));
		tween.TweenProperty(black, "color:a", 0.0, FadeInSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		tween.TweenCallback(Callable.From(() =>
		{
			layer.QueueFree();
			Playing = false;
			Finished?.Invoke();
		}));
	}
}
