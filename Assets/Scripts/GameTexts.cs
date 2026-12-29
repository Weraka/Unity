using System.Collections.Generic;

// Pytanie, na które gracz sam wpisuje ruch.
public class MoveQuestion
{
	public string Hint { get; }
	private readonly string[] answers;

	// Podpowiedź i wszystkie poprawne odpowiedzi
	public MoveQuestion(string hint, params string[] answers)
	{
		Hint = hint;
		this.answers = answers;
	}

	// Czy wpisany ruch jest jednym z poprawnych
	public bool IsCorrect(string typed)
	{
		string move = Normalize(typed);
		foreach (string answer in answers)
		{
			if (Normalize(answer) == move) return true;
		}
		return false;
	}

	// Hxc6#, Hc6 i "h x c6" to ten sam ruch, więc wycinamy znaki dodatkowe i nie patrzymy na wielkość liter.
	private static string Normalize(string move)
	{
		if (move == null) return "";

		string result = "";
		foreach (char c in move.ToLowerInvariant())
		{
			if (char.IsWhiteSpace(c) || c == 'x' || c == '+' || c == '#' || c == '-') continue;
			result += c;
		}
		return result;
	}
}

// Teksty do partii w scenie Game. Kluczem jest nazwa zdjęcia pozycji (bez rozszerzenia).
public static class GameTexts
{
	// Koniec drugiej partii po Hg5
	public const string BlackburneTrap =
		"Partia zakończona w debiucie z powodu zastosowania pułapki debiutowej Blackburne'a.";

	private const string Repetition =
		"W pozycji razem z przeciwnikiem powtórzono parokrotnie pozycję, co doprowadziło do remisu.";

	private const string DrawAgreed =
		"Pozycja jest wyrównana, więc obaj zawodnicy zgodzili się na remis.";

	private const string SecondFork =
		"Ruch gońcem spowodował, że przeciwnik zrobił nam drugie widełki, i doprowadziło to do zamatowania naszego króla.";

	// Teksty nad przyciskami. Jak jedno zdjęcie jest w kilku pozycjach, klucz to "zdjęcie/nazwa pozycji".
	private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
	{
		{ "poz3.1.2.2", "Po intensywnej rozgrywce, jaki ruch kończy partię?" },
		{ "poktruchumat", "Jaki ruch prowadzi do wygranej?" },
		{ "czymozliwymatpog3", "Który ruch zamatuje białego króla?" },
		{ "matpobledzie", "Wymuszony ruch doprowadził niestety do zamatowania twojego króla." },
		{ "mathh2", "Po ruchu wieżą czarny odciągnął hetmana, który bronił pola f2, co doprowadziło do zamatowania twojego króla." },
		{ "poz1.2.2.2.1.remiss", "Przeciwnik poświęcił swoją wieżę za skoczka, ale w końcówce zagrał niedokładnie i masz teraz szansę zremisować partię. Który ruch do tego prowadzi?" },
		{ "poz1.2.2.2.mat/Gd2", SecondFork },
		{ "poz1.2.2.2.mat/Ge3", SecondFork },
		{ "pozsb5", "Para gońców okazała się bardzo silna i niestety nie udało się wygrać." },
		{ "pozprzegranapogf1", "Ruch gońcem okazał się stratą figury i nie udało się jej odrobić." },
		{ "poz1.2.2.1.2.1mat", "Przeciwnik zastosował związanie po linii d i pozwoliło mu to zdobyć skoczka." },
		{ "poz1.2.2.1.2.3remis", "Pat. Wynik partii to remis." },
		{ "poz1.2.2.1.2.2wygr", "Po którym ruchu białych czarny król zostanie zamatowany?" },
		{ "powe1", "Remis z powodu niewystarczającego materiału do mata." },
		{ "poz11.21.32.41", DrawAgreed },
		{ "poz11.21.32.42", DrawAgreed },
		{ "powtpof3", Repetition },
		{ "powtpoz", Repetition },
		{ "wiecznyszach", Repetition }
	};

	// Pozycje, w których gracz wpisuje ruch. Odpowiedzi też po angielsku (Q, N).
	private static readonly Dictionary<string, MoveQuestion> Questions = new Dictionary<string, MoveQuestion>
	{
		{ "poz3.1.2.2", new MoveQuestion("mata daje skoczek albo pionek.", "Sc4#", "a5#", "Nc4#") },
		{ "poktruchumat", new MoveQuestion("poszukaj bicia hetmanem.", "Hxc6", "Qxc6") },
		// Najprostsze jest a6, ale Kb8 też remisuje.
		{ "poz1.2.2.2.1.remiss", new MoveQuestion("najprościej ruszyć pionkiem.", "a6", "Kb8") },
		{ "poz1.2.2.1.2.2wygr", new MoveQuestion("mata daje hetman.", "He7#", "Hg8#", "Qe7#", "Qg8#") }
	};

	// Komentarze do ruchów: "zdjęcie/ruch" i tekst, który widać po kliknięciu, przed następną pozycją.
	private static readonly Dictionary<string, string> MoveComments = new Dictionary<string, string>
	{
		{ "poz3/Sxf7", "Wykorzystałeś widełki!" },
		{ "poz3.2.1/Gg5", "Wykorzystałeś rożen – sytuację, w której z przodu jest atakowana bierka wyższej wartości od bierki stojącej za nią." },
		{ "poz3.2.1.2/gxh3", "To było nieprawidłowe posunięcie. Nie można zbić z powodu odsłonięcia szacha. Jeśli możemy się ruszyć dotkniętą bierką, musimy się nią ruszyć w inny sposób." }
	};

	// Tekst do pozycji albo null. Najpierw szukamy tekstu dla konkretnej nazwy, potem dla samego zdjęcia.
	public static string TextFor(string image, string position)
	{
		if (position != null)
		{
			string key = image + "/" + position.Trim();
			if (Texts.ContainsKey(key)) return Texts[key];
		}

		if (!Texts.ContainsKey(image)) return null;
		return Texts[image];
	}

	// Pytanie do zdjęcia albo null
	public static MoveQuestion QuestionFor(string image)
	{
		if (!Questions.ContainsKey(image)) return null;
		return Questions[image];
	}

	// Komentarz do ruchu albo null
	public static string MoveCommentFor(string image, string move)
	{
		string key = image + "/" + move.Trim();
		if (!MoveComments.ContainsKey(key)) return null;
		return MoveComments[key];
	}
}
