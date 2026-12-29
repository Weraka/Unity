using System.Collections.Generic;

public class Player
{
	public string Name { get; }
	public int Rank { get; }
	public float Points { get; set; }
	public int WhiteCount { get; set; }

	private readonly HashSet<Player> opponents = new HashSet<Player>();

	// Nowy zawodnik
	public Player(string name, int rank)
	{
		Name = name;
		Rank = rank;
	}

	// Sprawdzenie czy zawodnicy już grali ze sobą, żeby kojarzenie nie dało tej samej pary dwa razy.
	public bool HasPlayed(Player other)
	{
		return opponents.Contains(other);
	}

	// Dopisuje przeciwnika
	public void AddOpponent(Player other)
	{
		opponents.Add(other);
	}
}
