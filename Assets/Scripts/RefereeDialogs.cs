using System.Collections.Generic;

// Rozmowy w roli sędziego: wyniki, pogaduszki o turnieju i pytania o przepisy.
public static class RefereeDialogs
{
	// Imiona w narzędniku, do zdań typu "grałem z Kubą".
	private static readonly Dictionary<string, string> WithName = new Dictionary<string, string>
	{
		{ "Łukasz", "Łukaszem" },
		{ "Franek", "Frankiem" },
		{ "Michał", "Michałem" },
		{ "Kuba", "Kubą" },
		{ "Kinga", "Kingą" },
		{ "Grzesiu", "Grzesiem" },
		{ "Hubert", "Hubertem" },
		{ "Piotrek", "Piotrkiem" }
	};

	// Pytania o przepisy: treść, odpowiedzi i numer dobrej odpowiedzi.
	private static readonly string[] RuleTexts =
	{
		"Przeciwnik zrobił niedozwolony ruch, pierwszy raz w tej partii. Co teraz?",
		"Komuś na sali zadzwonił telefon w trakcie partii. Co mówią przepisy?",
		"Ta sama pozycja powtórzyła się trzy razy. Czy partia sama kończy się remisem?",
		"Ile ruchów bez bicia i bez ruchu pionkiem trzeba, żeby zgłosić remis?",
		"Skończył mi się czas, ale przeciwnikowi został sam król. Jaki jest wynik?",
		"Kiedy wolno zaproponować przeciwnikowi remis?",
		"Czy można zrobić roszadę, kiedy król jest szachowany?"
	};

	private static readonly string[][] RuleAnswers =
	{
		new string[] { "Od razu przegrywa partię", "Cofamy ruch, a ja dostaję 2 minuty", "Nic, gramy dalej" },
		new string[] { "Przegrywa partię", "Dostaje ostrzeżenie", "Traci 5 minut" },
		new string[] { "Tak, automatycznie", "Nie, wygrywa ten, kto ma więcej czasu", "Nie, zawodnik musi zgłosić remis sędziemu" },
		new string[] { "30", "50", "100" },
		new string[] { "Przegrywasz", "Remis", "Wygrywasz" },
		new string[] { "W dowolnym momencie", "Tylko kiedy przeciwnik myśli", "Po swoim ruchu, przed naciśnięciem zegara" },
		new string[] { "Nie", "Tak", "Tylko długą" }
	};

	private static readonly int[] RuleCorrect = { 1, 0, 2, 1, 1, 2, 0 };

	private static readonly string[] RuleGood =
	{
		"Aha, czyli ruch się cofa, a ja dostaję 2 minuty. A za drugi taki ruch przeciwnik przegrywa, tak?",
		"Ojej, czyli za telefon przegrywa się partię. Dobrze, że mój jest wyłączony!",
		"Czyli trzeba samemu zgłosić remis. Dobrze wiedzieć!",
		"50 ruchów każdej ze stron, zapamiętam.",
		"Remis, bo samym królem nie da się dać mata. Uff!",
		"Czyli najpierw ruch, potem propozycja remisu, a na końcu zegar. Jasne!",
		"Nie można, jasne. Najpierw trzeba się obronić przed szachem."
	};

	private static readonly string[] RuleBad =
	{
		"Hmm, na pewno? Podobno przy pierwszym razie jest kara czasowa.",
		"Na pewno? Wydaje mi się, że to dużo poważniejsza sprawa.",
		"Na pewno? Wydawało mi się, że ktoś musi o to poprosić.",
		"Hmm, chyba nie. Ta liczba jest okrągła i dość duża.",
		"Na pewno? Przecież samym królem nie da się dać mata.",
		"Hmm, chyba coś tu się nie zgadza. Liczy się kolejność ruchu i zegara.",
		"Na pewno? Król pod szachem ma chyba ważniejsze sprawy."
	};

	// Powitania w roli sędziego, każdy po swojemu.
	private static readonly Dictionary<string, string> Greetings = new Dictionary<string, string>
	{
		{ "Łukasz", "Dzień dobry! W czym mogę pomóc?" },
		{ "Franek", "Tak? Coś się stało?" },
		{ "Michał", "Dzień dobry! Może kawy?" },
		{ "Kuba", "Siema... znaczy, dzień dobry!" },
		{ "Kinga", "Dzień dobry! Coś potrzeba?" },
		{ "Grzesiu", "Hej hej, dzień dobry!" },
		{ "Hubert", "Dzień dobry! Mam nową ciekawostkę, ale to później." },
		{ "Piotrek", "Dzień dobry! Sędzia w akcji?" }
	};

	// Jak kto mówi o wyniku: wygrana, remis, przegrana.
	// {K} to kolor (białymi/czarnymi), {P} to przeciwnik (z kim).
	private static readonly Dictionary<string, string[]> ResultLines = new Dictionary<string, string[]>
	{
		{ "Łukasz", new string[] {
			"Grałem {K} z {P} i wygrałem! Ładnie to rozegrałem, co?",
			"Remis z {P}, grałem {K}. Podzieliliśmy się punktem.",
			"Przegrałem z {P}. Grałem {K} i podstawiłem wieżę w końcówce." } },
		{ "Franek", new string[] {
			"Grałem {K} z {P}. Wygrana, a jakże.",
			"Grałem {K} z {P}... remis. Następnym razem nie odpuszczę.",
			"Nawet nie pytaj... Przegrałem z {P}, a grałem {K}." } },
		{ "Michał", new string[] {
			"Grałem {K} z {P} i wygrałem! Kawa działa cuda.",
			"Grałem {K} z {P}, skończyło się remisem. Chyba za mało kawy.",
			"Przegrałem z {P}, grałem {K}. Idę po kolejną kawę." } },
		{ "Kuba", new string[] {
			"Wygrałem z {P}! Grałem {K}, długo to trwało.",
			"Znowu remis, tym razem z {P}. Grałem {K}.",
			"Grałem {K} z {P} i niestety przegrałem. Bywa." } },
		{ "Kinga", new string[] {
			"Grałam {K} z {P} i wygrałam! Mat w środku planszy.",
			"Remis. Grałam {K} z {P} i nikt nie chciał ryzykować.",
			"Przegrałam z {P}, grałam {K}. Następna będzie moja!" } },
		{ "Grzesiu", new string[] {
			"Hej hej! Grałem {K} z {P} i wygrałem!",
			"Remisik! Grałem {K} z {P}.",
			"Grałem {K} z {P}... przegrana, ale humor dopisuje!" } },
		{ "Hubert", new string[] {
			"Grałem {K} z {P} i wygrałem. Ciekawostka: to moja najkrótsza partia w tym turnieju!",
			"Grałem {K} z {P}, remis. Ciekawostka: remisów jest w szachach więcej, niż się wydaje.",
			"Przegrałem z {P}, a grałem {K}. Ciekawostka: nawet mistrzowie świata przegrywają." } },
		{ "Piotrek", new string[] {
			"Grałem {K} z {P} i wygrałem. Mat jak z mojej łamigłówki!",
			"Grałem {K} z {P}. Remis, pozycja była jak zagadka bez rozwiązania.",
			"Przegrałem z {P}, grałem {K}. Nie znalazłem najlepszego ruchu." } }
	};

	// Odpowiedzi na "jak tam turniej": dobrze, średnio, słabo. {pts} to punkty.
	private static readonly Dictionary<string, string[]> ChatLines = new Dictionary<string, string[]>
	{
		{ "Łukasz", new string[] {
			"Mam {pts} pkt, idzie lepiej, niż myślałem!",
			"{pts} pkt. Może być, ale stać mnie na więcej.",
			"Tylko {pts} pkt... muszę się wziąć w garść." } },
		{ "Franek", new string[] {
			"{pts} pkt. Prowadzę, co nie? Zaraz sprawdzę tabelę.",
			"{pts} pkt. Jeszcze wszystkich dogonię.",
			"{pts} pkt. Nie chcę o tym gadać." } },
		{ "Michał", new string[] {
			"{pts} pkt i trzecia kawa. Idealny dzień!",
			"{pts} pkt. Kawa trochę pomaga.",
			"{pts} pkt. Nawet kawa nie pomaga." } },
		{ "Kuba", new string[] {
			"{pts} pkt! Sam jestem w szoku.",
			"{pts} pkt, spokojnie, bez stresu.",
			"{pts} pkt. No cóż, gra się dla zabawy." } },
		{ "Kinga", new string[] {
			"{pts} pkt! Celuję w podium.",
			"{pts} pkt. Jeszcze wszystko przede mną.",
			"{pts} pkt. Ale obiecuję, że się odkuję!" } },
		{ "Grzesiu", new string[] {
			"{pts} pkt, hej hej! Turniej marzeń!",
			"{pts} pkt, jest dobrze!",
			"{pts} pkt, ale za to jaka atmosfera!" } },
		{ "Hubert", new string[] {
			"{pts} pkt. Ciekawostka: tyle samo miałem w zeszłym roku na koniec!",
			"{pts} pkt. Średnia jak z podręcznika.",
			"{pts} pkt. Ciekawostka: nawet Capablanca miewał słabsze dni." } },
		{ "Piotrek", new string[] {
			"{pts} pkt. Wszystko układa się jak w dobrej łamigłówce.",
			"{pts} pkt. Szukam jeszcze swojego najlepszego ruchu.",
			"{pts} pkt. Ten turniej to zagadka, której nie umiem rozwiązać." } }
	};

	public static int RuleQuestionCount
	{
		get { return RuleTexts.Length; }
	}

	// Rozmowa z zawodnikiem w roli sędziego, wszystko w jednym menu.
	// Gadamy tylko z zielonymi, a w menu są tylko sprawy, które z tą osobą zostały.
	public static DialogNode For(string npcId)
	{
		if (!Referee.IsActive) return null;
		if (!WithName.ContainsKey(npcId)) return null;

		// Z szarymi (bez niczego do załatwienia) nie rozmawiamy.
		if (!Referee.IsHighlighted(npcId)) return null;

		string greeting = Greetings[npcId];
		if (Referee.HasRuleQuestion(npcId)) greeting = "Dzień dobry! Mam pytanie o przepisy, mogę?";

		DialogNode node = new DialogNode(npcId, greeting);

		if (Referee.HasRuleQuestion(npcId))
		{
			node.Options.Add(new DialogOption("Słucham, jakie pytanie?", null, RuleQuestion(npcId)));
		}

		if (CanAskResult(npcId))
		{
			node.Options.Add(new DialogOption("Jaki wynik partii u Ciebie?", null, ResultAnswer(npcId)));
		}

		if (Referee.NeedsChatWith(npcId))
		{
			node.Options.Add(new DialogOption("Jak tam turniej?", null, ChatAnswer(npcId)));
		}

		node.Options.Add(StoryDialogs.Bye("Do widzenia!"));
		return node;
	}

	// Okno na komputerze po wpisaniu ostatnich wyników. Można jeszcze obejrzeć klasyfikację,
	// a gratulacje pokażą się po powrocie do sali.
	public static DialogNode ResultsAccepted(System.Action openStandings)
	{
		return new DialogNode("Komputer",
			"Wszystkie wyniki są wpisane i się zgadzają. Możesz obejrzeć klasyfikację końcową. Gdy skończysz, kliknij „powrót”.",
			new DialogOption("Pokaż klasyfikację końcową", openStandings),
			StoryDialogs.Bye("OK"));
	}

	// Okno na koniec turnieju sędziego.
	// Pokazuje zwycięzcę i wraca do ekranu tytułowego.
	public static DialogNode Congratulations()
	{
		List<Player> standings = GameState.Tournament.GetStandings();
		Player winner = standings[0];

		string text = "Wszystkie rundy rozegrane, a wyniki się zgadzają. Dobra robota!\n"
			+ "Zwycięzca: " + winner.Name + " (" + winner.Points.ToString("0.#") + " pkt).";

		return new DialogNode("Gratulacje! Ukończyłeś rozgrywkę.", text, new DialogOption("Wyjście", SceneLoader.ToTitle));
	}

	// Czy da się teraz spytać tę osobę o wynik, tylko jak partia z tej rundy już się skończyła.
	private static bool CanAskResult(string npcId)
	{
		Pairing game = Referee.GameOf(npcId);
		return game != null && game.ActualResult != Result.None;
	}

	// Zawodnik podaje wynik swojej partii,
	// Po "zapisuję" liczymy, że wynik jest zebrany (albo sprawdzony jeszcze raz).
	private static DialogNode ResultAnswer(string npcId)
	{
		return new DialogNode(npcId, ResultSentence(npcId, Referee.GameOf(npcId)),
			new DialogOption("Dziękuję, zapisuję.", () => Referee.MarkAsked(npcId)));
	}

	// Pytanie o przepisy od zawodnika.
	// Trzeba odpowiedzieć dobrze, żeby zaliczyć.
	private static DialogNode RuleQuestion(string npcId)
	{
		int q = Referee.RuleQuestionOf(npcId);

		return StoryDialogs.Question(npcId,
			RuleTexts[q], RuleGood[q], RuleBad[q], RuleCorrect[q],
			() => Referee.AnswerRule(npcId), "Proszę bardzo!",
			RuleAnswers[q]);
	}

	// Odpowiedź na "jak tam turniej".
	// Po niej rozmowa się liczy.
	private static DialogNode ChatAnswer(string npcId)
	{
		return new DialogNode(npcId, ChatSentence(npcId),
			new DialogOption("Powodzenia dalej!", () => Referee.MarkChatted(npcId)));
	}

	// Zdanie z wynikiem partii, każdy zawodnik mówi to po swojemu.
	// Zawsze pada kolor i przeciwnik, żeby dało się ustalić wynik.
	private static string ResultSentence(string npcId, Pairing game)
	{
		bool white = game.White.Name == npcId;

		string opponent = game.White.Name;
		if (white) opponent = game.Black.Name;

		string color = "czarnymi";
		if (white) color = "białymi";

		int line;
		if (game.ActualResult == Result.Draw) line = 1;
		else if ((game.ActualResult == Result.WhiteWins && white) || (game.ActualResult == Result.BlackWins && !white)) line = 0;
		else line = 2;

		string text = ResultLines[npcId][line];
		text = text.Replace("{K}", color);
		text = text.Replace("{P}", WithName[opponent]);
		return text;
	}

	// Odpowiedź na "jak tam turniej", każdy po swojemu.
	// Punkty bierzemy z komputera, a ton zależy od tego, jak idzie.
	private static string ChatSentence(string npcId)
	{
		Player player = null;
		foreach (Player p in GameState.Tournament.Players)
		{
			if (p.Name == npcId) player = p;
		}

		int rounds = Referee.RoundsDone;
		float points = player.Points;

		int line;
		if (rounds > 0 && points >= rounds * 0.75f) line = 0;
		else if (rounds == 0 || points >= rounds * 0.4f) line = 1;
		else line = 2;

		return ChatLines[npcId][line].Replace("{pts}", points.ToString("0.#"));
	}
}
