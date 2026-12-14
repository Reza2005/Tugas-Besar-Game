using System;
using System.Collections.Generic;
using Godot;

// A J-RPG style text box at the bottom of the screen, used by signs and chests.
// Text is shown page by page and types out letter by letter. E, Enter/Space or a click
// on the box first finishes the page, then goes to the next one; after the last page
// the box closes. A small arrow blinks when a page is done.
//
// In ShowText, an empty line in the text starts a new page.
//
// While a page types, a short blip plays every few letters (like Undertale). The blip is
// the voice of whoever is talking: set "voice" before showing the text.
public partial class MessageBox : CanvasLayer
{
	private const string FontPath = "res://assets/fonts/PixelOperator8.ttf";
	private const double LettersPerSecond = 45.0;

	private Label label;
	private Control next_arrow;
	private Tween typing;
	private Tween arrow_blink;
	private readonly List<string> pages = new();
	private int page_index;

	public bool IsOpen => Visible;

	public TalkVoice voice { get; set; } = TalkVoice.Plain;

	private AudioStreamPlayer blip_player;
	private readonly RandomNumberGenerator blip_random = new();
	// How many letters were visible last frame, and letters typed since the last blip.
	private int last_visible;
	private int letters_since_blip;

	// Fires whenever the box closes: after the last page, or when HideBox is called.
	public event Action Closed;

	public override void _Ready()
	{
		Layer = 5;
		Visible = false;

		var panel = new PanelContainer();
		panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
		panel.OffsetLeft = 48f;
		panel.OffsetRight = -48f;
		panel.OffsetTop = -152f;
		panel.OffsetBottom = -32f;
		panel.GrowVertical = Control.GrowDirection.Begin;
		panel.GuiInput += on_panel_input;

		var style = new StyleBoxFlat
		{
			BgColor = new Color(0.06f, 0.06f, 0.12f, 0.94f),
			BorderColor = new Color(0.9f, 0.9f, 0.95f)
		};
		style.SetBorderWidthAll(3);
		style.SetCornerRadiusAll(6);
		style.SetContentMarginAll(20f);
		panel.AddThemeStyleboxOverride("panel", style);
		AddChild(panel);

		label = new Label
		{
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			VerticalAlignment = VerticalAlignment.Center,
			// Lay out the whole page first, so words don't jump lines while typing.
			VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping
		};
		if (ResourceLoader.Exists(FontPath))
			label.AddThemeFontOverride("font", GD.Load<Font>(FontPath));
		label.AddThemeFontSizeOverride("font_size", 20);
		panel.AddChild(label);

		// A small down-pointing triangle in the bottom-right corner of the box.
		next_arrow = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		next_arrow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
		next_arrow.OffsetLeft = -82f;
		next_arrow.OffsetTop = -58f;
		next_arrow.OffsetRight = -68f;
		next_arrow.OffsetBottom = -48f;
		next_arrow.Draw += () => next_arrow.DrawColoredPolygon(
			new[] { new Vector2(0f, 0f), new Vector2(14f, 0f), new Vector2(7f, 10f) },
			new Color(0.95f, 0.95f, 1f));
		AddChild(next_arrow);

		blip_player = new AudioStreamPlayer { Name = "TalkBlip", Bus = "SFX" };
		AddChild(blip_player);
	}

	public override void _Process(double delta)
	{
		if (!Visible || label.VisibleRatio >= 1f)
			return;

		// Only letters and digits count, so spaces and dots are little pauses in the voice.
		var shown = Math.Min(label.VisibleCharacters, label.Text.Length);
		var blip = false;
		for (var i = last_visible; i < shown; i++)
		{
			if (!char.IsLetterOrDigit(label.Text[i]) || ++letters_since_blip < letters_per_blip())
				continue;
			letters_since_blip = 0;
			blip = true;
		}
		last_visible = Math.Max(last_visible, shown);
		if (blip)
			play_blip();
	}

	// The old man talks slower and lower, so his blips come further apart.
	private int letters_per_blip() => voice == TalkVoice.OldMan ? 3 : 2;

	// A small random pitch change each time, so the voice doesn't sound like a machine gun.
	private void play_blip()
	{
		blip_player.Stream = SfxSynth.TalkBlip(voice);
		blip_player.PitchScale = voice switch
		{
			TalkVoice.OldMan => blip_random.RandfRange(0.88f, 1.04f),
			TalkVoice.Slime => blip_random.RandfRange(0.92f, 1.12f),
			_ => blip_random.RandfRange(0.97f, 1.03f)
		};
		blip_player.Play();
	}

	// Shows text split into pages at empty lines.
	public void ShowText(string text)
	{
		var page_list = new List<string>();
		foreach (var page in text.Replace("\r\n", "\n").Split("\n\n"))
		{
			var trimmed = page.Trim();
			if (trimmed != "")
				page_list.Add(trimmed);
		}
		ShowPages(page_list);
	}

	public void ShowPages(IEnumerable<string> new_pages)
	{
		pages.Clear();
		pages.AddRange(new_pages);
		if (pages.Count == 0)
			return;

		page_index = 0;
		Visible = true;
		show_page();
	}

	// Closes the box straight away (e.g. the player walked off).
	public void HideBox()
	{
		if (!Visible)
			return;

		typing?.Kill();
		arrow_blink?.Kill();
		Visible = false;
		Closed?.Invoke();
	}

	// Finishes the page if it is still typing, otherwise goes to the next page or closes.
	public void Advance()
	{
		if (!Visible)
			return;

		if (label.VisibleRatio < 1f)
		{
			typing?.Kill();
			label.VisibleRatio = 1f;
			page_done();
			return;
		}

		page_index++;
		if (page_index >= pages.Count)
			HideBox();
		else
			show_page();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Visible)
			return;
		if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept"))
			return;

		GetViewport().SetInputAsHandled();
		Advance();
	}

	private void on_panel_input(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
		{
			GetViewport().SetInputAsHandled();
			Advance();
		}
	}

	private void show_page()
	{
		arrow_blink?.Kill();
		next_arrow.Visible = false;

		label.Text = pages[page_index];
		label.VisibleRatio = 0f;
		last_visible = 0;
		// The first letter of a page always blips.
		letters_since_blip = letters_per_blip() - 1;

		typing?.Kill();
		typing = CreateTween();
		var seconds = Math.Max(0.1, label.Text.Length / LettersPerSecond);
		typing.TweenProperty(label, "visible_ratio", 1f, seconds);
		typing.TweenCallback(Callable.From(page_done));
	}

	private void page_done()
	{
		next_arrow.Visible = true;
		next_arrow.Modulate = Colors.White;

		arrow_blink?.Kill();
		arrow_blink = CreateTween().SetLoops();
		arrow_blink.TweenProperty(next_arrow, "modulate:a", 0.2f, 0.4);
		arrow_blink.TweenProperty(next_arrow, "modulate:a", 1f, 0.4);
	}
}

// Whose voice the typing blips use (SfxSynth.TalkBlip).
public enum TalkVoice
{
	Plain,  // signs, chests, doors: a soft tick
	OldMan,
	Slime
}
