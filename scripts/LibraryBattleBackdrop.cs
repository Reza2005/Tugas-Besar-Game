using Godot;

// Battle background for fights in the Secret Library (the King Slime): a dark wall lined with
// tall bookshelves and the library's wooden floor, using the same sprites as the map.
// It covers the normal grass background. Built in code to fit any screen size.
public partial class LibraryBattleBackdrop : Control
{
	private const string ObjectsPath = "res://assets/sprites/fantasy_ [version 2.0]/forest_/forestVillage_ [version 2.0]/interior_/interiorObjects_.png";
	private const string FloorPath = "res://assets/sprites/fantasy_ [version 2.0]/forest_/forestVillage_ [version 2.0]/interior_/interior_.png";
	private const float PixelScale = 5f;

	// Where the wall meets the floor, as a share of the screen height (near the fighters' feet).
	private const float HorizonShare = 0.47f;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		// The same dim, slightly purple light as the library map.
		Modulate = new Color(0.78f, 0.72f, 0.84f);
		build();
	}

	private void build()
	{
		var screen = GetViewportRect().Size;
		var horizon = Mathf.Round(screen.Y * HorizonShare);

		AddChild(new ColorRect
		{
			Color = new Color(0.16f, 0.11f, 0.09f),
			Position = Vector2.Zero,
			Size = new Vector2(screen.X, horizon),
			MouseFilter = MouseFilterEnum.Ignore
		});

		if (ResourceLoader.Exists(FloorPath))
		{
			var floor_tile = new AtlasTexture { Atlas = GD.Load<Texture2D>(FloorPath), Region = new Rect2(96, 96, 16, 16) };
			AddChild(new TextureRect
			{
				Texture = floor_tile,
				StretchMode = TextureRect.StretchModeEnum.Tile,
				TextureFilter = TextureFilterEnum.Nearest,
				Position = new Vector2(0f, horizon),
				Size = new Vector2(screen.X / PixelScale + 16f, (screen.Y - horizon) / PixelScale + 16f),
				Scale = new Vector2(PixelScale, PixelScale),
				SelfModulate = new Color(0.78f, 0.7f, 0.64f),
				MouseFilter = MouseFilterEnum.Ignore
			});
		}

		// A dark strip where the wall meets the floor.
		AddChild(new ColorRect
		{
			Color = new Color(0.08f, 0.05f, 0.04f),
			Position = new Vector2(0f, horizon - 4f),
			Size = new Vector2(screen.X, 8f),
			MouseFilter = MouseFilterEnum.Ignore
		});

		if (!ResourceLoader.Exists(ObjectsPath))
			return;

		var shelf = new AtlasTexture { Atlas = GD.Load<Texture2D>(ObjectsPath), Region = new Rect2(240, 80, 48, 48) };
		var shelf_size = 48f * PixelScale;
		var count = Mathf.CeilToInt(screen.X / shelf_size) + 1;
		var start_x = (screen.X - count * shelf_size) / 2f;
		for (var i = 0; i < count; i++)
		{
			AddChild(new TextureRect
			{
				Texture = shelf,
				TextureFilter = TextureFilterEnum.Nearest,
				Position = new Vector2(start_x + i * shelf_size, horizon - shelf_size + 2f * PixelScale),
				Size = new Vector2(48f, 48f),
				Scale = new Vector2(PixelScale, PixelScale),
				MouseFilter = MouseFilterEnum.Ignore
			});
		}
	}
}
