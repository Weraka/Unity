using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(Image))]
public class VolumeControl : MonoBehaviour
{
	[SerializeField] private Sprite soundOn;
	[SerializeField] private Sprite soundOff;

	private Button button;
	private Image icon;

	// Bierzemy Button i Image z tego obiektu.
	// Nie trzeba nic przeciągać w Inspectorze.
	void Awake()
	{
		button = GetComponent<Button>();
		icon = GetComponent<Image>();
	}

	// Podpinamy klik i nasłuchujemy odtwarzacza.
	void OnEnable()
	{
		MusicPlayer.Changed += Refresh;
		button.onClick.AddListener(OnClicked);
		Refresh();
	}

	// Odpinamy wszystko (inaczej usunięty przycisk dalej by dostawał eventy)
	void OnDisable()
	{
		MusicPlayer.Changed -= Refresh;
		button.onClick.RemoveListener(OnClicked);
	}

	// Klik w głośnik wycisza albo włącza muzykę.
	private void OnClicked()
	{
		if (MusicPlayer.Instance != null) MusicPlayer.Instance.ToggleMute();
	}

	// Ikonka: fale albo przekreślony głośnik. Jak ikonki brak, zostawiamy obecną.
	private void Refresh()
	{
		MusicPlayer player = MusicPlayer.Instance;
		if (player == null) return;

		Sprite sprite = soundOn;
		if (player.Muted) sprite = soundOff;
		if (sprite != null) icon.sprite = sprite;
	}
}
