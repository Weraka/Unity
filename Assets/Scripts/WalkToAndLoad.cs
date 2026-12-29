using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Klikany obiekt (np. laptop sędziego), do którego najpierw trzeba podejść, a potem ładuje się scena.
// Obrazek musi mieć Raycast Target. Przycisk (Button) na tym samym obiekcie zostaje wyłączony.
public class WalkToAndLoad : MonoBehaviour, IPointerClickHandler
{
	[SerializeField] private string sceneName = "Computer";

	[Tooltip("Jak blisko miejsca przed obiektem trzeba dojść.")]
	[SerializeField] private float reachTolerance = 120;

	[Tooltip("Kolor obwódki (zielony = można kliknąć).")]
	[SerializeField] private Color outlineColor = new Color(0.2f, 0.9f, 0.3f, 1f);

	// Wyłączamy stary przycisk, żeby nie ładował sceny od razu.
	// I dajemy zieloną obwódkę, bo z tym da się wejść w interakcję.
	void Awake()
	{
		Button button = GetComponent<Button>();
		if (button != null) button.enabled = false;

		Outline outline = GetComponent<Outline>();
		if (outline == null) outline = gameObject.AddComponent<Outline>();
		outline.effectColor = outlineColor;
		outline.enabled = true;
	}

	// Klik w obiekt.
	// Gracz najpierw podchodzi przed niego, potem ładujemy scenę.
	public void OnPointerClick(PointerEventData eventData)
	{
		CharacterMover player = FindAnyObjectByType<CharacterMover>();
		if (player == null)
		{
			Open();
			return;
		}

		Vector2 spot = player.FreeSpotBelow((RectTransform)transform);
		player.Approach(spot, reachTolerance, Open);
	}

	// Ładuje scenę przez SceneLoader, żeby działał przycisk wstecz.
	// Jak SceneLoadera nie ma, nic nie robi.
	private void Open()
	{
		SceneLoader loader = FindAnyObjectByType<SceneLoader>();
		if (loader != null) loader.Load(sceneName);
	}
}
