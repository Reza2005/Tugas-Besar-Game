using Godot;

// Autoload: owns the player's settings (volumes, fullscreen), saves and loads them,
// and applies them to the audio buses and the window.
public partial class GameSettings : Node
{
	private const string SavePath = "user://settings.cfg";

	public const float DefaultMasterVolume = 1.0f;
	public const float DefaultMusicVolume = 0.7f;
	public const float DefaultSfxVolume = 1.0f;

	public float MasterVolume { get; set; } = DefaultMasterVolume;
	public float MusicVolume { get; set; } = DefaultMusicVolume;
	public float SfxVolume { get; set; } = DefaultSfxVolume;
	public bool Fullscreen { get; set; } = false;

	// The real window state, so it can be checked from outside.
	public bool IsWindowFullscreen => DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		ensure_bus("Music");
		ensure_bus("SFX");
		Load();
		Apply();

		GetTree().Root.SizeChanged += update_content_scale;
		update_content_scale();
	}

	// The project stretches everything (UI and map) to fill the window from a 1152x648 base,
	// so a fullscreen or maximized window looked zoomed in. Big windows are shown at 80% of
	// that stretch, so more of the map fits, but never smaller than the old 1152x648 window.
	private const float BigWindowScale = 0.8f;
	private static readonly Vector2 BaseSize = new(1152, 648);

	private void update_content_scale()
	{
		var root = GetTree().Root;
		var window = (Vector2)root.Size;
		var stretch = Mathf.Min(window.X / BaseSize.X, window.Y / BaseSize.Y);
		if (stretch <= 0f)
			return;

		// How big the old 1152x648 window drew things (2 on a Retina screen, 1 on most others).
		var old_window = DisplayServer.ScreenGetScale();
		var factor = Mathf.Clamp(old_window / stretch, BigWindowScale, 1f);

		// Changing the factor fires SizeChanged again, so only set it when it really changes.
		if (!Mathf.IsEqualApprox(root.ContentScaleFactor, factor))
			root.ContentScaleFactor = factor;
	}

	public void Apply()
	{
		set_bus_volume("Master", MasterVolume);
		set_bus_volume("Music", MusicVolume);
		set_bus_volume("SFX", SfxVolume);

		// Not fullscreen: the window opens maximized, because the default 1152x648 window looked
		// too small on big screens. Later calls (e.g. a volume change) leave a window the player
		// resized alone; only leaving fullscreen maximizes it again.
		if (Fullscreen)
		{
			if (!IsWindowFullscreen)
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
		}
		else if (!window_set_up)
		{
			// At startup the window may not be on screen yet, so it is maximized one frame later.
			maximize_after_first_frame();
		}
		else if (IsWindowFullscreen)
		{
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
		}
		window_set_up = true;
	}

	private bool window_set_up;

	// When the game runs inside the editor's Game tab, the window can't change mode,
	// so this only shows in a game run in its own window (or the exported game).
	private async void maximize_after_first_frame()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		if (!Fullscreen)
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
	}

	public void ResetToDefaults()
	{
		MasterVolume = DefaultMasterVolume;
		MusicVolume = DefaultMusicVolume;
		SfxVolume = DefaultSfxVolume;
		Fullscreen = false;
		Apply();
	}

	public void Save()
	{
		var config = new ConfigFile();
		config.SetValue("audio", "master_volume", MasterVolume);
		config.SetValue("audio", "music_volume", MusicVolume);
		config.SetValue("audio", "sfx_volume", SfxVolume);
		config.SetValue("display", "fullscreen", Fullscreen);
		config.Save(SavePath);
	}

	private void Load()
	{
		var config = new ConfigFile();
		if (config.Load(SavePath) != Error.Ok)
			return;

		MasterVolume = Mathf.Clamp(config.GetValue("audio", "master_volume", MasterVolume).AsSingle(), 0f, 1f);
		MusicVolume = Mathf.Clamp(config.GetValue("audio", "music_volume", MusicVolume).AsSingle(), 0f, 1f);
		SfxVolume = Mathf.Clamp(config.GetValue("audio", "sfx_volume", SfxVolume).AsSingle(), 0f, 1f);
		Fullscreen = config.GetValue("display", "fullscreen", Fullscreen).AsBool();
	}

	// The project only has a Master bus, so the Music and SFX buses are created here.
	private static void ensure_bus(string bus_name)
	{
		if (AudioServer.GetBusIndex(bus_name) >= 0)
			return;

		AudioServer.AddBus();
		var index = AudioServer.BusCount - 1;
		AudioServer.SetBusName(index, bus_name);
		AudioServer.SetBusSend(index, "Master");
	}

	private static void set_bus_volume(string bus_name, float linear)
	{
		var index = AudioServer.GetBusIndex(bus_name);
		if (index < 0)
			return;

		AudioServer.SetBusMute(index, linear <= 0.001f);
		AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(linear, 0.0001f)));
	}
}
