using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Stolik z szachownicą. Obrazek musi mieć Raycast Target, inaczej klik nie działa.
public class ChessTable : MonoBehaviour, IPointerClickHandler
{
	[Tooltip("Numer deski. Jak 0, to bierze z nazwy (table3 -> 3).")]
	[SerializeField] private int board;

	[SerializeField] private string gameScene = "Game";

	[Tooltip("Jak daleko przed stolikiem staje gracz.")]
	[SerializeField] private float frontGap = 30;

	[Tooltip("Jak blisko trzeba podejść, żeby usiąść.")]
	[SerializeField] private float reachTolerance = 120;

	[Header("Podświetlenie")]
	[SerializeField] private Color highlightColor = new Color(0.8f, 0.3f, 0.3f, 0.7f);
	[SerializeField] private Vector2 highlightDistance = new Vector2(10, -10);

	private Outline outline;

	// Numer deski z nazwy, jak nie jest wpisany.
	// Plus obwódka do podświetlania.
	void Awake()
	{
		if (board == 0)
		{
			Match m = Regex.Match(name, @"\d+");
			if (m.Success) board = int.Parse(m.Value);
		}

		outline = GetComponent<Outline>();
		if (outline == null) outline = gameObject.AddComponent<Outline>();
		outline.effectColor = highlightColor;
		outline.effectDistance = highlightDistance;
	}

	// Nasłuchujemy zmian w fabule.
	// I od razu odświeżamy podświetlenie.
	void OnEnable()
	{
		Story.Changed += RefreshHighlight;
		RefreshHighlight();
	}

	// Odpinamy się od fabuły.
	// Inaczej usunięty stolik dalej by dostawał eventy.
	void OnDisable()
	{
		Story.Changed -= RefreshHighlight;
	}

	// Obwódka tylko jak można tu grać.
	// Kolor bierzemy za każdym razem z pola, żeby zmianę w Inspectorze było od razu widać.
	private void RefreshHighlight()
	{
		if (outline == null) return;
		outline.effectColor = highlightColor;
		outline.effectDistance = highlightDistance;
		outline.enabled = Story.CanPlayOn(board);
	}

	// Unity woła to po zmianie pola w Inspectorze.
	// Dzięki temu nowy kolor widać też w trybie Play.
	void OnValidate()
	{
		RefreshHighlight();
	}

	// Klik w stolik.
	// Gracz najpierw podchodzi, dopiero potem siada.
	public void OnPointerClick(PointerEventData eventData)
	{
		if (!Story.IsActive) return;

		CharacterMover player = FindAnyObjectByType<CharacterMover>();
		if (player == null)
		{
			Use();
			return;
		}

		player.Approach(SpotInFront(player), reachTolerance, Use);
	}

	// Miejsce przed stolikiem, na środku.
	// Trochę poniżej przeszkody.
	private Vector2 SpotInFront(CharacterMover player)
	{
		RectTransform area = (RectTransform)transform;
		Obstacle obstacle = GetComponentInChildren<Obstacle>();
		if (obstacle != null) area = (RectTransform)obstacle.transform;

		Vector2 bottom = player.ToLocal(area.TransformPoint(new Vector2(area.rect.center.x, area.rect.yMin)));
		Vector2 center = player.ToLocal(transform.position);

		return new Vector2(center.x, bottom.y - frontGap);
	}

	// Jak to jego deska, idziemy do sceny z partią.
	// Jak nie, pokazujemy czemu nie może.
	private void Use()
	{
		if (Story.CanPlayOn(board))
		{
			FindAnyObjectByType<SceneLoader>().Load(gameScene);
			return;
		}

		string message;
		switch (Story.Step)
		{
			case StoryStep.TalkToLukasz:
				message = "Najpierw porozmawiaj z Łukaszem.";
				break;
			case StoryStep.PlayGame:
				message = "To nie Twoja deska. Grasz przy desce nr " + Story.NextBoard + ".";
				break;
			case StoryStep.ReportResult:
				message = "Najpierw zgłoś sędziemu wynik partii.";
				break;
			case StoryStep.TalkToGrzesiu:
				message = "Najpierw porozmawiaj z Grzesiem.";
				break;
			case StoryStep.SolvePuzzles:
			case StoryStep.RefereePuzzle:
				message = "Najpierw rozwiąż łamigłówki.";
				break;
			default:
				message = "Teraz nie grasz przy tym stoliku.";
				break;
		}

		StoryUI.Instance.ShowDialog(new DialogNode("", message, new DialogOption("OK", null)));
	}
}
