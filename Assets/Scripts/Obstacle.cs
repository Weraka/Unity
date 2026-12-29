using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
	public static readonly List<Obstacle> All = new List<Obstacle>();

	private RectTransform rect;

	public Vector3 WorldCenter
	{
		get { return rect.TransformPoint(rect.rect.center); }
	}

	// Zapamiętujemy prostokąt potrzebny przy sprawdzaniu kolizji.
	void Awake()
	{
		rect = (RectTransform)transform;
	}

	// Dodajemy do listy przeszkód
	void OnEnable()
	{
		All.Add(this);
	}

	// Usuwamy z listy
	void OnDisable()
	{
		All.Remove(this);
	}

	// Czy punkt jest w tej przeszkodzie
	public bool Contains(Vector3 worldPoint)
	{
		Vector2 local = rect.InverseTransformPoint(worldPoint);
		return rect.rect.Contains(local);
	}

	// Czy punkt jest w którejkolwiek przeszkodzie. Postać sprawdza to przy każdym kroku.
	public static bool IsBlocked(Vector3 worldPoint)
	{
		return At(worldPoint) != null;
	}

	// Przeszkoda pod punktem
	public static Obstacle At(Vector3 worldPoint)
	{
		foreach (Obstacle obstacle in All)
		{
			if (obstacle.Contains(worldPoint)) return obstacle;
		}
		return null;
	}

	// Czy punkt jest na obrysie mebla
	public bool InFootprint(Vector3 worldPoint)
	{
		RectTransform furniture = transform.parent as RectTransform;
		if (furniture == null) return false;

		Vector2 p = furniture.InverseTransformPoint(worldPoint);
		Rect area = furniture.rect;
		float top = furniture.InverseTransformPoint(rect.TransformPoint(new Vector2(0, rect.rect.yMax))).y;

		return p.x >= area.xMin && p.x <= area.xMax && p.y >= area.yMin && p.y <= top;
	}

	// To samo, ale dla wszystkich mebli
	public static bool IsInAnyFootprint(Vector3 worldPoint)
	{
		foreach (Obstacle obstacle in All)
		{
			if (obstacle.InFootprint(worldPoint)) return true;
		}
		return false;
	}
}
