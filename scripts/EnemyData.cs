using Godot;

[GlobalClass]
public partial class EnemyData : Resource
{
	[Export] public string name { get; set; } = "scientist";
	[Export] public Texture2D texture { get; set; }
	[Export] public int health { get; set; } = 20;
	[Export] public int min_damage { get; set; } = 5;
	[Export] public int max_damage { get; set; } = 8;

	public int get_damage() => GD.RandRange(min_damage, max_damage);
}
