using Godot;
using System.Collections.Generic;

// Autoload: plays the background music and the sound effects,
// and makes a click sound whenever any button is pressed.
public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	private const string MusicPath = "res://assets/music/time_for_adventure.mp3";
	private const string SoundFolder = "res://assets/sounds/";

	private readonly Dictionary<string, AudioStream> sounds = new();
	private AudioStreamPlayer music_player;

	// Read-only values that let you check from outside that audio really plays.
	public int SfxPlayCount { get; private set; }
	public bool MusicPlaying => music_player != null && music_player.Playing;
	public float MusicPeakDb => AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex("Music"), 0);
	public float MasterPeakDb => AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex("Master"), 0);

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		start_music();
		GetTree().NodeAdded += on_node_added;

		// The title screen can already be in the tree by now, so hook its buttons too.
		hook_existing_buttons(GetTree().Root);
	}

	// Plays a sound from res://assets/sounds, e.g. PlaySfx("hurt").
	public void PlaySfx(string sound_name)
	{
		if (!sounds.TryGetValue(sound_name, out var stream))
		{
			var path = SoundFolder + sound_name + ".wav";
			stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
			sounds[sound_name] = stream;
		}

		if (stream == null)
			return;

		var player = new AudioStreamPlayer { Stream = stream, Bus = "SFX" };
		AddChild(player);
		player.Finished += player.QueueFree;
		player.Play();
		SfxPlayCount++;
	}

	private void start_music()
	{
		var stream = GD.Load<AudioStream>(MusicPath);
		if (stream == null)
			return;

		if (stream is AudioStreamMP3 mp3)
			mp3.Loop = true;

		music_player = new AudioStreamPlayer { Name = "Music", Stream = stream, Bus = "Music" };
		AddChild(music_player);
		music_player.Play();
	}

	private void on_node_added(Node node)
	{
		if (node is BaseButton button)
			hook_button(button);
	}

	private void hook_existing_buttons(Node node)
	{
		if (node is BaseButton button)
			hook_button(button);

		foreach (var child in node.GetChildren())
			hook_existing_buttons(child);
	}

	// Makes sure a button only gets one click sound, even if it is hooked twice.
	private void hook_button(BaseButton button)
	{
		if (button.HasMeta("click_hooked"))
			return;

		button.SetMeta("click_hooked", true);
		button.Pressed += () => PlaySfx("tap");
	}
}
