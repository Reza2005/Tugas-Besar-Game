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
	}

	public void Apply()
	{
		set_bus_volume("Master", MasterVolume);
		set_bus_volume("Music", MusicVolume);
		set_bus_volume("SFX", SfxVolume);

		var mode = Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
		if (DisplayServer.WindowGetMode() != mode)
			DisplayServer.WindowSetMode(mode);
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
