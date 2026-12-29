using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StoryUI : MonoBehaviour
{
	public static StoryUI Instance { get; private set; }

	private static readonly HashSet<string> QuestScenes = new HashSet<string>
	{
		"TournamentHall", "Lounge", "Game", "Computer"
	};

	private static readonly HashSet<string> CounterScenes = new HashSet<string>
	{
		"TournamentHall", "Lounge"
	};

	private TMP_FontAsset font;

	private GameObject questBar;
	private TMP_Text questText;

	private GameObject counters;
	private TMP_Text gamesText;
	private TMP_Text puzzlesText;

	private GameObject dialogRoot;
	private TMP_Text speakerText;
	private TMP_Text dialogText;
	private Transform optionsParent;
	private VerticalLayoutGroup dialogLayout;
	private RawImage dialogImage;

	private const int DialogPadding = 40;
	private const int DialogImageSize = 350;

	// Tworzy UI fabuły po załadowaniu pierwszej sceny. Nie znika między scenami, więc nie trzeba go nigdzie dodawać.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Create()
	{
		GameObject go = new GameObject("StoryUI");
		DontDestroyOnLoad(go);
		go.AddComponent<StoryUI>();
	}

	// Budujemy canvas, quest, liczniki i dialog. Podpinamy odświeżanie.
	void Awake()
	{
		Instance = this;

		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 100;

		CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920, 1080);
		scaler.matchWidthOrHeight = 0.5f;

		gameObject.AddComponent<GraphicRaycaster>();

		BuildQuestBar();
		BuildCounters();
		BuildDialog();

		Story.Changed += RefreshHud;
		Referee.Changed += RefreshHud;
		SceneManager.sceneLoaded += OnSceneLoaded;
		OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
	}

	// Odpinamy eventy, inaczej usunięty obiekt dalej by je dostawał.
	void OnDestroy()
	{
		Story.Changed -= RefreshHud;
		Referee.Changed -= RefreshHud;
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	// Bierzemy font z pierwszego napisu w scenie (ma polskie znaki). Potem odświeżamy UI i ewentualnie pokazujemy wynik partii albo gratulacje.
	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		foreach (TMP_Text sample in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
		{
			if (sample.font == null || sample.transform.root == transform) continue;
			SetFont(sample.font);
			break;
		}

		HideDialog();
		RefreshHud();

		if (Referee.IsActive && Referee.Finished && QuestScenes.Contains(scene.name))
		{
			ShowDialog(RefereeDialogs.Congratulations());
			return;
		}

		if (!Story.IsActive) return;

		if (scene.name == "Game" && Story.Step == StoryStep.PlayGame)
		{
			// Jak w scenie jest przygotowana partia, to ona rządzi. Okienko tylko awaryjnie.
			ChessGame chessGame = FindAnyObjectByType<ChessGame>();
			if (chessGame == null || !chessGame.HasGame(Story.GamesPlayed))
				ShowDialog(GamePlaceholder());
		}
		else if (Story.Step == StoryStep.Finished && QuestScenes.Contains(scene.name))
			ShowDialog(StoryDialogs.Congratulations());
	}

	// Zastępcze okienko w scenie Game, jak partia nie jest jeszcze ustawiona w ChessGame.
	// Pozwala od razu wybrać wynik.
	private static DialogNode GamePlaceholder()
	{
		return new DialogNode("Partia",
			"(Tu będzie szachownica.)\nJak skończyła się Twoja " + (Story.GamesPlayed + 1) + ". partia?",
			FinishOption("Wygrałem", Result.WhiteWins),
			FinishOption("Remis", Result.Draw),
			FinishOption("Przegrałem", Result.BlackWins));
	}

	// Jedna odpowiedź w wyborze wyniku. Zapisuje wynik i wraca do sceny, z której przyszedł gracz.
	private static DialogOption FinishOption(string label, Result result)
	{
		return new DialogOption(label, () =>
		{
			Story.FinishGame(result);

			SceneLoader loader = FindAnyObjectByType<SceneLoader>();
			if (loader != null) loader.GoBack();
		});
	}

	// Pokazuje lub chowa quest i liczniki, wpisuje aktualne wartości.
	private void RefreshHud()
	{
		string scene = SceneManager.GetActiveScene().name;

		string text = null;
		if (Story.IsActive) text = Story.QuestText;
		if (Referee.IsActive) text = Referee.QuestText;

		bool questVisible = text != null && QuestScenes.Contains(scene);
		questBar.SetActive(questVisible);
		if (questVisible) questText.text = "Zadanie: " + text;

		bool countersVisible = (Story.IsActive || Referee.IsActive) && CounterScenes.Contains(scene);
		counters.SetActive(countersVisible);

		if (countersVisible && Referee.IsActive)
		{
			gamesText.text = "Rundy: " + Referee.RoundsDone + "/" + Tournament.MaxRounds;
			puzzlesText.text = "Pytania o przepisy: " + Referee.RulesAnswered + "/" + Referee.RulesTotal;
			puzzlesText.gameObject.SetActive(Referee.ShowRuleCounter);
		}
		else if (countersVisible)
		{
			gamesText.text = "Rozegrane partie: " + Story.GamesPlayed + "/" + Story.TotalGames;
			puzzlesText.text = "Łamigłówki: " + Story.PuzzlesSolved + "/" + Story.PuzzlesNeeded;
			puzzlesText.gameObject.SetActive(Story.ShowPuzzleCounter);
		}
	}

	// Pokazuje kwestię NPC i odpowiedzi. Klik w odpowiedź robi akcję i idzie dalej albo zamyka dialog.
	public void ShowDialog(DialogNode node)
	{
		if (node == null)
		{
			HideDialog();
			return;
		}

		speakerText.text = node.Speaker;
		dialogText.text = node.Text;
		SetDialogImage(node.Image);

		foreach (Transform child in optionsParent) Destroy(child.gameObject);

		foreach (DialogOption option in node.Options)
		{
			CreateButton(optionsParent, option.Label, () =>
			{
				if (option.OnChoose != null) option.OnChoose();
				ShowDialog(option.Next);
			});
		}

		dialogRoot.SetActive(true);
	}

	// Obrazek po prawej stronie okna. Tekst i odpowiedzi zwężają się, żeby na niego nie wchodzić.
	private void SetDialogImage(string path)
	{
		Texture2D texture = null;
		if (!string.IsNullOrEmpty(path))
		{
			texture = Resources.Load<Texture2D>(path);
			if (texture == null) Debug.LogWarning("Brak obrazka w Resources: " + path);
		}

		dialogImage.texture = texture;
		dialogImage.gameObject.SetActive(texture != null);

		int right = DialogPadding;
		if (texture != null) right += DialogImageSize + 30;
		dialogLayout.padding = new RectOffset(DialogPadding, right, 25, 25);
	}

	// Zamyka dialog (działa też, jak okna jeszcze nie ma)
	public void HideDialog()
	{
		if (dialogRoot != null) dialogRoot.SetActive(false);
	}

	// Pasek questa na dole ekranu
	private void BuildQuestBar()
	{
		questBar = CreatePanel("QuestBar", transform, new Color(0.1f, 0.08f, 0.05f, 0.85f));
		RectTransform rt = (RectTransform)questBar.transform;
		rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
		rt.pivot = new Vector2(0.5f, 0f);
		rt.anchoredPosition = new Vector2(0, 20);
		rt.sizeDelta = new Vector2(700, 70);
		questBar.GetComponent<Image>().raycastTarget = false;

		questText = CreateText("Text", questBar.transform, 34, TextAlignmentOptions.Center);
		questText.color = new Color(1f, 0.85f, 0.4f);
		Stretch(questText.rectTransform, 10);
	}

	// Liczniki w lewym górnym rogu
	private void BuildCounters()
	{
		counters = CreatePanel("Counters", transform, new Color(0.1f, 0.08f, 0.05f, 0.85f));
		RectTransform rt = (RectTransform)counters.transform;
		rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(20, -20);
		rt.sizeDelta = new Vector2(420, 110);
		counters.GetComponent<Image>().raycastTarget = false;

		VerticalLayoutGroup layout = counters.AddComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(20, 20, 12, 12);
		layout.spacing = 6;
		layout.childControlWidth = layout.childControlHeight = true;
		layout.childForceExpandWidth = layout.childForceExpandHeight = true;

		gamesText = CreateText("Games", counters.transform, 32, TextAlignmentOptions.Left);
		puzzlesText = CreateText("Puzzles", counters.transform, 32, TextAlignmentOptions.Left);
		gamesText.color = puzzlesText.color = new Color(1f, 0.85f, 0.4f);
	}

	// Okno dialogu: kto mówi, tekst i odpowiedzi.Ciemne tło blokuje klikanie w podłogę w trakcie rozmowy.
	private void BuildDialog()
	{
		dialogRoot = CreatePanel("Dialog", transform, new Color(0, 0, 0, 0.35f));
		Stretch((RectTransform)dialogRoot.transform, 0);

		GameObject box = CreatePanel("Box", dialogRoot.transform, new Color(0.96f, 0.91f, 0.8f, 0.97f));
		RectTransform boxRt = (RectTransform)box.transform;
		boxRt.anchorMin = new Vector2(0.15f, 0.04f);
		boxRt.anchorMax = new Vector2(0.85f, 0.42f);
		boxRt.offsetMin = boxRt.offsetMax = Vector2.zero;

		VerticalLayoutGroup layout = box.AddComponent<VerticalLayoutGroup>();
		dialogLayout = layout;
		layout.padding = new RectOffset(DialogPadding, DialogPadding, 25, 25);
		layout.spacing = 12;
		layout.childControlWidth = layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;

		speakerText = CreateText("Speaker", box.transform, 43, TextAlignmentOptions.Left);
		speakerText.fontStyle = FontStyles.Bold;
		speakerText.color = new Color(0.45f, 0.2f, 0.05f);

		dialogText = CreateText("Text", box.transform, 37, TextAlignmentOptions.TopLeft);
		dialogText.color = new Color(0.15f, 0.1f, 0.05f);
		AutoSize(dialogText);

		// Tekst bierze tyle miejsca, ile zostało, a nie ile chce.
		LayoutElement textLayout = dialogText.gameObject.AddComponent<LayoutElement>();
		textLayout.minHeight = 0;
		textLayout.preferredHeight = 0;
		textLayout.flexibleHeight = 1;

		GameObject options = new GameObject("Options", typeof(RectTransform));
		options.transform.SetParent(box.transform, false);
		VerticalLayoutGroup optionsLayout = options.AddComponent<VerticalLayoutGroup>();
		optionsLayout.spacing = 8;
		optionsLayout.childControlWidth = optionsLayout.childControlHeight = true;
		optionsLayout.childForceExpandWidth = true;
		optionsLayout.childForceExpandHeight = false;
		optionsParent = options.transform;

		GameObject image = new GameObject("Image", typeof(RectTransform));
		image.transform.SetParent(box.transform, false);
		image.AddComponent<LayoutElement>().ignoreLayout = true;
		dialogImage = image.AddComponent<RawImage>();
		dialogImage.raycastTarget = false;
		RectTransform imageRt = dialogImage.rectTransform;
		imageRt.anchorMin = imageRt.anchorMax = imageRt.pivot = new Vector2(1f, 0.5f);
		imageRt.anchoredPosition = new Vector2(-DialogPadding, 0);
		imageRt.sizeDelta = new Vector2(DialogImageSize, DialogImageSize);
		image.SetActive(false);

		dialogRoot.SetActive(false);
	}

	// Brązowy przycisk z odpowiedzią
	private void CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
	{
		GameObject go = CreatePanel("Option", parent, new Color(0.55f, 0.35f, 0.15f));
		go.AddComponent<LayoutElement>().preferredHeight = 56;

		Button button = go.AddComponent<Button>();
		button.onClick.AddListener(onClick);

		TMP_Text text = CreateText("Label", go.transform, 35, TextAlignmentOptions.Left);
		AutoSize(text);
		text.text = "› " + label;
		text.color = Color.white;
		Stretch(text.rectTransform, 16);
	}

	// Obiekt UI z kolorowym tłem (do paska, okna i przycisków)
	private GameObject CreatePanel(string name, Transform parent, Color color)
	{
		GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);
		go.GetComponent<Image>().color = color;
		return go;
	}

	// Nowy napis TMP
	private TMP_Text CreateText(string name, Transform parent, float size, TextAlignmentOptions align)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.transform.SetParent(parent, false);
		TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
		if (font != null) text.font = font;
		text.fontSize = size;
		text.alignment = align;
		text.raycastTarget = false;
		return text;
	}

	// Czcionka zmniejsza się sama, jak tekst się nie mieści (max to obecny rozmiar, min połowa)
	private static void AutoSize(TMP_Text text)
	{
		text.fontSizeMax = text.fontSize;
		text.fontSizeMin = text.fontSize * 0.5f;
		text.enableAutoSizing = true;
	}

	// Zmienia font we wszystkich napisach
	private void SetFont(TMP_FontAsset newFont)
	{
		if (font == newFont) return;
		font = newFont;
		foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(true)) t.font = font;
	}

	// Rozciąga obiekt zgodnie z rodzicem
	private static void Stretch(RectTransform rt, float padding)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(padding, 0);
		rt.offsetMax = new Vector2(-padding, 0);
	}
}
