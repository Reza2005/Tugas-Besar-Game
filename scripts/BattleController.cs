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
		player_fill = setup_bar_color(player_hp);
		enemy_fill = setup_bar_color(enemy_hp);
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
		enemy_name = enemy_data.name;
		txt_label.Text = $"A wild {enemy_name} appears!";
		play_intro();
	}

	public void _on_run_button_pressed()
	{
		GetTree().Paused = false;
		if (player != null)
		{
			player.in_battle = false;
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
		var damage = GD.RandRange(5, 10);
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
		var damage = guarding ? (rolled_damage + 1) / 2 : rolled_damage;
		await lunge(enemy_texture, player_texture, () =>
		{
			player.currentHP = Mathf.Max(0, player.currentHP - damage);
			animate_bar(player_hp, player.currentHP);
			hit_flash(player_texture);
			AudioManager.Instance?.PlaySfx("hurt");
			if (guarding)
				relax(player_texture);
			txt_label.Text = guarding
				? $"You blocked part of the hit and took {damage}!"
				: $"The {enemy_name} hits you for {damage}!";
		});
		await wait_seconds(0.8);

		if (player.currentHP <= 0)
		{
			txt_label.Text = "Defeated.";
			fade_out(player_texture);
			await wait_seconds(2.0);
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
		fade_out(enemy_texture);
		AudioManager.Instance?.PlaySfx("explosion");
		await wait_seconds(2.0);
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

	private void relax(Control target)
	{
		var tween = CreateTween();
		tween.TweenProperty(target, "scale", Vector2.One, 0.2);
	}

	private void fade_out(Control target)
	{
		var tween = CreateTween();
		tween.TweenProperty(target, "modulate:a", 0.0, 0.6);
	}

	private void set_action_buttons_disabled(bool disabled)
	{
		run_button.Disabled = disabled;
		atk_button.Disabled = disabled;
		block_button.Disabled = disabled;
	}
}
