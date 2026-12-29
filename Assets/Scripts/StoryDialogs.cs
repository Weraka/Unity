using System.Collections.Generic;

// Wszystkie rozmowy zawodnika.
public static class StoryDialogs
{
	private static readonly string[] HubertFacts =
	{
		"Najdłuższa możliwa partia szachów to około 5949 ruchów.",
		"Słowo „szach mat” pochodzi z perskiego „szah mat” – król bezradny."
	};

	private static readonly string[] MichalFacts =
	{
		"Pierwszy oficjalny mistrz świata to Wilhelm Steinitz (1886).",
		"Liczba możliwych partii szachowych jest większa niż liczba atomów we wszechświecie."
	};

	// Ile ciekawostek kto już opowiedział.
	private static readonly Dictionary<string, int> factsHeard = new Dictionary<string, int>();

	// Odpowiedź, która kończy rozmowę
	public static DialogOption Bye(string label)
	{
		return new DialogOption(label, null);
	}

	// Z kim można teraz gadać
	public static bool CanTalk(string npcId)
	{
		if (npcId == "Kuba" || npcId == "Piotrek" || npcId == "Kinga")
		{
			return Story.GamesPlayed >= 1;
		}

		if (npcId == "Franek")
		{
			return Story.IsPuzzleSolved("Sędzia");
		}

		if (npcId == "Łukasz" || npcId == "Michał" || npcId == "Hubert" || npcId == "Sędzia" || npcId == "Grzesiu")
		{
			return true;
		}

		return false;
	}

	// Początek rozmowy z daną osobą
	public static DialogNode For(string npcId)
	{
		if (!Story.IsActive || !CanTalk(npcId)) return null;

		switch (npcId)
		{
			case "Łukasz": return Lukasz();
			case "Hubert": return Hubert();
			case "Michał": return Michal();
			case "Grzesiu": return Grzesiu();
			case "Sędzia": return Referee();
			case "Kuba": return Kuba();
			case "Piotrek": return Piotrek();
			case "Kinga": return Kinga();
			case "Franek": return Franek();
			default: return null;
		}
	}

	// Reset ciekawostek
	public static void Reset()
	{
		factsHeard.Clear();
	}

	// Okno na koniec turnieju, tekst zależy od punktów, jeśli rozwiązano też zagadkę Huberta, też o niej wspomina.
	public static DialogNode Congratulations()
	{
		float points = Story.Points;

		string text;
		if (points >= Story.TotalGames)
		{
			text = "Zwycięzca turnieju! Wygrałeś wszystkie partie. Puchar jest Twój!";
		}
		else if (points >= 2f)
		{
			text = "Na podium! Świetny turniej, zająłeś miejsce na podium.";
		}
		else
		{
			text = "Dobra walka! Nie wszystko poszło po Twojej myśli, ale za rok będzie lepiej.";
		}

		text += "\nZdobyte punkty: " + points.ToString("0.#") + "/" + Story.TotalGames + " pkt.";

		if (Story.IsPuzzleSolved("Hubert"))
			text += "\nSłyszałem też, że rozwiązałeś zagadkę Huberta. Brawo!";

		return new DialogNode("Gratulacje! Ukończyłeś rozgrywkę.", text, new DialogOption("Wyjście", SceneLoader.ToTitle));
	}

	// Łukasz, prowadzi gracza przez turniej (na start wysyła do stolika, potem komentuje partię i przypomina co robić)
	private static DialogNode Lukasz()
	{
		if (Story.Step == StoryStep.TalkToLukasz)
		{
			return new DialogNode("Łukasz",
				"O, jesteś! Na sam początek musisz rozegrać pierwszą partię. Siadaj przy desce nr " + Story.NextBoard + "!",
				new DialogOption("Jasne, już idę!", () => Story.SetStep(StoryStep.PlayGame)));
		}

		string reaction = AfterGame("",
			"Brawo za wygraną, tak trzymaj!",
			"Remis to solidny wynik.",
			"Szkoda tej partii, ale następną wygrasz.");

		string hint;
		if (Story.Step == StoryStep.ReportResult) hint = "Leć do sędziego zgłosić wynik.";
		else hint = "Twoje zadanie: " + Story.QuestText + ".";

		string text = hint;
		if (reaction != "") text = reaction + " " + hint;

		return Greeting("Łukasz", text, "Dzięki!");
	}

	// Zgłoszenie wyniku (po drugiej partii daje łamigłówkę, po trzeciej gratuluje turnieju)
	private static DialogNode Referee()
	{
		if (Story.Step == StoryStep.RefereePuzzle)
			return new DialogNode("Sędzia", "Gotowy na łamigłówkę sędziowską?",
				new DialogOption("Tak!", null, RefereePuzzle()),
				Bye("Jeszcze nie, wrócę później"));

		if (Story.Step != StoryStep.ReportResult)
			return Greeting("Sędzia", "Dzień dobry. Życzę udanego turnieju.", "Dziękuję, do widzenia!");

		int game = Story.GamesPlayed + 1;
		DialogNode after;

		if (game >= Story.TotalGames)
			after = Congratulations();
		else if (game == 1)
			after = new DialogNode("Sędzia",
				"Dziękuję, wynik zapisany. Grzesiu chciał z Tobą porozmawiać, znajdziesz go w pokoju obok.", Bye("Dziękuję, już idę!"));
		else
			after = new DialogNode("Sędzia",
				"Dziękuję, wynik zapisany. Zanim zagrasz ostatnią partię, mam dla Ciebie łamigłówkę sędziowską.",
				new DialogOption("Dawaj!", null, RefereePuzzle()),
				Bye("Może za chwilę"));

		return new DialogNode("Sędzia", "Dzień dobry. Skończyłeś partię?",
			new DialogOption("Tak. " + Story.LastGameResultText + ".", Story.ReportResult, after),
			Bye("Za chwilę wrócę"));
	}

	// Łamigłówka sędziego: dotknięta bierka (dobra odpowiedź to ta trzecia)
	private static DialogNode RefereePuzzle()
	{
		return Puzzle("Sędzia",
			"Zawodnik dotknął jednej bierki, a ruszył się inną. Jaką decyzję podejmie sędzia?",
			"Dokładnie tak! Dotknięta bierka musi zostać zagrana, a zawodnik dostaje ostrzeżenie. A, i Franek chciał z Tobą pogadać.",
			"Niestety nie. Przypomnij sobie zasadę: dotknięta bierka musi być zagrana.",
			2,
			"Ogłasza błąd",
			"Daje ostrzeżenie i partia trwa dalej",
			"Daje ostrzeżenie, a zawodnik musi zagrać bierką, którą dotknął najpierw");
	}

	// Grzesiu
	private static DialogNode Grzesiu()
	{
		if (Story.Step != StoryStep.TalkToGrzesiu)
			return Greeting("Grzesiu", "Hej, hej! Powodzenia w turnieju.", "Dzięki, nawzajem!");

		return new DialogNode("Grzesiu",
			"Hej! Słyszałem, że masz już za sobą pierwszą partię. Zanim zagrasz kolejną, rozwiąż trzy łamigłówki. Piotrek, Kinga i Kuba coś dla Ciebie mają!",
			new DialogOption("Jasne, już idę!", () => Story.SetStep(StoryStep.SolvePuzzles)));
	}

	// Franek
	private static DialogNode Franek()
	{
		if (Story.IsPuzzleSolved("Franek"))
		{
			return Greeting("Franek", "Widełki to moja ulubiona taktyka. Jeszcze kiedyś Ci je pokażę!", "Do zobaczenia!");
		}

		DialogNode puzzle = Question("Franek",
			"No to zagadka: jak nazywa się motyw taktyczny, w którym jedna bierka atakuje naraz dwie albo więcej bierek przeciwnika?",
			"Zgadza się, widełki! Mój skoczek zaatakował hetmana i wieżę naraz, a Michał mógł uratować tylko jedno.",
			"Nie, to nie to. Podpowiem: pomyśl o sztućcach.",
			0, () => Story.SolvePuzzle("Franek"), "Dzięki za opowieść!",
			"Widełki", "Związanie", "Rentgen");

		DialogNode trick = new DialogNode("Franek",
			"Mój skoczek skoczył tak, że atakował jednocześnie hetmana i wieżę. Michał się złapał za głowę!",
			new DialogOption("Sprytne! Jak się nazywa taki trik?", null, puzzle),
			Bye("Fajnie, gratulacje!"));

		DialogNode game = new DialogNode("Franek",
			"Wygrałem z Michałem! Grałem białymi i w środkowej grze zgarnąłem mu wieżę jednym ruchem.",
			new DialogOption("Jednym ruchem? Jak?", null, trick),
			Bye("Gratulacje, na razie!"));

		return new DialogNode("Franek", "O, słyszałem, że rozwiązałeś zagadkę sędziego. Nieźle!",
			new DialogOption("Dzięki! A jak Twoja partia?", null, game),
			Bye("Dzięki, na razie!"));
	}

	// Kuba 
	private static DialogNode Kuba()
	{
		if (!Story.IsPuzzleOpen("Kuba"))
		{
			if (Story.IsPuzzleSolved("Kuba")) return Greeting("Kuba", "Cześć! Moją zagadkę masz już za sobą.");
			return Greeting("Kuba", "Cześć! Zremisowałem z Kingą. Ciężka partia, do samego końca!");
		}

		DialogNode puzzle = Puzzle("Kuba",
			"Jak nazywa się ten mat?",
			"Zgadza się! To mat szewski, jeden z najszybszych matów w szachach.",
			"Nie, to nie ten. Ten mat daje hetman razem z gońcem na polu f7.",
			2,
			"Mat arabski", "Mat szybki", "Mat szewski");
		puzzle.Image = "Puzzles/szewc";

		return new DialogNode("Kuba", "Cześć! Zremisowałem z Kingą, ale widziałem dziś ciekawego mata. Zgadniesz, jak się nazywa?",
			new DialogOption("Pokaż!", null, puzzle),
			Bye("Innym razem, cześć!"));
	}

	// Piotrek 
	private static DialogNode Piotrek()
	{
		if (!Story.IsPuzzleOpen("Piotrek"))
		{
			if (Story.IsPuzzleSolved("Piotrek")) return Greeting("Piotrek", "Hej! Moją łamigłówkę masz już za sobą.");
			return Greeting("Piotrek", "Hej! Może później będę miał dla Ciebie łamigłówkę.");
		}

		DialogNode puzzle = Puzzle("Piotrek",
			"Ruch białych, mat w 1. Jaki ruch?",
			"Brawo! Wa8 to mat: własne pionki blokują króla, a goniec pilnuje pola h7.",
			"Niestety nie. Spójrz jeszcze raz na ostatnią linię czarnych…",
			0,
			"Wa8", "Wa7", "Gh7");
		puzzle.Image = "Puzzles/matw1ruch";

		return new DialogNode("Piotrek", "Hej! Lubisz łamigłówki?",
			new DialogOption("Daj mi łamigłówkę!", null, puzzle),
			Bye("Może później, na razie!"));
	}

	// Kinga 
	private static DialogNode Kinga()
	{
		if (!Story.IsPuzzleOpen("Kinga"))
		{
			if (Story.IsPuzzleSolved("Kinga")) return Greeting("Kinga", "Cześć! Moją łamigłówkę już rozwiązałeś.");
			return Greeting("Kinga", "Cześć! Zajrzyj do mnie później, może będę miała dla Ciebie zadanie.");
		}

		DialogNode puzzle = Puzzle("Kinga",
			"W jaki sposób oznacza się długą roszadę?",
			"Super! Długa roszada to O-O-O, a krótka O-O.",
			"Nie tym razem. Długa roszada jest dłuższa także w zapisie.",
			1,
			"O-O", "O-O-O", "R-D");

		return new DialogNode("Kinga", "Cześć! Mam dla Ciebie zadanie. Spróbujesz?",
			new DialogOption("Jasne!", null, puzzle),
			Bye("Nie teraz, cześć!"));
	}

	// Łamigłówka zawodnika.Dobra odpowiedź zalicza ją w fabule.
	private static DialogNode Puzzle(string npcId, string question, string goodText, string badText,
		int correct, params string[] answers)
	{
		return Question(npcId, question, goodText, badText, correct, () => Story.SolvePuzzle(npcId), "Dzięki!", answers);
	}

	// Pytanie z kilkoma odpowiedziami, jedna dobra (onCorrect odpala się po dobrej). Po złej można od razu spróbować jeszcze raz, a goodReply to pożegnanie po dobrej.
	public static DialogNode Question(string speaker, string question, string goodText, string badText,
		int correct, System.Action onCorrect, string goodReply, params string[] answers)
	{
		DialogNode puzzle = new DialogNode(speaker, question);
		DialogNode good = new DialogNode(speaker, goodText, Bye(goodReply));
		DialogNode bad = new DialogNode(speaker, badText,
			new DialogOption("Spróbuję jeszcze raz", null, puzzle),
			Bye("Wrócę później"));

		for (int i = 0; i < answers.Length; i++)
		{
			if (i == correct)
			{
				puzzle.Options.Add(new DialogOption(answers[i], onCorrect, good));
			}
			else
			{
				puzzle.Options.Add(new DialogOption(answers[i], null, bad));
			}
		}

		return puzzle;
	}

	// Rozmowa z ciekawostką (jak gracz zna już wszystkie, może wyskoczyć bonus)
	private static DialogNode WithFunFact(string name, string greeting, string[] facts, DialogNode bonus = null)
	{
		int heard = 0;
		if (factsHeard.ContainsKey(name)) heard = factsHeard[name];

		string fact = facts[heard % facts.Length];

		DialogNode node = new DialogNode(name, greeting,
			new DialogOption("Opowiedz jakąś ciekawostkę", () => factsHeard[name] = heard + 1,
				new DialogNode(name, fact, Bye("Ciekawe, dzięki!"))));

		if (bonus != null && heard >= facts.Length && !Story.IsPuzzleSolved(name))
			node.Options.Add(new DialogOption("Masz coś trudniejszego?", null, bonus));

		node.Options.Add(Bye("Na razie!"));
		return node;
	}

	// Bonus od Huberta 
	private static DialogNode HubertBonus()
	{
		DialogNode puzzle = Puzzle("Hubert",
			"Z ilu pól szachownicy skoczek atakuje aż 8 pól?",
			"Brawo! To 16 pól w środku szachownicy, od c3 do f6. Niewielu to wie!",
			"Nie. Pomyśl, jak daleko od brzegu musi stać skoczek, żeby żaden ruch nie wychodził poza planszę.",
			2,
			"4", "36", "16");

		return new DialogNode("Hubert",
			"Znasz już wszystkie moje ciekawostki! To mam dla Ciebie zagadkę dla ambitnych.",
			new DialogOption("Dawaj!", null, puzzle),
			Bye("Może innym razem"));
	}

	// Inny tekst po wygranej, remisie i przegranej
	private static string AfterGame(string beforeFirstGame, string won, string draw, string lost)
	{
		if (Story.LastGameResult == Result.WhiteWins) return won;
		if (Story.LastGameResult == Result.Draw) return draw;
		if (Story.LastGameResult == Result.BlackWins) return lost;
		return beforeFirstGame;
	}

	// Krótka rozmowa: jedna kwestia, jedna odpowiedź. Domyślnie gracz mówi Cześć!
	private static DialogNode Greeting(string name, string text, string reply = "Cześć!")
	{
		return new DialogNode(name, text, Bye(reply));
	}

	// Hubert
	private static DialogNode Hubert()
	{
		string greeting = AfterGame(
			"Siema! Fajnie, że jesteś.",
			"Siema! Słyszałem, że wygrałeś. Gratulacje!",
			"Siema! Remis to też dobry wynik.",
			"Siema! Przegrana się zdarza, głowa do góry.");

		return WithFunFact("Hubert", greeting, HubertFacts, HubertBonus());
	}

	// Michał
	private static DialogNode Michal()
	{
		string greeting = AfterGame(
			"Cześć! Kawy?",
			"Cześć! Wygraną trzeba uczcić. Kawy?",
			"Cześć! Remis? Kawa dobrze zrobi przed następną partią.",
			"Cześć! Po przegranej najlepsza jest kawa. Nalać Ci?");

		return WithFunFact("Michał", greeting, MichalFacts);
	}
}

// Jedna kwestia NPC + odpowiedzi.
public class DialogNode
{
	public string Speaker { get; }
	public string Text { get; }
	public List<DialogOption> Options { get; }

	// Opcjonalny obrazek obok tekstu (ścieżka w folderze Resources, bez rozszerzenia)
	public string Image { get; set; }

	// Kto mówi, co mówi i jakie są odpowiedzi
	public DialogNode(string speaker, string text, params DialogOption[] options)
	{
		Speaker = speaker;
		Text = text;
		Options = new List<DialogOption>(options);
	}
}

// Odpowiedź gracza. Next == null kończy rozmowę.
public class DialogOption
{
	public string Label { get; }
	public System.Action OnChoose { get; }
	public DialogNode Next { get; }

	// Napis, co się dzieje po wyborze i co dalej
	public DialogOption(string label, System.Action onChoose, DialogNode next = null)
	{
		Label = label;
		OnChoose = onChoose;
		Next = next;
	}
}
