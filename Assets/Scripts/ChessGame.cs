using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Wynik partii z punktu widzenia gracza.
public enum GameOutcome
{
	Wygrana,
	Remis,
	Przegrana
}

// Jeden przycisk z ruchem do wyboru.
[System.Serializable]
public class MoveChoice
{
	[Tooltip("Napis na przycisku, np. \"Hd5\". Puste = przycisk schowany.")]
	public string label;

	[Tooltip("Nazwa pozycji, która pokaże się po tym ruchu.")]
	public string next;
}

// Jedna pozycja w partii: zdjęcie planszy i ruchy do wyboru.
[System.Serializable]
public class GamePosition
{
	[Tooltip("Nazwa pozycji. Po niej przyciski wiedzą, gdzie przejść.")]
	public string name;

	public Sprite image;

	[Tooltip("Tekst nad przyciskami, np. \"Twój ruch. Co grasz?\"")]
	[TextArea] public string text;

	[Tooltip("Do trzech ruchów. Jak wszystkie są puste, to koniec partii.")]
	public MoveChoice[] choices = new MoveChoice[3];

	[Tooltip("Liczy się tylko w pozycji końcowej (bez ruchów).")]
	public GameOutcome outcome;
}

// Cała jedna partia, czyli lista pozycji. Pierwsza na liście to pozycja startowa.
[System.Serializable]
public class GameScript
{
	public string name;
	public GamePosition[] positions;
}

// Scena Game. Tło, strzałka i menu są stałe, a tu podmieniamy tylko zdjęcie planszy i przyciski.
public class ChessGame : MonoBehaviour
{
	// Pułapka Blackburne'a: druga partia (liczona od zera) i ruch, który ją zaczyna.
	private const int TrapGame = 1;
	private const string TrapMove = "Hg5";

	// Po ilu złych odpowiedziach pokazujemy podpowiedź.
	private const int HintAfter = 3;

	// Odstęp tekstu od przycisku pod nim i górna granica tekstu (licząc od środka ekranu, tuż pod menu).
	private const float DescriptionGap = 25f;
	private const float DescriptionTop = 390f;

	[Tooltip("Obrazek na środku, w którym podmieniamy zdjęcia pozycji.")]
	[SerializeField] private Image boardImage;

	[Tooltip("Tekst z opisem pozycji (można zostawić puste).")]
	[SerializeField] private TMP_Text description;

	[Tooltip("Trzy przyciski z ruchami, od góry.")]
	[SerializeField] private Button[] choiceButtons = new Button[3];

	[Tooltip("Partie po kolei: pierwsza, druga, trzecia.")]
	[SerializeField] private GameScript[] games;

	// Miejsce w trwającej partii. Statyczne, więc zostaje po wyjściu do Menu albo Pomocy.
	private static int savedGame = -1;
	private static string savedPosition;
	private static bool trapPlayed;

	private GamePosition current;
	private GamePosition afterComment;
	private string defaultText;
	private float defaultFontSize;
	private TMP_InputField answerField;
	private MoveQuestion question;
	private int wrongAnswers;

	// Podpinamy kliknięcia do przycisków.
	// Każdy przycisk pamięta swój numer.
	void Awake()
	{
		for (int i = 0; i < choiceButtons.Length; i++)
		{
			if (choiceButtons[i] == null) continue;
			int index = i;
			choiceButtons[i].onClick.AddListener(() => Choose(index));
		}

		if (description == null) description = FindDescription();
		if (description != null)
		{
			defaultText = description.text;
			defaultFontSize = description.fontSize;
			FitDescription();
		}
	}

	// Na start pokazujemy pierwszą pozycję partii, którą teraz gra gracz, albo tę, z której wyszedł do Menu.
	// Jak nic nie ma do grania, chowamy przyciski.
	void Start()
	{
		GameScript game = CurrentGame();
		if (game == null || !Story.IsActive || Story.Step != StoryStep.PlayGame)
		{
			HideButtons();
			return;
		}

		GamePosition saved = null;
		if (savedGame == Story.GamesPlayed) saved = Find(savedPosition);

		if (saved == null)
		{
			ForgetProgress();
			saved = game.positions[0];
		}
		Show(saved);
	}

	// Jak opis nie jest podpięty w Inspectorze, bierzemy napis leżący obok planszy ("Wybierz posunięcie").
	private TMP_Text FindDescription()
	{
		if (boardImage == null) return null;
		foreach (Transform child in boardImage.transform.parent)
		{
			TMP_Text text = child.GetComponent<TMP_Text>();
			if (text != null) return text;
		}
		return null;
	}

	// Dopasowuje pole tekstu do miejsca między przyciskiem menu a pierwszym ruchem, żeby nic nie zasłaniało.
	private void FitDescription()
	{
		if (choiceButtons.Length == 0 || choiceButtons[0] == null) return;

		RectTransform rt = description.rectTransform;
		RectTransform button = (RectTransform)choiceButtons[0].transform;
		if (button.parent != rt.parent) return;

		float bottom = button.localPosition.y + button.rect.yMax + DescriptionGap;
		float top = Mathf.Min(rt.localPosition.y + rt.rect.yMax, DescriptionTop);
		if (top <= bottom) return;

		rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, top - bottom);
		Vector3 position = rt.localPosition;
		position.y = bottom + rt.rect.height * rt.pivot.y;
		rt.localPosition = position;
	}

	// Wpisuje tekst nad przyciskami. Pusty przywraca "Wybierz posunięcie".
	private void SetDescription(string text)
	{
		if (description == null) return;

		if (string.IsNullOrEmpty(text))
		{
			description.enableAutoSizing = false;
			description.fontSize = defaultFontSize;
			description.text = defaultText;
			return;
		}

		description.enableAutoSizing = true;
		description.fontSizeMax = 44;
		description.fontSizeMin = 18;
		description.text = text;
	}

	// Zapomina miejsce w partii. Wołane na koniec partii i przy nowej grze.
	public static void ForgetProgress()
	{
		savedGame = -1;
		savedPosition = null;
		trapPlayed = false;
	}

	// Czy jest przygotowana partia o tym numerze (liczonym od zera).
	// StoryUI sprawdza to, zanim pokaże zastępcze okienko z wynikiem.
	public bool HasGame(int number)
	{
		if (games == null || number < 0 || number >= games.Length) return false;
		if (games[number] == null || games[number].positions == null) return false;
		return games[number].positions.Length > 0;
	}

	// Partia dla aktualnego numeru z fabuły.
	// Null, jak jej nie ma w Inspectorze.
	private GameScript CurrentGame()
	{
		if (!HasGame(Story.GamesPlayed)) return null;
		return games[Story.GamesPlayed];
	}

	// Ustawia zdjęcie i tekst, a pod nimi przyciski z ruchami albo pole do wpisania ruchu.
	private void Show(GamePosition position)
	{
		current = position;
		savedGame = Story.GamesPlayed;
		savedPosition = position.name;
		afterComment = null;
		wrongAnswers = 0;
		question = GameTexts.QuestionFor(ImageName(position));

		if (boardImage != null) boardImage.sprite = position.image;
		string text = PositionText(position);
		if (trapPlayed && IsEnd(position)) text = GameTexts.BlackburneTrap;
		if (question == null && IsEnd(position)) text = WithResult(position, text);
		SetDescription(text);

		if (question != null) ShowAnswerField();
		else ShowChoices(position);
	}

	// Komunikat o wyniku partii, a pod nim opis pozycji, jeśli jest.
	private static string WithResult(GamePosition position, string text)
	{
		string result = "Remis! Dostajesz pół punktu.";
		if (position.outcome == GameOutcome.Wygrana) result = "Wygrana! Dostajesz 1 punkt.";
		if (position.outcome == GameOutcome.Przegrana) result = "Przegrana. Tym razem bez punktu.";

		result = "<b>" + result + "</b>";
		if (string.IsNullOrEmpty(text)) return result;
		return result + "\n" + text;
	}

	// Tekst z Inspectora, a jak go nie ma, to z GameTexts.
	private static string PositionText(GamePosition position)
	{
		if (!string.IsNullOrEmpty(position.text)) return position.text;
		return GameTexts.TextFor(ImageName(position), position.name);
	}

	// Nazwa zdjęcia bez końcówki "_0", którą Unity dodaje do sprite'a.
	private static string ImageName(GamePosition position)
	{
		if (position.image == null) return "";
		string name = position.image.name;
		if (name.EndsWith("_0")) name = name.Substring(0, name.Length - 2);
		return name;
	}

	// Pole do wpisania ruchu w miejscu pierwszego przycisku, a pod nim "Sprawdź".
	private void ShowAnswerField()
	{
		HideButtons();
		if (answerField == null) answerField = CreateAnswerField();
		answerField.text = "";
		answerField.gameObject.SetActive(true);
		SetButton(1, "Sprawdź");
		answerField.ActivateInputField();
	}

	// Budujemy pole z kodu, o rozmiarze i foncie takim jak przycisk.
	private TMP_InputField CreateAnswerField()
	{
		RectTransform slot = (RectTransform)choiceButtons[0].transform;
		GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
		go.name = "AnswerField";
		go.transform.SetParent(slot.parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = slot.anchorMin;
		rt.anchorMax = slot.anchorMax;
		rt.pivot = slot.pivot;
		rt.anchoredPosition = slot.anchoredPosition;
		rt.sizeDelta = slot.sizeDelta;

		TMP_InputField field = go.GetComponent<TMP_InputField>();
		TMP_Text buttonText = choiceButtons[0].GetComponentInChildren<TMP_Text>(true);
		if (buttonText != null) field.fontAsset = buttonText.font;
		field.pointSize = 34;
		field.characterLimit = 10;
		((TMP_Text)field.placeholder).text = "Wpisz ruch";
		field.onSubmit.AddListener(typed => CheckAnswer());
		return field;
	}

	// Sprawdza wpisany ruch. Po złym można próbować dalej, a po kilku jest podpowiedź.
	private void CheckAnswer()
	{
		if (question == null || string.IsNullOrWhiteSpace(answerField.text)) return;

		if (question.IsCorrect(answerField.text))
		{
			question = null;
			string praise = "Brawo! To dobry ruch.";
			if (IsEnd(current)) praise = WithResult(current, praise);
			SetDescription(praise);
			ShowChoices(current);
			return;
		}

		wrongAnswers++;
		string text = "To nie ten ruch, spróbuj jeszcze raz.\n" + PositionText(current);
		if (wrongAnswers >= HintAfter) text += "\nPodpowiedź: " + question.Hint;
		SetDescription(text);
		ShowAnswerField();
	}

	// Napisy na przyciskach.
	// Pozycja bez ruchów to koniec partii, wtedy jest jeden przycisk "Zakończ partię".
	private void ShowChoices(GamePosition position)
	{
		if (answerField != null) answerField.gameObject.SetActive(false);

		if (IsEnd(position))
		{
			HideButtons();
			SetButton(0, "Zakończ partię");
			return;
		}

		for (int i = 0; i < choiceButtons.Length; i++)
		{
			string label = "";
			if (position.choices != null && i < position.choices.Length && position.choices[i] != null)
				label = position.choices[i].label;
			SetButton(i, label);
		}
	}

	// Klik w przycisk numer index.
	// Albo przechodzimy do następnej pozycji, albo kończymy partię.
	private void Choose(int index)
	{
		if (current == null) return;

		if (question != null)
		{
			CheckAnswer();
			return;
		}

		if (afterComment != null)
		{
			Show(afterComment);
			return;
		}

		if (IsEnd(current))
		{
			Finish(current.outcome);
			return;
		}

		MoveChoice choice = current.choices[index];
		GamePosition next = Find(choice.next);
		if (next == null)
		{
			Debug.LogWarning("ChessGame: nie ma pozycji o nazwie \"" + choice.next + "\".");
			return;
		}

		if (Story.GamesPlayed == TrapGame && choice.label.Trim() == TrapMove) trapPlayed = true;

		string comment = GameTexts.MoveCommentFor(ImageName(current), choice.label);
		if (comment != null)
		{
			afterComment = next;
			savedPosition = next.name; // ruch już zagrany, wyjście do Menu go nie cofnie
			SetDescription(comment);
			HideButtons();
			SetButton(0, "Dalej");
			return;
		}

		Show(next);
	}

	// Zapisuje wynik w fabule i wraca do sali.
	// Wygrana gracza liczy się jak wygrana białych, tak jak wcześniej.
	private void Finish(GameOutcome outcome)
	{
		Result result = Result.Draw;
		if (outcome == GameOutcome.Wygrana) result = Result.WhiteWins;
		if (outcome == GameOutcome.Przegrana) result = Result.BlackWins;

		ForgetProgress();
		Story.FinishGame(result);

		SceneLoader loader = FindAnyObjectByType<SceneLoader>();
		if (loader != null) loader.GoBack();
	}

	// Szuka pozycji po nazwie w aktualnej partii.
	// Wielkość liter i spacje na brzegach nie mają znaczenia.
	private GamePosition Find(string positionName)
	{
		GameScript game = CurrentGame();
		if (game == null || positionName == null) return null;

		string wanted = positionName.Trim().ToLower();
		for (int i = 0; i < game.positions.Length; i++)
		{
			GamePosition p = game.positions[i];
			if (p != null && p.name != null && p.name.Trim().ToLower() == wanted) return p;
		}
		return null;
	}

	// Pozycja końcowa to taka, w której nie ma żadnego ruchu z napisem.
	// Wtedy liczy się jej pole outcome.
	private static bool IsEnd(GamePosition position)
	{
		if (position.choices == null) return true;
		for (int i = 0; i < position.choices.Length; i++)
		{
			if (position.choices[i] != null && !string.IsNullOrEmpty(position.choices[i].label)) return false;
		}
		return true;
	}

	// Wpisuje napis na przycisk i go pokazuje.
	// Pusty napis chowa przycisk.
	private void SetButton(int index, string label)
	{
		if (index >= choiceButtons.Length || choiceButtons[index] == null) return;

		Button button = choiceButtons[index];
		button.gameObject.SetActive(!string.IsNullOrEmpty(label));

		TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
		if (text != null) text.text = label;
	}

	// Chowa wszystkie przyciski z ruchami.
	// Używane na koniec partii i jak nie ma czego grać.
	private void HideButtons()
	{
		for (int i = 0; i < choiceButtons.Length; i++)
		{
			if (choiceButtons[i] != null) choiceButtons[i].gameObject.SetActive(false);
		}
	}
}
