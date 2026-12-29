using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Klasyfikacja końcowa na komputerze sędziego, otwierana przyciskiem
// Tabela na cały ekran: miejsce, nr startowy, zawodnik, punkty i wyniki z każdej rundy
public class FinalStandings : MonoBehaviour
{
	[SerializeField] private Button openButton;

	// Jak puste, bierzemy czcionkę z napisu na przycisku
	[SerializeField] private TMP_FontAsset font;

	[Header("Kolory")]
	[SerializeField] private Color backgroundColor = new Color(0.96f, 0.91f, 0.82f);
	[SerializeField] private Color headerColor = new Color(0.40f, 0.25f, 0.12f);
	[SerializeField] private Color whiteCellColor = Color.white;
	[SerializeField] private Color blackCellColor = new Color(0.55f, 0.35f, 0.15f);
	[SerializeField] private Color emptyCellColor = new Color(0.85f, 0.80f, 0.72f);

	private GameObject overlay;
	private TMP_Text title;
	private Transform table;

	private Tournament Tournament
	{
		get { return GameState.Tournament; }
	}

	// Podpinamy przycisk. Okno budujemy dopiero przy pierwszym otwarciu
	void Start()
	{
		if (font == null)
		{
			TMP_Text label = openButton.GetComponentInChildren<TMP_Text>();
			if (label != null) font = label.font;
		}

		openButton.onClick.AddListener(Open);
	}

	// Pokazuje okno z aktualną tabelą. Tabela jest liczona od nowa za każdym razem, więc zawsze pokazuje najnowsze wyniki
	public void Open()
	{
		if (overlay == null) BuildWindow();

		FillTable();
		overlay.SetActive(true);
	}

	// Chowa okno.
	public void Close()
	{
		overlay.SetActive(false);
	}

	// Osobny canvas na cały ekran z tytułem, miejscem na tabelę i przyciskiem Zamknij
	private void BuildWindow()
	{
		overlay = new GameObject("KlasyfikacjaKoncowa", typeof(RectTransform));

		Canvas canvas = overlay.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 50;

		CanvasScaler scaler = overlay.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920, 1080);
		scaler.matchWidthOrHeight = 0.5f;

		overlay.AddComponent<GraphicRaycaster>();

		GameObject background = CreatePanel("Tlo", overlay.transform, backgroundColor);
		SetRect(background.GetComponent<RectTransform>(), 0, 0, 0, 0);

		title = CreateText("Tytul", background.transform, 56, TextAlignmentOptions.Center);
		title.fontStyle = FontStyles.Bold;
		title.color = headerColor;
		RectTransform titleRect = title.rectTransform;
		titleRect.anchorMin = new Vector2(0, 1);
		titleRect.anchorMax = new Vector2(1, 1);
		titleRect.pivot = new Vector2(0.5f, 1);
		titleRect.offsetMin = new Vector2(40, -110);
		titleRect.offsetMax = new Vector2(-40, -20);

		GameObject tableObject = new GameObject("Tabela", typeof(RectTransform));
		tableObject.transform.SetParent(background.transform, false);
		SetRect(tableObject.GetComponent<RectTransform>(), 60, 60, 120, 130);

		VerticalLayoutGroup layout = tableObject.AddComponent<VerticalLayoutGroup>();
		layout.spacing = 4;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;
		table = tableObject.transform;

		GameObject closeObject = CreatePanel("Zamknij", background.transform, headerColor);
		RectTransform closeRect = closeObject.GetComponent<RectTransform>();
		closeRect.anchorMin = new Vector2(0.5f, 0);
		closeRect.anchorMax = new Vector2(0.5f, 0);
		closeRect.pivot = new Vector2(0.5f, 0);
		closeRect.sizeDelta = new Vector2(300, 70);
		closeRect.anchoredPosition = new Vector2(0, 30);

		Button closeButton = closeObject.AddComponent<Button>();
		closeButton.onClick.AddListener(Close);

		TMP_Text closeText = CreateText("Napis", closeObject.transform, 36, TextAlignmentOptions.Center);
		closeText.text = "Zamknij";
		closeText.color = Color.white;
		SetRect(closeText.rectTransform, 0, 0, 0, 0);
	}

	// Czyści tabelę i wpisuje nagłówek oraz po jednym wierszu na zawodnika, w kolejności z tabeli wyników
	private void FillTable()
	{
		for (int i = table.childCount - 1; i >= 0; i--)
		{
			GameObject old = table.GetChild(i).gameObject;
			old.transform.SetParent(null, false);
			Destroy(old);
		}

		int roundsPlayed = Tournament.Rounds.Count;
		bool finished = roundsPlayed == Tournament.MaxRounds && Tournament.IsCurrentRoundComplete;

		if (finished) title.text = "Klasyfikacja końcowa";
		else if (roundsPlayed == 0) title.text = "Klasyfikacja (turniej jeszcze się nie zaczął)";
		else title.text = "Klasyfikacja po " + roundsPlayed + ". rundzie";

		AddHeaderRow();

		List<Player> standings = Tournament.GetStandings();
		for (int i = 0; i < standings.Count; i++)
		{
			AddPlayerRow(i + 1, standings[i]);
		}
	}

	// Pierwszy wiersz z nazwami kolumn
	private void AddHeaderRow()
	{
		Transform row = CreateRow();

		AddCell(row, "Miejsce", 1f, headerColor, Color.white, true);
		AddCell(row, "Nr", 0.8f, headerColor, Color.white, true);
		AddCell(row, "Zawodnik", 2.5f, headerColor, Color.white, true);
		AddCell(row, "Pkt", 0.8f, headerColor, Color.white, true);

		for (int r = 0; r < Tournament.MaxRounds; r++)
		{
			AddCell(row, "Runda " + (r + 1), 1.6f, headerColor, Color.white, true);
		}
	}

	// Wiersz zawodnika. W polach rund jest wynik i numer przeciwnika, a kolor pola to kolor, którym grał
	private void AddPlayerRow(int place, Player player)
	{
		Transform row = CreateRow();

		AddCell(row, place + ".", 1f, whiteCellColor, Color.black, true);
		AddCell(row, player.Rank.ToString(), 0.8f, whiteCellColor, Color.black, false);
		AddCell(row, player.Name, 2.5f, whiteCellColor, Color.black, false);
		AddCell(row, FormatPoints(player.Points), 0.8f, whiteCellColor, Color.black, true);

		for (int r = 0; r < Tournament.MaxRounds; r++)
		{
			Pairing pairing = FindPairing(r, player);
			if (pairing == null)
			{
				AddCell(row, "", 1.6f, emptyCellColor, Color.black, false);
				continue;
			}

			bool playedWhite = pairing.White == player;
			Player opponent;
			if (playedWhite) opponent = pairing.Black;
			else opponent = pairing.White;

			string text = ScoreText(pairing.Result, playedWhite) + "  (nr " + opponent.Rank + ")";

			if (playedWhite) AddCell(row, text, 1.6f, whiteCellColor, Color.black, false);
			else AddCell(row, text, 1.6f, blackCellColor, Color.white, false);
		}
	}

	// Partia zawodnika w danej rundzie albo null, jak runda jeszcze nie była kojarzona
	private Pairing FindPairing(int round, Player player)
	{
		if (round >= Tournament.Rounds.Count) return null;

		foreach (Pairing pairing in Tournament.Rounds[round])
		{
			if (pairing.White == player || pairing.Black == player) return pairing;
		}
		return null;
	}

	// Ile punktów dała partia temu zawodnikowi: 1, 0,5 albo 0. Jak wyniku jeszcze nie wpisano, znak zapytania
	private static string ScoreText(Result result, bool playedWhite)
	{
		if (result == Result.None) return "?";
		if (result == Result.Draw) return "0,5";

		bool whiteWon = result == Result.WhiteWins;
		if (whiteWon == playedWhite) return "1";
		return "0";
	}

	// Punkty z przecinkiem, po polsku (np. 3,5)
	private static string FormatPoints(float points)
	{
		return points.ToString("0.#").Replace('.', ',');
	}

	// Pusty wiersz tabeli, komórki układają się w nim obok siebie
	private Transform CreateRow()
	{
		GameObject row = new GameObject("Wiersz", typeof(RectTransform));
		row.transform.SetParent(table, false);

		HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
		layout.spacing = 4;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = false;
		layout.childForceExpandHeight = true;
		return row.transform;
	}

	// Jedna komórka z tłem i tekstem. Szerokość to proporcja względem innych komórek w wierszu
	private void AddCell(Transform row, string text, float width, Color background, Color textColor, bool bold)
	{
		GameObject cell = CreatePanel("Pole", row, background);

		LayoutElement element = cell.AddComponent<LayoutElement>();
		element.flexibleWidth = width;
		element.minWidth = 0;

		TMP_Text label = CreateText("Tekst", cell.transform, 30, TextAlignmentOptions.Center);
		label.text = text;
		label.color = textColor;
		label.enableAutoSizing = true;
		label.fontSizeMax = 30;
		label.fontSizeMin = 12;
		if (bold) label.fontStyle = FontStyles.Bold;
		SetRect(label.rectTransform, 6, 6, 0, 0);
	}

	// Obiekt UI z kolorowym tłem
	private static GameObject CreatePanel(string name, Transform parent, Color color)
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

	// Rozciąga obiekt na rodzica z marginesami (lewy, prawy, górny, dolny)
	private static void SetRect(RectTransform rt, float left, float right, float top, float bottom)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(-right, -top);
	}
}
