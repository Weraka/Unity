using System;
using System.Collections.Generic;
using UnityEngine;

// Postęp gry w roli sędziego: zbieranie wyników, rozmowy i pytania o przepisy w każdej rundzie.
public static class Referee
{
	private const int ResultsToCollect = 5;
	private const int ChatsPerRound = 4;

	// Runda, z której zbieramy wyniki (-1 = jeszcze żadna).
	private static int resultsRound = -1;
	private static bool collecting;
	private static bool chatting;

	private static readonly List<string> toAsk = new List<string>();
	private static readonly HashSet<string> asked = new HashSet<string>();

	private static readonly List<string> toChat = new List<string>();
	private static readonly HashSet<string> chatted = new HashSet<string>();

	// Kto zadaje pytanie o przepisy i które to pytanie.
	private static readonly Dictionary<string, int> ruleQuestions = new Dictionary<string, int>();
	private static readonly HashSet<string> rulesAnswered = new HashSet<string>();
	private static readonly List<int> unusedQuestions = new List<int>();

	// Zawodnicy z desek, na których wpisano zły wynik.
	private static readonly HashSet<string> recheck = new HashSet<string>();

	public static bool Finished { get; private set; }

	// Rundy, których wyniki przeszły sprawdzenie na komputerze.
	public static int RoundsDone { get; private set; }

	// Licznik pytań o przepisy widać tylko w czasie rozmów.
	public static bool ShowRuleCounter
	{
		get { return chatting; }
	}

	public static int RulesAnswered
	{
		get { return rulesAnswered.Count; }
	}

	public static int RulesTotal
	{
		get { return ruleQuestions.Count; }
	}

	public static event Action Changed;

	public static bool IsActive
	{
		get { return GameState.CurrentRole == Role.Referee; }
	}

	private static Tournament Tournament
	{
		get { return GameState.Tournament; }
	}

	public static string QuestText
	{
		get
		{
			if (Finished) return null;

			if (recheck.Count > 0) return "Sprawdź jeszcze raz wyniki u podświetlonych zawodników";

			if (Tournament.Rounds.Count == 0) return "Skojarz 1. rundę na komputerze";

			int round = resultsRound + 1;

			if (collecting)
			{
				return "Zbierz wyniki " + round + ". rundy (" + asked.Count + "/" + toAsk.Count + ")";
			}

			if (chatting)
			{
				return "Porozmawiaj z zawodnikami (" + chatted.Count + "/" + toChat.Count + ") i odpowiedz na pytania ("
					+ rulesAnswered.Count + "/" + ruleQuestions.Count + ")";
			}

			if (Tournament.Rounds.Count == resultsRound + 1)
			{
				if (round == Tournament.MaxRounds) return "Wpisz wyniki ostatniej rundy i zakończ turniej na komputerze";
				return "Wpisz wyniki " + round + ". rundy i skojarz " + (round + 1) + ". rundę";
			}

			return null;
		}
	}

	// Czy ta osoba ma się teraz świecić na zielono.
	// Świeci się każdy, z kim jest jeszcze coś do załatwienia (wynik, ponowne sprawdzenie, pytanie, rozmowa).
	public static bool IsHighlighted(string npcId)
	{
		if (Finished) return false;

		if (NeedsResultFrom(npcId)) return true;
		if (HasRuleQuestion(npcId)) return true;
		if (NeedsChatWith(npcId)) return true;
		return false;
	}

	// Czy trzeba jeszcze zapytać tę osobę o wynik.
	// Dotyczy zbierania wyników i ponownego sprawdzania.
	public static bool NeedsResultFrom(string npcId)
	{
		if (recheck.Contains(npcId)) return true;
		return collecting && toAsk.Contains(npcId) && !asked.Contains(npcId);
	}

	// Czy ta osoba ma pytanie o przepisy, na które jeszcze nie odpowiedziano.
	// Pytania są tylko w czasie rozmów po zebraniu wyników.
	public static bool HasRuleQuestion(string npcId)
	{
		return chatting && ruleQuestions.ContainsKey(npcId) && !rulesAnswered.Contains(npcId);
	}

	// Numer pytania o przepisy, które zada ta osoba.
	// -1, jak nie ma pytania.
	public static int RuleQuestionOf(string npcId)
	{
		if (!ruleQuestions.ContainsKey(npcId)) return -1;
		return ruleQuestions[npcId];
	}

	// Czy trzeba jeszcze pogadać z tą osobą o turnieju.
	// Losujemy 4 osoby co rundę.
	public static bool NeedsChatWith(string npcId)
	{
		return chatting && toChat.Contains(npcId) && !chatted.Contains(npcId);
	}

	// Partia, którą ta osoba grała w zbieranej rundzie (null, jak takiej nie ma)
	public static Pairing GameOf(string npcId)
	{
		if (resultsRound < 0) return null;

		foreach (Pairing pairing in Tournament.Rounds[resultsRound])
		{
			if (pairing.White.Name == npcId || pairing.Black.Name == npcId) return pairing;
		}
		return null;
	}

	// Komputer skojarzył nową rundę.
	// Wyniki 1. rundy zbieramy od razu, kolejnych dopiero po rozmowach.
	public static void OnRoundPaired()
	{
		if (Tournament.Rounds.Count == 1) StartCollecting(0);
		else CheckAdvance();

		NotifyChanged();
	}

	// Sędzia usłyszał wynik od tej osoby.
	// Jak to była ostatnia osoba, przechodzimy do rozmów.
	public static void MarkAsked(string npcId)
	{
		if (recheck.Contains(npcId))
		{
			Pairing game = GameOf(npcId);
			recheck.Remove(game.White.Name);
			recheck.Remove(game.Black.Name);
		}

		if (collecting && toAsk.Contains(npcId))
		{
			asked.Add(npcId);

			if (asked.Count >= toAsk.Count)
			{
				collecting = false;
				if (resultsRound < Tournament.MaxRounds - 1) StartChatting();
			}
		}

		NotifyChanged();
	}

	// Pogadaliśmy o turnieju, może to już wszystko w tej rundzie.
	public static void MarkChatted(string npcId)
	{
		if (!toChat.Contains(npcId)) return;

		chatted.Add(npcId);
		CheckAdvance();
		NotifyChanged();
	}

	// Dobra odpowiedź na pytanie o przepisy, może to już wszystko w tej rundzie.
	public static void AnswerRule(string npcId)
	{
		rulesAnswered.Add(npcId);
		CheckAdvance();
		NotifyChanged();
	}

	// Sprawdza wyniki wpisane do komputera przed kojarzeniem.
	// Zwraca tekst alertu albo null, jak wszystko gra.
	public static string CheckResults()
	{
		if (Tournament.Rounds.Count == 0) return null;

		int current = Tournament.Rounds.Count - 1;
		if (resultsRound != current || collecting)
		{
			return "Najpierw zbierz wyniki tej rundy od zawodników.";
		}

		if (!Tournament.IsCurrentRoundComplete)
		{
			return "Wpisz wyniki wszystkich partii.";
		}

		recheck.Clear();
		foreach (Pairing pairing in Tournament.CurrentRound)
		{
			if (pairing.Result != pairing.ActualResult)
			{
				recheck.Add(pairing.White.Name);
				recheck.Add(pairing.Black.Name);
			}
		}

		if (recheck.Count > 0)
		{
			NotifyChanged();
			return "Coś się nie zgadza w wynikach. Upewnij się jeszcze raz u podświetlonych zawodników.";
		}

		RoundsDone = current + 1;
		NotifyChanged();
		return null;
	}

	// Koniec turnieju.
	// Wszystkie wyniki się zgadzają.
	public static void Finish()
	{
		Finished = true;
		NotifyChanged();
	}

	// Nowa gra.
	// Wszystko od zera.
	public static void Reset()
	{
		resultsRound = -1;
		collecting = false;
		chatting = false;
		toAsk.Clear();
		asked.Clear();
		toChat.Clear();
		chatted.Clear();
		ruleQuestions.Clear();
		rulesAnswered.Clear();
		unusedQuestions.Clear();
		recheck.Clear();
		Finished = false;
		RoundsDone = 0;
		NotifyChanged();
	}

	// Runda się skończyła, losujemy wyniki i kogo pytać. Po jednej osobie z każdej deski, plus jedna dodatkowa.
	private static void StartCollecting(int round)
	{
		resultsRound = round;
		collecting = true;
		toAsk.Clear();
		asked.Clear();

		foreach (Pairing pairing in Tournament.Rounds[round])
		{
			pairing.ActualResult = RandomResult();

			if (UnityEngine.Random.value < 0.5f) toAsk.Add(pairing.White.Name);
			else toAsk.Add(pairing.Black.Name);
		}

		List<string> others = new List<string>();
		foreach (Player player in Tournament.Players)
		{
			if (!toAsk.Contains(player.Name)) others.Add(player.Name);
		}

		while (toAsk.Count < ResultsToCollect && others.Count > 0)
		{
			int i = UnityEngine.Random.Range(0, others.Count);
			toAsk.Add(others[i]);
			others.RemoveAt(i);
		}
	}

	// Losujemy 4 osoby do pogadania i 1-2 osoby z pytaniem o przepisy. Pytający to inne osoby niż te od rozmów.
	private static void StartChatting()
	{
		chatting = true;
		toChat.Clear();
		chatted.Clear();
		ruleQuestions.Clear();
		rulesAnswered.Clear();

		List<string> names = new List<string>();
		foreach (Player player in Tournament.Players)
		{
			names.Add(player.Name);
		}

		for (int n = 0; n < ChatsPerRound && names.Count > 0; n++)
		{
			int i = UnityEngine.Random.Range(0, names.Count);
			toChat.Add(names[i]);
			names.RemoveAt(i);
		}

		int questions = UnityEngine.Random.Range(1, 3);
		for (int n = 0; n < questions && names.Count > 0; n++)
		{
			int i = UnityEngine.Random.Range(0, names.Count);
			ruleQuestions[names[i]] = NextQuestion();
			names.RemoveAt(i);
		}
	}

	// Jak rozmowy są skończone, a następna runda skojarzona, zbieramy jej wyniki
	private static void CheckAdvance()
	{
		if (chatting && chatted.Count >= toChat.Count && rulesAnswered.Count >= ruleQuestions.Count)
		{
			chatting = false;
		}

		if (!collecting && !chatting && Tournament.Rounds.Count == resultsRound + 2)
		{
			StartCollecting(resultsRound + 1);
		}
	}

	// Losowe pytanie o przepisy, bez powtórek.
	// Jak się skończą, zaczynamy listę od nowa.
	private static int NextQuestion()
	{
		if (unusedQuestions.Count == 0)
		{
			for (int i = 0; i < RefereeDialogs.RuleQuestionCount; i++)
			{
				unusedQuestions.Add(i);
			}
		}

		int pick = UnityEngine.Random.Range(0, unusedQuestions.Count);
		int question = unusedQuestions[pick];
		unusedQuestions.RemoveAt(pick);
		return question;
	}

	// Losowanie wyniku partii (Białe wygrywają trochę częściej)
	private static Result RandomResult()
	{
		float roll = UnityEngine.Random.value;
		if (roll < 0.4f) return Result.WhiteWins;
		if (roll < 0.65f) return Result.Draw;
		return Result.BlackWins;
	}

	// Mówi reszcie gry, że coś się zmieniło (np. postacie odświeżą obwódki).
	private static void NotifyChanged()
	{
		if (Changed != null) Changed();
	}
}
