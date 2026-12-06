using Godot;

// The Game Over screen. The battle ends on a black screen (BattleController), so here the
// words and buttons slowly appear on that same black. Clicks wait until they are shown.
public partial class GameOverScreen : Control
{
	private const double FadeInSeconds = 1.2;

	public override void _Ready()
	{
		var content = GetNodeOrNull<Control>("PanelContainer");
		if (content == null)
			return;

		content.Modulate = new Color(1f, 1f, 1f, 0f);

		// An invisible cover on top catches clicks until the buttons have faded in.
		var cover = new Control { MouseFilter = MouseFilterEnum.Stop };
		cover.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(cover);

		var tween = CreateTween();
		tween.TweenProperty(content, "modulate:a", 1.0, FadeInSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		tween.TweenCallback(Callable.From(cover.QueueFree));
	}
}
