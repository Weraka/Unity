using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Postać do gadania. npcId musi się zgadzać ze StoryDialogs.
public class StoryNpc : MonoBehaviour, IPointerClickHandler
{
	[SerializeField] private string npcId;

	[Tooltip("Odległość w bok od postaci, gdzie staje gracz.")]
	[SerializeField] private float sideDistance = 150;

	[Tooltip("Jak blisko trzeba dojść, żeby zacząć gadać.")]
	[SerializeField] private float reachTolerance = 120;

	[Tooltip("Jak gracz utknie, ale jest tak blisko, rozmowa i tak się zacznie.")]
	[SerializeField] private float talkDistance = 300;

	[Tooltip("Opcjonalnie: przed czym ma stanąć gracz (np. laptop sędziego).")]
	[SerializeField] private RectTransform talkSpot;

	[Tooltip("Kolor obwódki, jak nie da się gadać.")]
	[SerializeField] private Color lockedOutlineColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);

	private Outline outline;
	private Color talkOutlineColor;

	// Postać musi się sortować po Y, inaczej jest zawsze na wierzchu.
	// Kolor obwódki z Inspectora to kolor "można gadać".
	void Awake()
	{
		if (GetComponent<YSortable>() == null) gameObject.AddComponent<YSortable>();

		outline = GetComponent<Outline>();
		if (outline != null) talkOutlineColor = outline.effectColor;
	}

	// Nasłuchujemy zmian w fabule i u sędziego.
	// I od razu ustawiamy obwódkę.
	void OnEnable()
	{
		Story.Changed += RefreshOutline;
		Referee.Changed += RefreshOutline;
		RefreshOutline();
	}

	// Odpinamy się od fabuły i sędziego.
	// Inaczej usunięta postać dalej by dostawała eventy.
	void OnDisable()
	{
		Story.Changed -= RefreshOutline;
		Referee.Changed -= RefreshOutline;
	}

	// Szara obwódka, jak nie można gadać.
	// U sędziego kolorowe są tylko osoby, z którymi teraz trzeba pogadać.
	private void RefreshOutline()
	{
		if (outline == null) return;

		bool locked;
		if (Referee.IsActive) locked = !Referee.IsHighlighted(npcId);
		else locked = Story.IsActive && !StoryDialogs.CanTalk(npcId);

		if (locked) outline.effectColor = lockedOutlineColor;
		else outline.effectColor = talkOutlineColor;
	}

	// Rozmowa zależna od roli: fabuła zawodnika albo sprawy sędziego.
	// null, jak teraz się nie da.
	private DialogNode CurrentDialog()
	{
		if (Referee.IsActive) return RefereeDialogs.For(npcId);
		return StoryDialogs.For(npcId);
	}

	// Klik w postać.
	// Gracz podchodzi i dopiero wtedy zaczyna się rozmowa.
	public void OnPointerClick(PointerEventData eventData)
	{
		if (CurrentDialog() == null) return;

		CharacterMover player = FindAnyObjectByType<CharacterMover>();
		if (player == null)
		{
			Talk();
			return;
		}

		Vector2 feet = FeetIn(player);
		player.Approach(SpotNextTo(player, feet), reachTolerance, Talk, feet, talkDistance);
	}

	// Gdzie postać ma stopy (środek dołu obrazka).
	// We współrzędnych gracza.
	private Vector2 FeetIn(CharacterMover player)
	{
		RectTransform rt = (RectTransform)transform;
		return player.ToLocal(rt.TransformPoint(new Vector2(rt.rect.center.x, rt.rect.yMin)));
	}

	// Wolne miejsce obok postaci, najpierw od strony gracza.
	// Bierzemy tylko miejsca, do których da się dojść, więc nie utkniemy za stolikiem.
	private Vector2 SpotNextTo(CharacterMover player, Vector2 feet)
	{
		if (talkSpot != null) return player.FreeSpotBelow(talkSpot);

		float side = 1f;
		if (player.transform.localPosition.x < feet.x) side = -1f;
		Vector2 near = feet + new Vector2(side * sideDistance, 0);
		Vector2 far = feet - new Vector2(side * sideDistance, 0);

		for (float d = 0; d <= 800; d += 20)
		{
			foreach (Vector2 spot in new Vector2[] { near, far })
			{
				Vector2 front = spot + new Vector2(0, -d);
				if (player.IsFreeSpot(front)) return front;

				Vector2 behind = spot + new Vector2(0, d);
				if (player.IsFreeSpot(behind)) return behind;
			}
		}
		return near;
	}

	// Start rozmowy.
	// Dialog bierzemy dopiero teraz, bo fabuła mogła się zmienić po drodze.
	private void Talk()
	{
		DialogNode dialog = CurrentDialog();
		if (dialog != null) StoryUI.Instance.ShowDialog(dialog);
	}
}
