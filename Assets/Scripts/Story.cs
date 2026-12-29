using System;
using System.Collections.Generic;

public enum StoryStep
{
	TalkToLukasz,
	PlayGame,
	ReportResult,
	TalkToGrzesiu,
	SolvePuzzles,
	RefereePuzzle,
	Finished
}

public static class Story
{
	// Deski dla 1., 2. i 3. partii.
	private static readonly int[] Boards = { 3, 4, 2 };

	// Łamigłówki po 1. partii, a po 2. sędziowska i potem zagadka Franka.
	private static readonly string[] FirstPuzzles = { "Piotrek", "Kinga", "Kuba" };
	private static readonly string[] SecondPuzzles = { "Sędzia", "Franek" };

	private static readonly HashSet<string> solvedPuzzles = new HashSet<string>();

	// Wyniki partii gracza (WhiteWins = wygrał, BlackWins = przegrał).
	private static readonly List<Result> results = new List<Result>();

	public static StoryStep Step { get; private set; } = StoryStep.TalkToLukasz;

	// Ile partii zgłoszono sędziemu.
	public static int GamesPlayed { get; private set; }

	public static event Action Changed;

	public static Result? LastGameResult
	{
		get
		{
			if (results.Count == 0) return null;
			return results[results.Count - 1];
		}
	}

	// Punkty: wygrana 1, remis 0.5.
	public static float Points
	{
		get
		{
			float points = 0f;
			foreach (Result result in results)
			{
				if (result == Result.WhiteWins) points += 1f;
				else if (result == Result.Draw) points += 0.5f;
			}
			return points;
		}
	}

	public static int TotalGames
	{
		get { return Boards.Length; }
	}

	public static int NextBoard
	{
		get
		{
			if (GamesPlayed < Boards.Length) return Boards[GamesPlayed];
			return 0;
		}
	}

	public static int PuzzlesNeeded
	{
		get { return CurrentPuzzles.Length; }
	}

	public static int PuzzlesSolved
	{
		get
		{
			int count = 0;
			foreach (string npcId in CurrentPuzzles)
			{
				if (solvedPuzzles.Contains(npcId)) count++;
			}
			return count;
		}
	}

	private static string[] CurrentPuzzles
	{
		get
		{
			if (GamesPlayed < 2) return FirstPuzzles;
			return SecondPuzzles;
		}
	}

	public static bool IsActive
	{
		get { return GameState.CurrentRole == Role.Player; }
	}

	public static string QuestText
	{
		get
		{
			switch (Step)
			{
				case StoryStep.TalkToLukasz: return "Porozmawiaj z Łukaszem";
				case StoryStep.PlayGame: return "Rozegraj partię przy desce nr " + NextBoard;
				case StoryStep.ReportResult: return "Zgłoś sędziemu wynik";
				case StoryStep.TalkToGrzesiu: return "Porozmawiaj z Grzesiem";
				case StoryStep.SolvePuzzles: return "Rozwiąż łamigłówki Piotrka, Kingi i Kuby";
				case StoryStep.RefereePuzzle:
					if (solvedPuzzles.Contains("Sędzia")) return "Porozmawiaj z Frankiem";
					return "Rozwiąż łamigłówkę sędziowską";
				default: return null;
			}
		}
	}

	public static string LastGameResultText
	{
		get
		{
			if (LastGameResult == Result.WhiteWins) return "Wygrałem";
			if (LastGameResult == Result.BlackWins) return "Przegrałem";
			if (LastGameResult == Result.Draw) return "Zremisowałem";
			return "?";
		}
	}

	// Pokazuje licznik łamigłówek po tym jak Grzesiu o nich powie.
	public static bool ShowPuzzleCounter
	{
		get { return GamesPlayed >= 1 && Step != StoryStep.TalkToGrzesiu; }
	}

	// Czy można teraz grać przy tej desce
	public static bool CanPlayOn(int board)
	{
		return IsActive && Step == StoryStep.PlayGame && board == NextBoard;
	}

	// Określa, czy łamigłówka tej osoby jest teraz do zrobienia.
	public static bool IsPuzzleOpen(string npcId)
	{
		if (Step != StoryStep.SolvePuzzles && Step != StoryStep.RefereePuzzle) return false;
		if (solvedPuzzles.Contains(npcId)) return false;

		foreach (string puzzle in CurrentPuzzles)
		{
			if (puzzle == npcId) return true;
		}
		return false;
	}

	// Określa, czy łamigłówka już rozwiązana żeby odróżnić zrobioną od takiej, której jeszcze nie ma.
	public static bool IsPuzzleSolved(string npcId)
	{
		return solvedPuzzles.Contains(npcId);
	}

	// Zmiana etapu
	public static void SetStep(StoryStep step)
	{
		Step = step;
		NotifyChanged();
	}

	// Koniec partii, zapisujemy wynik, teraz trzeba go zgłosić sędziemu.
	public static void FinishGame(Result result)
	{
		results.Add(result);
		SetStep(StoryStep.ReportResult);
	}

	// Sędzia przyjął wynik.
	// Co dalej: po 1. Grzesiu, po 2. łamigłówka sędziego, po 3. koniec.
	public static void ReportResult()
	{
		GamesPlayed++;

		if (GamesPlayed >= TotalGames) SetStep(StoryStep.Finished);
		else if (GamesPlayed == 1) SetStep(StoryStep.TalkToGrzesiu);
		else SetStep(StoryStep.RefereePuzzle);
	}

	// Łamigłówka rozwiązana, jak to ostatnia z etapu, można grać dalej.
	public static void SolvePuzzle(string npcId)
	{
		solvedPuzzles.Add(npcId);

		bool puzzleStep = Step == StoryStep.SolvePuzzles || Step == StoryStep.RefereePuzzle;
		if (puzzleStep && PuzzlesSolved >= PuzzlesNeeded) SetStep(StoryStep.PlayGame);
		else NotifyChanged();
	}

	// Nowa gra, zaczynamy od Łukasza.
	public static void Reset()
	{
		results.Clear();
		GamesPlayed = 0;
		solvedPuzzles.Clear();
		SetStep(StoryStep.TalkToLukasz);
	}

	// Daje znać o zmianach
	private static void NotifyChanged()
	{
		if (Changed != null) Changed();
	}
}
