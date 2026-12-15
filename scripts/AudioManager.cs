using Godot;
using System.Collections.Generic;

// Autoload: plays the background music and the sound effects,
// and makes a click sound whenever any button is pressed.
public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	// World music: each map plays its area's song (the same song keeps playing between maps
	// that share it). Maps not listed here play the village song.
	private const string MusicPath = "res://assets/music/areas/peaceful_village.ogg";
	private const string CaveMusicPath = "res://assets/music/areas/hidden_cavern.ogg";
	private const string LibraryMusicPath = "res://assets/music/areas/ancient_library.ogg";
	private static readonly Dictionary<string, string> area_music = new()
	{
		["res://scenes/cave_1.tscn"] = CaveMusicPath,
		["res://scenes/cave_2.tscn"] = CaveMusicPath,
		["res://scenes/old_cave.tscn"] = CaveMusicPath,
		["res://scenes/secret_library.tscn"] = LibraryMusicPath,
	};
	private readonly Dictionary<string, AudioStream> music_streams = new();
	private const string SoundFolder = "res://assets/sounds/";

	private readonly Dictionary<string, AudioStream> sounds = new();
	private AudioStreamPlayer music_player;
	private AudioStreamPlayer battle_player;

	// Every .mp3 or .ogg inside this folder becomes a battle song.
	private const string BattleMusicFolder = "res://assets/music/battle/";
	private const float FadeSeconds = 0.5f;
	private const float FadedDb = -40f;

	private readonly List<AudioStream> battle_tracks = new();
	private readonly List<string> battle_track_names = new();
	private readonly List<int> battle_bag = new();
	private int last_battle_track = -1;
	private bool in_battle_music;
	private bool in_menu_music;
	private bool music_started;
	private string last_scene_path = "";
	private AudioStreamPlayer menu_player;

	// The title screen has its own song.
	private const string MenuMusicPath = "res://assets/music/glitch-orchestral-funky-hip-hop-beat.mp3";
	private const string TitleScenePath = "res://scenes/Title_Screen.tscn";
	private const string FileSelectScenePath = "res://scenes/File_Select.tscn";
	private const string CreditsScenePath = "res://scenes/Credits.tscn";
	private Tween music_tween;

	// The Game Over screen has its own song, played by the menu player in place of the
	// title song. Put the file at one of these paths; without it the world music keeps playing.
	private const string GameOverScenePath = "res://scenes/Game_Over.tscn";
	private static readonly string[] GameOverMusicPaths =
	{
		"res://assets/music/game_over.ogg",
		"res://assets/music/game_over.mp3"
	};
	private AudioStream menu_song;
	private AudioStream game_over_song;

	// Talking to an NPC (the old man) switches to this song until the talk is over.
	private const string TalkMusicPath = "res://assets/music/time_for_adventure.mp3";
	private AudioStreamPlayer talk_player;
	private bool in_talk_music;

	// Read-only values that let you check from outside that audio really plays.
	public int SfxPlayCount { get; private set; }
	public bool MusicPlaying =>
		(music_player != null && music_player.Playing && !music_player.StreamPaused) ||
		(battle_player != null && battle_player.Playing) ||
		(menu_player != null && menu_player.Playing);
	public bool MenuTrackLoaded => menu_player != null;
	public string CurrentMusic { get; private set; } = "world";
	public int BattleTrackCount => battle_tracks.Count;
	public float MusicPeakDb => AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex("Music"), 0);
	public float MasterPeakDb => AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex("Master"), 0);

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		start_music();
		load_battle_tracks();
		load_menu_music();
		load_game_over_and_talk_music();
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

		PlayStream(stream);
	}

	// Plays a sound that is not a file in res://assets/sounds (e.g. one made by SfxSynth).
	// It keeps playing through scene changes, because this autoload stays.
	public void PlayStream(AudioStream stream)
	{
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
		var stream = load_looping(MusicPath);
		if (stream == null)
			return;

		music_player = new AudioStreamPlayer { Name = "Music", Stream = stream, Bus = "Music" };
		AddChild(music_player);
		// Playback starts from _Process, once it is known which scene is showing.
	}

	// The title screen plays its own song; every other scene plays the world music.
	public override void _Process(double delta)
	{
		var scene = GetTree().CurrentScene;
		if (scene == null || scene.SceneFilePath == last_scene_path)
			return;

		last_scene_path = scene.SceneFilePath;
		// A talk can't go on into another scene.
		stop_talk_music_now();

		var game_over = last_scene_path == GameOverScenePath && game_over_song != null;
		var menu = game_over || last_scene_path == TitleScenePath || last_scene_path == FileSelectScenePath
			|| last_scene_path == CreditsScenePath;
		if (!menu)
			set_area_music(last_scene_path);
		set_menu_song(game_over ? game_over_song : menu_song);
		set_menu_music(menu);
	}

	// The menu player plays the title song on the menus and the Game Over song on Game Over.
	// Switching between them restarts it with the other song.
	private void set_menu_song(AudioStream song)
	{
		if (menu_player == null || song == null || menu_player.Stream == song)
			return;

		menu_player.Stream = song;
		if (in_menu_music)
		{
			menu_player.VolumeDb = 0f;
			menu_player.Play();
		}
	}

	private void load_game_over_and_talk_music()
	{
		foreach (var path in GameOverMusicPaths)
		{
			if (!ResourceLoader.Exists(path))
				continue;
			game_over_song = load_looping(path);
			break;
		}

		// With a Game Over song but no title song, the menu player is made here.
		if (game_over_song != null && menu_player == null)
		{
			menu_player = new AudioStreamPlayer { Name = "MenuMusic", Bus = "Music" };
			AddChild(menu_player);
		}

		var talk_song = load_looping(TalkMusicPath);
		if (talk_song != null)
		{
			talk_player = new AudioStreamPlayer { Name = "TalkMusic", Stream = talk_song, Bus = "Music" };
			AddChild(talk_player);
		}
	}

	// Called when a talk with an NPC starts: the talk song fades in over the world music,
	// which pauses where it was. Battles and menus keep their own music.
	public void PlayTalkMusic()
	{
		if (in_talk_music || in_battle_music || in_menu_music || music_player == null || talk_player == null)
			return;

		in_talk_music = true;
		CurrentMusic = "talk";
		music_tween?.Kill();
		talk_player.VolumeDb = FadedDb;
		talk_player.Play(); // always from the start

		music_tween = CreateTween().SetParallel(true);
		music_tween.TweenProperty(talk_player, "volume_db", 0f, FadeSeconds);
		music_tween.TweenProperty(music_player, "volume_db", FadedDb, FadeSeconds);
		music_tween.Chain().TweenCallback(Callable.From(() => music_player.StreamPaused = true));
	}

	// Called when the talk is over: the world music comes back from where it paused.
	public void StopTalkMusic()
	{
		if (!in_talk_music || music_player == null)
			return;

		in_talk_music = false;
		CurrentMusic = "world";
		music_tween?.Kill();
		music_player.StreamPaused = false;
		if (!music_player.Playing)
			music_player.Play();

		music_tween = CreateTween().SetParallel(true);
		music_tween.TweenProperty(music_player, "volume_db", 0f, FadeSeconds);
		music_tween.TweenProperty(talk_player, "volume_db", FadedDb, FadeSeconds);
		music_tween.Chain().TweenCallback(Callable.From(() => talk_player.Stop()));
	}

	// Ends a talk without a fade, when a battle or another scene takes over the music.
	private void stop_talk_music_now()
	{
		if (!in_talk_music)
			return;

		in_talk_music = false;
		talk_player?.Stop();
		if (music_player != null)
		{
			music_player.StreamPaused = false;
			music_player.VolumeDb = 0f;
		}
	}

	// Loads a song once and makes it loop.
	private AudioStream load_looping(string path)
	{
		if (music_streams.TryGetValue(path, out var cached))
			return cached;

		var stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
		if (stream is AudioStreamMP3 mp3)
			mp3.Loop = true;
		else if (stream is AudioStreamOggVorbis ogg)
			ogg.Loop = true;

		music_streams[path] = stream;
		return stream;
	}

	// Switches the world music to the song of the map that just opened.
	private void set_area_music(string scene_path)
	{
		if (music_player == null)
			return;

		var path = area_music.TryGetValue(scene_path, out var area_path) ? area_path : MusicPath;
		var stream = load_looping(path);
		if (stream == null || stream == music_player.Stream)
			return;

		music_player.Stream = stream; // this stops the old song
		music_player.StreamPaused = false;
		if (in_menu_music || in_battle_music)
			return; // set_menu_music / PlayWorldMusic start it

		music_tween?.Kill();
		stop_leftover_battle_song();
		music_player.VolumeDb = FadedDb;
		music_player.Play();
		music_tween = CreateTween();
		music_tween.TweenProperty(music_player, "volume_db", 0f, FadeSeconds);
	}

	private void load_menu_music()
	{
		if (!ResourceLoader.Exists(MenuMusicPath))
			return;

		var stream = GD.Load<AudioStream>(MenuMusicPath);
		if (stream == null)
			return;

		if (stream is AudioStreamMP3 mp3)
			mp3.Loop = true;

		menu_song = stream;
		menu_player = new AudioStreamPlayer { Name = "MenuMusic", Stream = stream, Bus = "Music" };
		AddChild(menu_player);
	}

	private void set_menu_music(bool on)
	{
		// With no menu song the title screen just uses the world music.
		on = on && menu_player != null;
		if (music_started && on == in_menu_music)
			return;

		music_started = true;
		in_menu_music = on;
		music_tween?.Kill();
		stop_leftover_battle_song();

		if (on)
		{
			CurrentMusic = "menu";
			menu_player.VolumeDb = FadedDb;
			menu_player.Play(); // always from the start

			music_tween = CreateTween().SetParallel(true);
			music_tween.TweenProperty(menu_player, "volume_db", 0f, FadeSeconds);
			if (music_player != null)
			{
				music_tween.TweenProperty(music_player, "volume_db", FadedDb, FadeSeconds);
				music_tween.Chain().TweenCallback(Callable.From(() => music_player.StreamPaused = true));
			}
		}
		else
		{
			CurrentMusic = "world";
			if (music_player == null)
			{
				menu_player?.Stop();
				return;
			}

			music_player.StreamPaused = false;
			if (!music_player.Playing)
				music_player.Play();

			music_tween = CreateTween().SetParallel(true);
			music_tween.TweenProperty(music_player, "volume_db", 0f, FadeSeconds);
			if (menu_player != null)
				music_tween.TweenProperty(menu_player, "volume_db", FadedDb, FadeSeconds);
			music_tween.Chain().TweenCallback(Callable.From(() => menu_player?.Stop()));
		}
	}

	// Switches to a battle song. Each fight gets the next song from a shuffled list,
	// so you hear every song once before any repeats. With no battle songs in the
	// folder the world music just keeps playing.
	// A boss can bring its own song (EnemyData.battle_music) instead.
	public void PlayBattleMusic(AudioStream own_song = null)
	{
		if (own_song == null && battle_tracks.Count == 0 || music_player == null || in_battle_music)
			return;

		stop_talk_music_now();
		in_battle_music = true;
		AudioStream song;
		if (own_song != null)
		{
			if (own_song is AudioStreamOggVorbis ogg)
				ogg.Loop = true;
			else if (own_song is AudioStreamMP3 mp3)
				mp3.Loop = true;
			song = own_song;
			CurrentMusic = "battle: " + own_song.ResourcePath.GetFile();
		}
		else
		{
			var index = next_battle_track();
			song = battle_tracks[index];
			CurrentMusic = "battle: " + battle_track_names[index];
		}

		music_tween?.Kill();
		battle_player.Stream = song;
		battle_player.VolumeDb = FadedDb;
		battle_player.Play();

		music_tween = CreateTween().SetParallel(true);
		music_tween.TweenProperty(battle_player, "volume_db", 0f, FadeSeconds);
		music_tween.TweenProperty(music_player, "volume_db", FadedDb, FadeSeconds);
		music_tween.Chain().TweenCallback(Callable.From(() => music_player.StreamPaused = true));
	}

	// PlayWorldMusic stops the battle song at the end of its fade. Losing a fight changes the
	// scene right away, and the new scene's music kills that fade, so without this the battle
	// song kept playing under the next song (heard after Game Over -> Play Again).
	private void stop_leftover_battle_song()
	{
		if (!in_battle_music && battle_player != null && battle_player.Playing)
			battle_player.Stop();
	}

	// Goes back to the world music, from where it was paused.
	public void PlayWorldMusic()
	{
		if (!in_battle_music || music_player == null)
			return;

		in_battle_music = false;
		CurrentMusic = "world";

		music_tween?.Kill();
		music_player.StreamPaused = false;
		if (!music_player.Playing)
			music_player.Play();

		music_tween = CreateTween().SetParallel(true);
		music_tween.TweenProperty(music_player, "volume_db", 0f, FadeSeconds);
		music_tween.TweenProperty(battle_player, "volume_db", FadedDb, FadeSeconds);
		music_tween.Chain().TweenCallback(Callable.From(() => battle_player.Stop()));
	}

	private void load_battle_tracks()
	{
		battle_player = new AudioStreamPlayer { Name = "BattleMusic", Bus = "Music" };
		AddChild(battle_player);

		if (!DirAccess.DirExistsAbsolute(BattleMusicFolder))
			return;

		var file_names = new SortedSet<string>();
		foreach (var file in DirAccess.GetFilesAt(BattleMusicFolder))
		{
			// An exported game lists files as "song.mp3.import" or "song.mp3.remap".
			var name = file.TrimSuffix(".import").TrimSuffix(".remap");
			var extension = name.GetExtension().ToLowerInvariant();
			if (extension == "mp3" || extension == "ogg")
				file_names.Add(name);
		}

		foreach (var name in file_names)
		{
			var stream = GD.Load<AudioStream>(BattleMusicFolder + name);
			if (stream == null)
				continue;

			if (stream is AudioStreamMP3 mp3)
				mp3.Loop = true;
			else if (stream is AudioStreamOggVorbis ogg)
				ogg.Loop = true;

			battle_tracks.Add(stream);
			battle_track_names.Add(name);
		}
	}

	// Shuffled "bag": every song is used once before the bag is refilled.
	private int next_battle_track()
	{
		if (battle_bag.Count == 0)
		{
			for (var i = 0; i < battle_tracks.Count; i++)
				battle_bag.Add(i);

			for (var i = battle_bag.Count - 1; i > 0; i--)
			{
				var j = (int)(GD.Randi() % (uint)(i + 1));
				(battle_bag[i], battle_bag[j]) = (battle_bag[j], battle_bag[i]);
			}

			// Don't open a new round with the song that just played.
			if (battle_bag.Count > 1 && battle_bag[^1] == last_battle_track)
				(battle_bag[0], battle_bag[^1]) = (battle_bag[^1], battle_bag[0]);
		}

		var next = battle_bag[^1];
		battle_bag.RemoveAt(battle_bag.Count - 1);
		last_battle_track = next;
		return next;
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
