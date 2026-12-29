using System.Collections.Generic;

public class Tournament
{
	public const int MaxRounds = 5;

	public List<Player> Players { get; } = new List<Player>();
	public List<List<Pairing>> Rounds { get; } = new List<List<Pairing>>();

	public List<Pairing> CurrentRound
	{
		get
		{
			if (Rounds.Count == 0) return null;
			return Rounds[Rounds.Count - 1];
		}
	}

	public bool IsCurrentRoundComplete
	{
		get
		{
			if (CurrentRound == null) return false;

			foreach (Pairing pairing in CurrentRound)
			{
				if (pairing.Result == Result.None) return false;
			}
			return true;
		}
	}

	public bool CanPairNextRound
	{
		get
		{
			if (Rounds.Count >= MaxRounds) return false;
			return Rounds.Count == 0 || IsCurrentRoundComplete;
		}
	}

	// Nowy turniej z listy imion
	public Tournament(string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			Players.Add(new Player(names[i], i + 1));
		}
	}

	// Kojarzy następną rundę, jak poprzednia się skończyła. Pierwsza po numerach startowych, reszta szwajcarem.
	public void PairNextRound()
	{
		if (!CanPairNextRound) return;

		List<Pairing> round;
		if (Rounds.Count == 0) round = PairFirstRound();
		else round = PairBySwiss();

		Rounds.Add(round);
	}

	// Wpisuje wynik na desce w obecnej rundzie i przelicza punkty.
	public void SetResult(int board, Result result)
	{
		CurrentRound[board].Result = result;
		RecalculatePoints();
	}

	// Tabela: najwięcej punktów na górze (przy równych punktach wyżej lepszy numer startowy)
	public List<Player> GetStandings()
	{
		List<Player> standings = new List<Player>(Players);
		standings.Sort(CompareByStanding);
		return standings;
	}

	// Porównuje dwóch zawodników do tabeli (najpierw punkty (więcej = wyżej), potem numer startowy (mniejszy = wyżej))
	private static int CompareByStanding(Player a, Player b)
	{
		if (a.Points > b.Points) return -1;
		if (a.Points < b.Points) return 1;
		return a.Rank - b.Rank;
	}

	// 1. runda: górna połowa listy na dolną (1-5, 2-6 itd.) (kolory na przemian, żeby faworyci nie mieli zawsze białych)
	private List<Pairing> PairFirstRound()
	{
		int half = Players.Count / 2;
		List<Pairing> round = new List<Pairing>();

		for (int i = 0; i < half; i++)
		{
			Player top = Players[i];
			Player bottom = Players[i + half];

			if (i % 2 == 0) round.Add(CreatePairing(top, bottom));
			else round.Add(CreatePairing(bottom, top));
		}
		return round;
	}

	// Szwajcar: grają ze sobą ci z podobną liczbą punktów. Białe dostaje ten, kto miał ich mniej.
	private List<Pairing> PairBySwiss()
	{
		List<Player[]> pairs = new List<Player[]>();

		if (!TryPair(GetStandings(), pairs))
		{
			throw new System.InvalidOperationException("Nie da się skojarzyć rundy bez powtórzeń.");
		}

		List<Pairing> round = new List<Pairing>();
		foreach (Player[] pair in pairs)
		{
			Player a = pair[0];
			Player b = pair[1];

			if (a.WhiteCount <= b.WhiteCount) round.Add(CreatePairing(a, b));
			else round.Add(CreatePairing(b, a));
		}
		return round;
	}

	// Szuka par tak, żeby nikt nie grał drugi raz z tym samym (jak się nie da, cofa ostatnią parę i próbuje inaczej)
	private bool TryPair(List<Player> remaining, List<Player[]> pairs)
	{
		if (remaining.Count == 0) return true;

		Player first = remaining[0];

		for (int i = 1; i < remaining.Count; i++)
		{
			Player opponent = remaining[i];
			if (first.HasPlayed(opponent)) continue;

			List<Player> rest = new List<Player>(remaining);
			rest.RemoveAt(i);
			rest.RemoveAt(0);

			pairs.Add(new Player[] { first, opponent });
			if (TryPair(rest, pairs)) return true;
			pairs.RemoveAt(pairs.Count - 1);
		}
		return false;
	}

	// Nowa para, zapisujemy, że grali, i liczymy białe.
	private Pairing CreatePairing(Player white, Player black)
	{
		white.AddOpponent(black);
		black.AddOpponent(white);
		white.WhiteCount++;
		return new Pairing(white, black);
	}

	// Liczy punkty
	private void RecalculatePoints()
	{
		foreach (Player player in Players)
		{
			player.Points = 0;
		}

		foreach (List<Pairing> round in Rounds)
		{
			foreach (Pairing p in round)
			{
				if (p.Result == Result.WhiteWins)
				{
					p.White.Points += 1f;
				}
				else if (p.Result == Result.BlackWins)
				{
					p.Black.Points += 1f;
				}
				else if (p.Result == Result.Draw)
				{
					p.White.Points += 0.5f;
					p.Black.Points += 0.5f;
				}
			}
		}
	}
}
