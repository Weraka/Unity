using System.Collections.Generic;
using UnityEngine;

public class YSorter : MonoBehaviour
{
	private readonly List<YSortable> items = new List<YSortable>();

	// W LateUpdate, po ruchu wszystkiego, sortujemy dzieci od góry do dołu. Kolejność w hierarchii -> co jest na wierzchu.
	void LateUpdate()
	{
		items.Clear();

		foreach (Transform child in transform)
		{
			YSortable sortable = child.GetComponent<YSortable>();
			if (sortable != null) items.Add(sortable);
		}

		items.Sort(CompareBySortY);

		for (int i = 0; i < items.Count; i++)
		{
			items[i].transform.SetSiblingIndex(i);
		}
	}

	// Kto wyżej na ekranie, ten pierwszy.
	private static int CompareBySortY(YSortable a, YSortable b)
	{
		return b.SortY.CompareTo(a.SortY);
	}
}
