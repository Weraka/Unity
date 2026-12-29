using UnityEngine;

// Sortowany po Y przez YSorter. Niżej na ekranie = bliżej = na wierzchu.
public class YSortable : MonoBehaviour
{
	[Tooltip("Przesunięcie linii sortowania. Stoliki (z przeszkodą) tego nie używają.")]
	[SerializeField] private float sortOffset;

	private Obstacle obstacle;

	// Y, po którym YSorter ustawia kolejność (Mebel: środek przeszkody, postać: stopy)
	public float SortY
	{
		get
		{
			if (obstacle != null) return ToParentY(obstacle.WorldCenter);

			float y = transform.localPosition.y + sortOffset;
			RectTransform rt = transform as RectTransform;
			if (rt != null)
			{
				y += rt.rect.yMin;

				// Stopy w przeszkodzie = stoi przy stoliku, więc rysujemy ją za nim.
				Vector3 feet = rt.TransformPoint(new Vector2(rt.rect.center.x, rt.rect.yMin));
				Obstacle under = Obstacle.At(feet);
				if (under != null) y = Mathf.Max(y, ToParentY(under.WorldCenter) + 1f);
			}
			return y;
		}
	}

	// Szukamy przeszkody w dzieciach. Jak jest, to traktujemy obiekt jak mebel.
	void Awake()
	{
		obstacle = GetComponentInChildren<Obstacle>();
	}

	// Przelicza punkt ze współrzędnych świata na lokalne współrzędne rodzica i zwraca Y. Wspólny układ odniesienia pozwala poprawnie sortować obiekty po wysokości.
	private float ToParentY(Vector3 worldPoint)
	{
		return transform.parent.InverseTransformPoint(worldPoint).y;
	}
}
