using System.Threading.Tasks;
using Godot;

public partial class BattleController : Control
{
	[Export] public EnemyData debug_enemy_data { get; set; }

	private TextureRect enemy_texture;
	private TextureRect player_texture;
	private ProgressBar enemy_hp;
	private ProgressBar player_hp;
	private Button run_button;
	private Button atk_button;
	private Button block_button;
	private Label txt_label;
	private int currentEnemyHP;
	private int enemyMinDMG;
	private int enemyMaxDMG;
	private PlayerCombat player;
	private Control player_side;
	private Control enemy_side;
	private StyleBoxFlat player_fill;
	private StyleBoxFlat enemy_fill;
	private string enemy_name = "enemy";
	private int xp_reward;

	// The battle screen reuses the map sprites, scaled up so the pixel art stays sharp.
	private const float BattleSpriteScale = 6f;
	private SpriteFrames player_frames;
	private SpriteFrames enemy_frames;
	private StringName player_anim = "idle";
	private StringName enemy_anim = "";
	private double anim_time;

	// The backdrop shader needs to know where the fighters' feet are.
	private ColorRect background;
	private float player_feet = 1f;
	private float enemy_feet = 1f;
	private double ground_time;
	private bool feet_lined_up;

	// How many times Guard can be used in one fight.
	private const int MaxGuardsPerBattle = 3;
	private int guards_left = MaxGuardsPerBattle;

	public override void _Ready()
	{
		enemy_texture = GetNode<TextureRect>("MainLayout/BattleArea/EnemySide/VBoxContainer/TextureRect");
		player_texture = GetNode<TextureRect>("MainLayout/BattleArea/PlrSide/VBoxContainer/TextureRect");
		player_side = GetNode<Control>("MainLayout/BattleArea/PlrSide/VBoxContainer");
		enemy_side = GetNode<Control>("MainLayout/BattleArea/EnemySide/VBoxContainer");
		enemy_hp = GetNode<ProgressBar>("MainLayout/BattleArea/EnemySide/VBoxContainer/EnemyHP");
		player_hp = GetNode<ProgressBar>("MainLayout/BattleArea/PlrSide/VBoxContainer/PlayerHP");
		run_button = GetNode<Button>("MainLayout/ActionContainer/RunButton");
		atk_button = GetNode<Button>("MainLayout/ActionContainer/AtkButton");
		block_button = GetNode<Button>("MainLayout/ActionContainer/BlockButton");
		txt_label = GetNode<Label>("MainLayout/PanelContainer/Label");
		background = GetNodeOrNull<ColorRect>("ColorRect");
		player_fill = setup_bar_color(player_hp);
		enemy_fill = setup_bar_color(enemy_hp);
	}

	public override void _Process(double delta)
	{
		anim_time += delta;
		update_frame(player_texture, player_frames, player_anim);
		update_frame(enemy_texture, enemy_frames, enemy_anim);

		// Layout settles within the first few frames, so the ground only needs updating briefly.
		if (player != null && ground_time < 1.0)
		{
			ground_time += delta;
			if (!feet_lined_up && ground_time > 0.05)
				line_up_feet();
			update_ground();
		}
	}

	// Takes the animations from the sprites on the map: the knight's idle loop and
	// whatever the enemy that started the fight is playing. If either is missing,
	// the placeholder picture stays.
	private void setup_sprites()
	{
		var knight = player.GetParent()?.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		if (knight?.SpriteFrames != null && knight.SpriteFrames.HasAnimation("idle"))
		{
			player_frames = knight.SpriteFrames;
			player_anim = "idle";
		}

		var enemy_sprite = player.current_enemy?.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		var enemy_scale = 1f;
		if (enemy_sprite?.SpriteFrames != null && enemy_sprite.SpriteFrames.HasAnimation(enemy_sprite.Animation))
		{
			enemy_frames = enemy_sprite.SpriteFrames;
			enemy_anim = enemy_sprite.Animation;
			// A bigger or recolored enemy on the map (like the King Slime) looks the same here.
			enemy_scale = Mathf.Abs(enemy_sprite.Scale.Y);
			enemy_texture.SelfModulate = enemy_sprite.SelfModulate;
		}

		// The slime sprites look right; the enemy stands on the right, so turn it to face the knight.
		enemy_texture.FlipH = true;

		size_to_frame(player_texture, player_frames, player_anim);
		size_to_frame(enemy_texture, enemy_frames, enemy_anim, enemy_scale);

		player_feet = feet_fraction(player_frames, player_anim);
		enemy_feet = feet_fraction(enemy_frames, enemy_anim);
	}

	// How far down the sprite's rectangle the feet are (0 = top, 1 = bottom): the lowest
	// row that has any picture in it, over all frames. Used to put the ground under the feet.
	private static float feet_fraction(SpriteFrames frames, StringName anim)
	{
		if (frames == null || !frames.HasAnimation(anim))
			return 1f;

		var lowest = 0;
		var height = 0;
		for (var i = 0; i < frames.GetFrameCount(anim); i++)
		{
			var image = frames.GetFrameTexture(anim, i)?.GetImage();
			if (image == null)
				continue;

			if (image.IsCompressed())
				image.Decompress();

			height = image.GetHeight();
			for (var y = image.GetHeight() - 1; y >= lowest; y--)
			{
				var found = false;
				for (var x = 0; x < image.GetWidth() && !found; x++)
					found = image.GetPixel(x, y).A > 0.1f;

				if (found)
				{
					lowest = y + 1;
					break;
				}
			}
		}

		return height > 0 && lowest > 0 ? (float)lowest / height : 1f;
	}

	// Each side is centered on its own, so a taller enemy (the King Slime) stands lower than
	// the knight. A spacer on top of the higher side moves it down until the feet are level.
	// (In a centered column, a spacer of 2*d moves the content down by d.)
	private void line_up_feet()
	{
		feet_lined_up = true;
		var player_rect = player_texture.GetGlobalRect();
		var enemy_rect = enemy_texture.GetGlobalRect();
		var difference = (enemy_rect.Position.Y + enemy_rect.Size.Y * enemy_feet)
			- (player_rect.Position.Y + player_rect.Size.Y * player_feet);
		if (Mathf.Abs(difference) < 2f)
			return;

		var higher_side = difference > 0f ? player_side : enemy_side;
		var spacer = new Control
		{
			CustomMinimumSize = new Vector2(0f, Mathf.Round(Mathf.Abs(difference) * 2f)),
			MouseFilter = MouseFilterEnum.Ignore
		};
		higher_side.AddChild(spacer);
		higher_side.MoveChild(spacer, 0);
	}

	// Puts the grass horizon a little above the fighters' feet and a shadow under each.
	private void update_ground()
	{
		if (background?.Material is not ShaderMaterial material || Size.X <= 0f || Size.Y <= 0f)
			return;

		var screen = Size;
		var player_rect = player_texture.GetGlobalRect();
		var enemy_rect = enemy_texture.GetGlobalRect();
		var player_feet_y = player_rect.Position.Y + player_rect.Size.Y * player_feet;
		var enemy_feet_y = enemy_rect.Position.Y + enemy_rect.Size.Y * enemy_feet;
		var feet_y = (player_feet_y + enemy_feet_y) / 2f;

		material.SetShaderParameter("blocks", new Vector2(Mathf.Ceil(screen.X / BattleSpriteScale), Mathf.Ceil(screen.Y / BattleSpriteScale)));
		material.SetShaderParameter("horizon", (feet_y - 40f) / screen.Y);
		material.SetShaderParameter("shadow_a", shadow_for(player_rect, player_feet_y, screen));
		material.SetShaderParameter("shadow_b", shadow_for(enemy_rect, enemy_feet_y, screen));
	}

	private static Vector4 shadow_for(Rect2 rect, float feet_y, Vector2 screen)
	{
		var radius_x = rect.Size.X * 0.30f;
		var radius_y = radius_x * 0.25f;
		return new Vector4(
			(rect.Position.X + rect.Size.X / 2f) / screen.X,
			(feet_y + 2f) / screen.Y,
			radius_x / screen.X,
			radius_y / screen.Y);
	}

	// Shows the first frame at battle size, so the layout is right before the animation runs.
	private void size_to_frame(TextureRect rect, SpriteFrames frames, StringName anim, float extra_scale = 1f)
	{
		if (frames == null || !frames.HasAnimation(anim) || frames.GetFrameCount(anim) == 0)
			return;

		var frame = frames.GetFrameTexture(anim, 0);
		if (frame == null)
			return;

		rect.Texture = frame;
		rect.CustomMinimumSize = frame.GetSize() * BattleSpriteScale * extra_scale;
	}

	private void update_frame(TextureRect rect, SpriteFrames frames, StringName anim)
	{
		if (rect == null || frames == null || !frames.HasAnimation(anim))
			return;

		var count = frames.GetFrameCount(anim);
		if (count == 0)
			return;

		var index = (int)(anim_time * frames.GetAnimationSpeed(anim)) % count;
		rect.Texture = frames.GetFrameTexture(anim, index);
	}

	// Every way a battle ends (win, Retreat, defeat) removes this scene,
	// so this is where the world music comes back.
	public override void _ExitTree()
	{
		if (AudioManager.Instance != null && GodotObject.IsInstanceValid(AudioManager.Instance))
			AudioManager.Instance.PlayWorldMusic();
	}

	public void init(EnemyData enemy_data, PlayerCombat player_ref)
	{
		if (enemy_data == null || player_ref == null)
			return;

		player = player_ref;
		player_hp.MaxValue = player.max_HP;
		player_hp.Value = player.currentHP;

		currentEnemyHP = enemy_data.health;
		enemyMinDMG = enemy_data.min_damage;
		enemyMaxDMG = enemy_data.max_damage;
		enemy_hp.MaxValue = enemy_data.health;
		enemy_hp.Value = currentEnemyHP;
		update_bar_color(player_hp, player_fill);
		update_bar_color(enemy_hp, enemy_fill);
		enemy_texture.Texture = enemy_data.texture;
		setup_sprites();
		enemy_name = enemy_data.name;
		xp_reward = enemy_data.xp_reward;
		txt_label.Text = enemy_data.intro_text != "" ? enemy_data.intro_text : $"A wild {enemy_name} appears!";
		if (enemy_data.battle_backdrop != null && background != null)
			background.AddChild(enemy_data.battle_backdrop.Instantiate());
		guards_left = MaxGuardsPerBattle;
		update_guard_button();
		AudioManager.Instance?.PlayBattleMusic(enemy_data.battle_music);
		play_intro();
	}

	public void _on_run_button_pressed()
	{
		GetTree().Paused = false;
		if (player != null)
		{
			player.in_battle = false;
			// The slime walks home and leaves the knight alone for a moment, so it doesn't
			// catch them again right after they got away.
			if (player.current_enemy is SlimeEnemy slime && GodotObject.IsInstanceValid(slime))
				slime.on_knight_retreated();
			player.current_enemy = null;
		}
		QueueFree();
	}

	public async void _on_atk_button_pressed()
	{
		if (player == null)
			return;

		set_action_buttons_disabled(true);
		txt_label.Text = "You attack!";
		var damage = GD.RandRange(player.min_attack, player.max_attack);
		await lunge(player_texture, enemy_texture, () =>
		{
			currentEnemyHP = Mathf.Max(0, currentEnemyHP - damage);
			animate_bar(enemy_hp, currentEnemyHP);
			hit_flash(enemy_texture);
			AudioManager.Instance?.PlaySfx("hurt");
			txt_label.Text = $"You hit the {enemy_name} for {damage}!";
		});
		await wait_seconds(0.6);

		if (currentEnemyHP <= 0)
			await win_battle();
		else
			await enemy_turn(false);
	}

	public async void _on_block_button_pressed()
	{
		if (player == null)
			return;

		set_action_buttons_disabled(true);
		guards_left--;
		update_guard_button();
		txt_label.Text = "You brace for the attack.";
		brace(player_texture);
		await wait_seconds(0.5);
		await enemy_turn(true);
	}

	private async Task enemy_turn(bool guarding)
	{
		txt_label.Text = $"The {enemy_name} attacks!";
		await wait_seconds(0.4);

		var rolled_damage = GD.RandRange(enemyMinDMG, enemyMaxDMG);
		// Guarding blocks 90-100% of the hit, so it takes little to no damage.
		var damage = guarding ? Mathf.RoundToInt(rolled_damage * GD.RandRange(0.0, 0.1)) : rolled_damage;
		await lunge(enemy_texture, player_texture, () =>
		{
			player.currentHP = Mathf.Max(0, player.currentHP - damage);
			animate_bar(player_hp, player.currentHP);
			if (damage > 0)
			{
				hit_flash(player_texture);
				AudioManager.Instance?.PlaySfx("hurt");
			}
			if (guarding)
				relax(player_texture, damage == 0);
			txt_label.Text = guarding
				? (damage == 0
					? "You blocked the hit completely!"
					: $"You blocked most of the hit and took {damage}!")
				: $"The {enemy_name} hits you for {damage}!";
		});
		await wait_seconds(0.8);

		if (player.currentHP <= 0)
		{
			txt_label.Text = "Defeated.";
			fade_out(player_texture);
			await wait_seconds(1.2);
			await fade_to_black(1.0);
			GetTree().Paused = false;
			GetTree().ChangeSceneToFile("res://scenes/Game_Over.tscn");
			return;
		}

		set_action_buttons_disabled(false);
		txt_label.Text = "Your turn";
	}

	private async Task win_battle()
	{
		txt_label.Text = $"You defeated the {enemy_name}!";
		RunStats.EnemiesDefeated++;
		fade_out(enemy_texture);
		AudioManager.Instance?.PlaySfx("explosion");
		await wait_seconds(1.2);

		if (player != null)
		{
			var levels_gained = player.add_xp(xp_reward);
			txt_label.Text = $"You gained {xp_reward} XP!";
			await wait_seconds(1.2);

			if (levels_gained > 0)
			{
				// Level-up refills HP, and max HP went up, so the bar shows both.
				player_hp.MaxValue = player.max_HP;
				animate_bar(player_hp, player.currentHP);
				AudioManager.Instance?.PlayStream(SfxSynth.LevelUp());
				txt_label.Text = $"Level up! You are now level {player.level}.";
				await wait_seconds(1.6);
			}
		}

		GetTree().Paused = false;
		if (player != null)
		{
			player.in_battle = false;
			var defeated = player.current_enemy as SlimeEnemy;
			player.current_enemy = null;
			if (defeated != null && GodotObject.IsInstanceValid(defeated))
				defeated.die();
		}
		QueueFree();
	}

	private async Task wait_seconds(double seconds)
	{
		await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
	}

	// Gives the bar its own fill style whose color follows how full the bar is.
	private StyleBoxFlat setup_bar_color(ProgressBar bar)
	{
		var fill = new StyleBoxFlat();
		fill.SetCornerRadiusAll(3);
		bar.AddThemeStyleboxOverride("fill", fill);

		// Keeps the percentage text readable on every color.
		bar.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f));
		bar.AddThemeConstantOverride("outline_size", 4);

		bar.ValueChanged += value => update_bar_color(bar, fill);
		update_bar_color(bar, fill);
		return fill;
	}

	// Green when full, yellow at half, red when empty, blended in between.
	private void update_bar_color(ProgressBar bar, StyleBoxFlat fill)
	{
		if (bar == null || fill == null)
			return;

		var ratio = bar.MaxValue > 0 ? (float)(bar.Value / bar.MaxValue) : 1f;
		ratio = Mathf.Clamp(ratio, 0f, 1f);

		var green = new Color(0.25f, 0.8f, 0.3f);
		var yellow = new Color(0.95f, 0.85f, 0.2f);
		var red = new Color(0.9f, 0.2f, 0.2f);

		fill.BgColor = ratio > 0.5f
			? yellow.Lerp(green, (ratio - 0.5f) * 2f)
			: red.Lerp(yellow, ratio * 2f);
	}

	private void animate_bar(ProgressBar bar, double target)
	{
		var tween = CreateTween();
		tween.TweenProperty(bar, "value", target, 0.35)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);
	}

	// Flashes the target red and gives it a quick wobble.
	private void hit_flash(Control target)
	{
		if (target == null)
			return;

		target.PivotOffset = target.Size / 2;

		var flash = CreateTween();
		flash.TweenProperty(target, "modulate", new Color(1f, 0.35f, 0.35f), 0.08);
		flash.TweenProperty(target, "modulate", Colors.White, 0.35);

		var shake = CreateTween();
		shake.TweenProperty(target, "rotation", 0.12f, 0.05);
		shake.TweenProperty(target, "rotation", -0.12f, 0.08);
		shake.TweenProperty(target, "rotation", 0.06f, 0.06);
		shake.TweenProperty(target, "rotation", 0f, 0.06);
	}

	// Both sides slide in from off screen when the battle starts.
	private async void play_intro()
	{
		set_action_buttons_disabled(true);
		slide_in(player_side, new Vector2(-450f, 0f));
		slide_in(enemy_side, new Vector2(450f, 0f));
		await wait_seconds(0.7);
		set_action_buttons_disabled(false);
	}

	private void slide_in(Control target, Vector2 from)
	{
		target.Set("offset_transform_enabled", true);
		target.Set("offset_transform_position", from);

		var tween = CreateTween();
		tween.TweenProperty(target, "offset_transform_position", Vector2.Zero, 0.55)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);
	}

	// Moves the attacker toward the target, calls on_impact when it arrives,
	// then moves it back to where it started.
	private async Task lunge(Control attacker, Control target, System.Action on_impact)
	{
		var attacker_center = attacker.GlobalPosition + attacker.Size / 2;
		var target_center = target.GlobalPosition + target.Size / 2;
		var offset = (target_center - attacker_center) * 0.7f;

		attacker.Set("offset_transform_enabled", true);
		attacker.ZIndex = 1;

		var tween = CreateTween();
		tween.TweenProperty(attacker, "offset_transform_position", offset, 0.2)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.In);
		tween.TweenCallback(Callable.From(on_impact));
		tween.TweenInterval(0.15);
		tween.TweenProperty(attacker, "offset_transform_position", Vector2.Zero, 0.3)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		await ToSignal(tween, Tween.SignalName.Finished);

		attacker.ZIndex = 0;
	}

	// Guard pose: shrink a little and tint blue until the hit lands.
	private void brace(Control target)
	{
		target.PivotOffset = target.Size / 2;

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(target, "scale", new Vector2(0.9f, 0.9f), 0.15);
		tween.TweenProperty(target, "modulate", new Color(0.6f, 0.8f, 1f), 0.15);
	}

	private void relax(Control target, bool restore_color)
	{
		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(target, "scale", Vector2.One, 0.2);
		// A full block has no hit flash, so the guard tint is cleared here.
		if (restore_color)
			tween.TweenProperty(target, "modulate", Colors.White, 0.2);
	}

	// Covers the whole screen with black, fading in over the given time. The Game Over screen
	// then starts on the same black.
	private async Task fade_to_black(double seconds)
	{
		var layer = new CanvasLayer { Layer = 60 };
		var black = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = MouseFilterEnum.Stop };
		black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		layer.AddChild(black);
		AddChild(layer);

		var tween = CreateTween();
		tween.TweenProperty(black, "color:a", 1.0, seconds);
		await ToSignal(tween, Tween.SignalName.Finished);
	}

	private void fade_out(Control target)
	{
		var tween = CreateTween();
		tween.TweenProperty(target, "modulate:a", 0.0, 0.6);
	}

	private void update_guard_button() => block_button.Text = $"GUARD ({guards_left})";

	private void set_action_buttons_disabled(bool disabled)
	{
		run_button.Disabled = disabled;
		atk_button.Disabled = disabled;
		block_button.Disabled = disabled || guards_left <= 0;
	}
}
