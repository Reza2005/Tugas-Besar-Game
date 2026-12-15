using System.Collections.Generic;
using Godot;

// A treasure chest. Stand next to it and press E to open it: it gives xp_reward XP and
// shows found_text (then the XP, then a level-up if there is one) page by page.
// When the text closes, the chest fades away. It stays gone through doors and, once saved
// at the campfire, for good (remembered with flag_name). Drawn in code; [Tool] shows it in the editor.
[Tool]
public partial class Chest : Area2D
{
	[Export] public int xp_reward { get; set; } = 40;
	[Export] public string flag_name { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string found_text { get; set; } = "A warm light rises from the chest and flows into you.";

	// Optional sprite from the map's own sheet (e.g. the chest in forest_ [resources].png),
	// drawn instead of the chest drawn in code. Its bottom edge sits 2 px below the node.
	[Export] public Texture2D sprite_texture { get; set; }
	[Export] public Rect2 sprite_region { get; set; }

	private bool opened;
	private bool fading;
	private PlayerCombat player_in_range;
	private Label prompt;
	protected MessageBox box;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;

		// Already collected (this visit or in the loaded file): it is gone.
		if (flag_name != "" && SaveGame.HasFlag(flag_name))
		{
			QueueFree();
			return;
		}

		prompt = GetNodeOrNull<Label>("Prompt");
		if (prompt != null)
			prompt.Visible = false;

		fit_shapes();

		box = new MessageBox();
		AddChild(box);
		box.Closed += on_text_closed;

		BodyEntered += on_body_entered;
		BodyExited += on_body_exited;
	}

	// The solid body covers the whole visible chest, so the knight can't stand inside it.
	// The reach area (where E works) is 6 px bigger on every side.
	private void fit_shapes()
	{
		var rect = new Rect2(-7f, -10f, 14f, 12f); // the chest drawn in code
		if (sprite_texture != null && sprite_region.Size != Vector2.Zero)
		{
			var size = sprite_region.Size;
			rect = new Rect2(-size.X / 2f, 2f - size.Y, size.X, size.Y);

			// Trim the see-through edges of the sprite.
			var image = sprite_texture.GetImage();
			var region = image != null && !image.IsCompressed() ? image.GetRegion((Rect2I)sprite_region) : null;
			if (region != null)
			{
				var used = region.GetUsedRect();
				if (used.Size != Vector2I.Zero)
					rect = new Rect2(rect.Position + used.Position, used.Size);
			}
		}

		var solid = GetNodeOrNull<CollisionShape2D>("Solid/CollisionShape2D");
		if (solid != null)
		{
			solid.Shape = new RectangleShape2D { Size = rect.Size };
			solid.Position = rect.GetCenter();
		}

		var reach = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		if (reach != null)
		{
			reach.Shape = new RectangleShape2D { Size = rect.Size + new Vector2(12f, 12f) };
			reach.Position = rect.GetCenter();
		}
	}

	private void on_body_entered(Node2D body)
	{
		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null)
			return;

		player_in_range = player;
		if (prompt != null)
			prompt.Visible = !opened;
	}

	private void on_body_exited(Node2D body)
	{
		// Only the knight walking off closes the box, never another body leaving (both would be null).
		var player = body.GetNodeOrNull<PlayerCombat>("CombatController");
		if (player == null || player != player_in_range)
			return;

		player_in_range = null;
		if (prompt != null)
			prompt.Visible = false;
		box.HideBox();
	}

	// While the box is open, the box itself handles E (next page / close).
	public override void _UnhandledInput(InputEvent @event)
	{
		if (Engine.IsEditorHint() || opened || player_in_range == null || box.IsOpen || !@event.IsActionPressed("interact"))
			return;

		GetViewport().SetInputAsHandled();
		if (try_open(player_in_range))
			open(player_in_range);
	}

	// A chest that is locked for now can say why here and return false.
	protected virtual bool try_open(PlayerCombat player) => true;

	// Opened by someone else in a scene (the old man gives his chest): the reward goes to
	// player as usual, then "after" runs once the reward text is closed.
	public void OpenFor(PlayerCombat player, System.Action after)
	{
		void on_closed()
		{
			box.Closed -= on_closed;
			after?.Invoke();
		}
		box.Closed += on_closed;
		open(player);
	}

	private void open(PlayerCombat player)
	{
		opened = true;
		if (flag_name != "")
			SaveGame.SetFlag(flag_name);
		QueueRedraw();
		if (prompt != null)
			prompt.Visible = false;

		AudioManager.Instance?.PlaySfx("coin");
		var levels_gained = player.add_xp(xp_reward);

		var pages = new List<string> { found_text, $"You gained {xp_reward} XP!" };
		if (levels_gained > 0)
		{
			AudioManager.Instance?.PlayStream(SfxSynth.LevelUp());
			pages.Add($"Level up! You are now level {player.level}.");
		}
		box.ShowPages(pages);
	}

	// After the reward text is closed (or the player walks off), the chest fades away.
	private void on_text_closed()
	{
		if (!opened || fading)
			return;

		fading = true;
		foreach (var node in FindChildren("*", "CollisionShape2D", true, false))
		{
			if (node is CollisionShape2D shape)
				shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
		}

		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0, 0.6);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	public override void _Draw()
	{
		if (sprite_texture != null && sprite_region.Size != Vector2.Zero)
		{
			var size = sprite_region.Size;
			DrawTextureRectRegion(sprite_texture, new Rect2(-size.X / 2f, 2f - size.Y, size.X, size.Y), sprite_region);
			return;
		}

		var wood = new Color(0.55f, 0.34f, 0.17f);
		var wood_dark = new Color(0.33f, 0.19f, 0.09f);
		var gold = new Color(0.95f, 0.78f, 0.25f);
		var outline = new Color(0.12f, 0.07f, 0.04f);

		// Body of the chest: 14 x 8, sitting on the node's position.
		var body = new Rect2(-7f, -6f, 14f, 8f);
		DrawRect(body, wood);
		DrawRect(new Rect2(-7f, -2f, 14f, 1f), wood_dark);
		DrawRect(new Rect2(-1f, -6f, 2f, 8f), gold);
		DrawRect(body, outline, false, 1f);

		if (!opened)
		{
			// Closed lid with a lock.
			var lid = new Rect2(-7f, -10f, 14f, 4f);
			DrawRect(lid, wood.Lightened(0.1f));
			DrawRect(new Rect2(-1f, -10f, 2f, 4f), gold);
			DrawRect(lid, outline, false, 1f);
			DrawRect(new Rect2(-1.5f, -7f, 3f, 3f), gold.Darkened(0.2f));
		}
		else
		{
			// Open: dark inside, lid tipped back, a little glow.
			DrawRect(new Rect2(-6f, -7f, 12f, 2f), new Color(0.08f, 0.05f, 0.03f));
			var lid = new Rect2(-7f, -13f, 14f, 3f);
			DrawRect(lid, wood_dark);
			DrawRect(lid, outline, false, 1f);
			DrawRect(new Rect2(-5f, -9f, 10f, 2f), new Color(1f, 0.9f, 0.5f, 0.35f));
		}
	}
}
