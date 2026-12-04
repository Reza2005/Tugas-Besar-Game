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
		// A little of the library map's dim, slightly purple light.
		Modulate = new Color(0.88f, 0.84f, 0.92f);
		build();
	}

	private void build()
	{
		var screen = GetViewportRect().Size;
		var horizon = Mathf.Round(screen.Y * HorizonShare);

		// Wooden wall: planks with darker seams and a beam along the top.
		var wall = new Color(0.38f, 0.27f, 0.2f);
		var seam = new Color(0.29f, 0.2f, 0.15f);
		AddChild(new ColorRect { Color = wall, Size = new Vector2(screen.X, horizon), MouseFilter = MouseFilterEnum.Ignore });
		for (var x = 0f; x < screen.X; x += 18f * PixelScale)
			AddChild(new ColorRect { Color = seam, Position = new Vector2(x, 0f), Size = new Vector2(PixelScale, horizon), MouseFilter = MouseFilterEnum.Ignore });
		AddChild(new ColorRect { Color = seam, Size = new Vector2(screen.X, 5f * PixelScale), MouseFilter = MouseFilterEnum.Ignore });
		AddChild(new ColorRect { Color = new Color(0.47f, 0.34f, 0.25f), Position = new Vector2(0f, 5f * PixelScale), Size = new Vector2(screen.X, PixelScale), MouseFilter = MouseFilterEnum.Ignore });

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

		// A few different pieces with wall showing between them, placed by share of the screen width.
		var objects = GD.Load<Texture2D>(ObjectsPath);
		add_piece(objects, new Rect2(240, 80, 48, 48), 0.03f, horizon, screen);  // tall bookshelf
		add_piece(objects, new Rect2(96, 112, 16, 32), 0.27f, horizon, screen);  // potted plant
		add_piece(objects, new Rect2(192, 96, 48, 32), 0.40f, horizon, screen);  // low bookshelf
		add_piece(objects, new Rect2(240, 32, 48, 48), 0.66f, horizon, screen);  // drawers
		add_piece(objects, new Rect2(160, 112, 16, 32), 0.90f, horizon, screen); // small tree in a pot
	}

	// One piece of furniture standing on the floor line, its left edge at x_share of the width.
	private void add_piece(Texture2D atlas, Rect2 region, float x_share, float horizon, Vector2 screen)
	{
		var height = region.Size.Y * PixelScale;
		AddChild(new TextureRect
		{
			Texture = new AtlasTexture { Atlas = atlas, Region = region },
			TextureFilter = TextureFilterEnum.Nearest,
			Position = new Vector2(Mathf.Round(screen.X * x_share), horizon - height + 2f * PixelScale),
			Size = region.Size,
			Scale = new Vector2(PixelScale, PixelScale),
			MouseFilter = MouseFilterEnum.Ignore
		});
	}
}
