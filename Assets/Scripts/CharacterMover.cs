using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterMover : MonoBehaviour
{
	[SerializeField] private float speed = 400f;

	[Tooltip("Odstęp stóp od brzegu podłogi.")]
	[SerializeField] private float edgeMargin = 10f;

	[Tooltip("Na ile kratek dzielimy szerokość ekranu przy szukaniu drogi. Więcej = dokładniej, ale wolniej.")]
	[SerializeField] private int gridColumns = 64;

	private RectTransform screenArea;
	private RectTransform floorArea;

	// Droga do celu: kolejne punkty, przez które idziemy.
	private readonly List<Vector2> path = new List<Vector2>();

	private Vector2 approachPoint;
	private float approachRange;
	private Vector2 approachAnchor;
	private float approachAnchorRange;
	private Action onReached;

	// Siatka do szukania drogi (we współrzędnych postaci).
	private Vector2 gridMin;
	private float cellSize;
	private int cols;
	private int rows;
	private bool[] blockedCells;

	// Gdzie da się dojść z obecnego miejsca (liczone raz na klatkę).
	private bool[] reachable;
	private int reachableFrame = -1;

	public bool IsMoving { get; private set; }

	// Idź do punktu, omijając stoliki
	public void MoveTo(Vector2 localTarget)
	{
		onReached = null;
		BuildPath(transform.localPosition, localTarget);
		IsMoving = path.Count > 0;
	}

	// Podejdź do punktu i odpal reached, jak staniesz wystarczająco blisko (anchor jest na wypadek, gdyby gracz utknął po drodze)
	public void Approach(Vector2 localPoint, float range, Action reached,
		Vector2? anchor = null, float anchorRange = 0f)
	{
		MoveTo(localPoint);

		approachPoint = localPoint;
		approachRange = range;
		if (anchor.HasValue)
		{
			approachAnchor = anchor.Value;
			approachAnchorRange = anchorRange;
		}
		else
		{
			approachAnchor = localPoint;
			approachAnchorRange = range;
		}
		onReached = reached;
	}

	// Pozycja ze świata -> współrzędne postaci
	public Vector2 ToLocal(Vector3 worldPoint)
	{
		return transform.parent.InverseTransformPoint(worldPoint);
	}

	// Czy da się tu postawić postać i czy da się tu w ogóle dojść?
	public bool IsFreeSpot(Vector2 localPoint)
	{
		if (IsBlocked(localPoint)) return false;
		if (Obstacle.IsInAnyFootprint(transform.parent.TransformPoint(localPoint))) return false;
		return IsReachable(localPoint);
	}

	// Pierwsze wolne miejsce na podłodze prosto pod obiektem
	public Vector2 FreeSpotBelow(RectTransform target)
	{
		Vector2 start = ToLocal(target.TransformPoint(new Vector2(target.rect.center.x, target.rect.yMin)));

		for (float d = 0; d <= 1000; d += 10)
		{
			Vector2 spot = start + new Vector2(0, -d);
			if (IsFreeSpot(spot)) return spot + new Vector2(0, -20);
		}
		return start;
	}

	// Szukamy canvasa i podłogi
	void Start()
	{
		Canvas canvas = GetComponentInParent<Canvas>();
		if (canvas != null) screenArea = (RectTransform)canvas.rootCanvas.transform;

		FloorClick floor = FindAnyObjectByType<FloorClick>();
		if (floor != null) floorArea = (RectTransform)floor.transform;
	}

	// Ruch co klatkę.Jak się zatrzymamy, sprawdzamy czy jesteśmy dość blisko celu.
	void Update()
	{
		if (IsMoving) Step();

		if (!IsMoving && onReached != null)
		{
			Action reached = onReached;
			Vector2 here = transform.localPosition;
			bool close = Vector2.Distance(here, approachPoint) <= approachRange
				|| Vector2.Distance(here, approachAnchor) <= approachAnchorRange;
			onReached = null;

			if (close) reached();
		}
	}

	// Jeden krok w stronę następnego punktu na drodze. Jak coś blokuje, próbujemy prześlizgnąć się bokiem, a jak się nie da to stop.
	private void Step()
	{
		Vector2 waypoint = path[0];
		Vector2 current = transform.localPosition;
		Vector2 next = Vector2.MoveTowards(current, waypoint, speed * Time.deltaTime);

		// Jeśli postać od początku stoi w złym miejscu, niech może stamtąd wyjść.
		if (IsBlocked(next) && !IsBlocked(current))
		{
			Vector2 slideX = new Vector2(next.x, current.y);
			Vector2 slideY = new Vector2(current.x, next.y);

			if (!IsBlocked(slideX)) next = slideX;
			else if (!IsBlocked(slideY)) next = slideY;
			else
			{
				path.Clear();
				IsMoving = false;
				return;
			}
		}

		transform.localPosition = next;

		if (next == waypoint)
		{
			path.RemoveAt(0);
			if (path.Count == 0) IsMoving = false;
		}
	}

	// Wyznacza drogę z punktu start do goal, omijając przeszkody (A* po kratkach)
	private void BuildPath(Vector2 start, Vector2 goal)
	{
		path.Clear();

		if (screenArea == null || LineIsClear(start, goal))
		{
			path.Add(goal);
			return;
		}

		PrepareGrid();

		int startCell = CellOf(start);
		int goalCell = CellOf(goal);
		bool goalFree = !IsBlocked(goal);
		if (blockedCells[goalCell]) goalCell = NearestFreeCell(goalCell);

		if (startCell < 0 || goalCell < 0)
		{
			path.Add(goal);
			return;
		}

		int[] cameFrom = FindCells(startCell, goalCell);
		if (cameFrom == null)
		{
			path.Add(goal);
			return;
		}

		// Odtwarzamy drogę od końca.
		List<Vector2> points = new List<Vector2>();
		int cell = goalCell;
		while (cell != startCell)
		{
			points.Insert(0, CellCenter(cell));
			cell = cameFrom[cell];
		}

		if (goalFree)
		{
			if (points.Count > 0) points[points.Count - 1] = goal;
			else points.Add(goal);
		}

		// Wyrzucamy zbędne zakręty: jak z punktu widać dalszy punkt, idziemy prosto do niego.
		Vector2 from = start;
		int i = 0;
		while (i < points.Count)
		{
			int furthest = i;
			for (int j = points.Count - 1; j > i; j--)
			{
				if (LineIsClear(from, points[j]))
				{
					furthest = j;
					break;
				}
			}

			path.Add(points[furthest]);
			from = points[furthest];
			i = furthest + 1;
		}
	}

	// A* po kratkach: szuka najtańszej drogi z startCell do goalCell.Zwraca tablicę "skąd przyszliśmy" albo null, jak drogi nie ma.
	private int[] FindCells(int startCell, int goalCell)
	{
		int count = cols * rows;
		float[] cost = new float[count];
		int[] cameFrom = new int[count];
		bool[] closed = new bool[count];
		for (int c = 0; c < count; c++)
		{
			cost[c] = float.MaxValue;
			cameFrom[c] = -1;
		}

		List<int> open = new List<int>();
		cost[startCell] = 0;
		open.Add(startCell);

		while (open.Count > 0)
		{
			// Bierzemy kratkę z najmniejszym kosztem + odległością do celu.
			int bestIndex = 0;
			float bestScore = float.MaxValue;
			for (int k = 0; k < open.Count; k++)
			{
				float score = cost[open[k]] + Distance(open[k], goalCell);
				if (score < bestScore)
				{
					bestScore = score;
					bestIndex = k;
				}
			}

			int current = open[bestIndex];
			open.RemoveAt(bestIndex);
			if (current == goalCell) return cameFrom;
			if (closed[current]) continue;
			closed[current] = true;

			int cx = current % cols;
			int cy = current / cols;

			for (int dx = -1; dx <= 1; dx++)
			{
				for (int dy = -1; dy <= 1; dy++)
				{
					if (dx == 0 && dy == 0) continue;

					int nx = cx + dx;
					int ny = cy + dy;
					if (nx < 0 || ny < 0 || nx >= cols || ny >= rows) continue;

					int next = ny * cols + nx;
					if (closed[next] || blockedCells[next]) continue;

					// Na skos tylko, jak oba boki są wolne (żeby nie ścinać rogów stolików).
					if (dx != 0 && dy != 0)
					{
						if (blockedCells[cy * cols + nx] || blockedCells[ny * cols + cx]) continue;
					}

					float step = 1f;
					if (dx != 0 && dy != 0) step = 1.414f;

					float newCost = cost[current] + step;
					if (newCost < cost[next])
					{
						cost[next] = newCost;
						cameFrom[next] = current;
						open.Add(next);
					}
				}
			}
		}

		return null;
	}

	// Czy da się dojść z obecnego miejsca do tego punktu. Liczymy raz na klatkę wszystkie dostępne kratki
	private bool IsReachable(Vector2 localPoint)
	{
		if (screenArea == null) return true;

		PrepareGrid();

		if (reachableFrame != Time.frameCount)
		{
			reachableFrame = Time.frameCount;
			FloodReachable();
		}

		int cell = CellOf(localPoint);
		if (cell < 0) return false;
		return reachable[cell];
	}

	// Zalewa siatkę od miejsca, w którym stoi postać - zaznacza każdą kratkę, do której da się dojść.
	private void FloodReachable()
	{
		reachable = new bool[cols * rows];

		int start = CellOf(transform.localPosition);
		if (start < 0) return;

		Queue<int> queue = new Queue<int>();
		reachable[start] = true;
		queue.Enqueue(start);

		while (queue.Count > 0)
		{
			int current = queue.Dequeue();
			int cx = current % cols;
			int cy = current / cols;

			for (int d = 0; d < 4; d++)
			{
				int nx = cx;
				int ny = cy;
				if (d == 0) nx++;
				else if (d == 1) nx--;
				else if (d == 2) ny++;
				else ny--;

				if (nx < 0 || ny < 0 || nx >= cols || ny >= rows) continue;

				int next = ny * cols + nx;
				if (reachable[next] || blockedCells[next]) continue;

				reachable[next] = true;
				queue.Enqueue(next);
			}
		}
	}

	// Najbliższa wolna kratka, szukamy coraz dalej wokół klikniętej kratki.
	private int NearestFreeCell(int cell)
	{
		int cx = cell % cols;
		int cy = cell / cols;

		for (int radius = 1; radius < cols; radius++)
		{
			int best = -1;
			float bestDistance = float.MaxValue;

			for (int x = cx - radius; x <= cx + radius; x++)
			{
				for (int y = cy - radius; y <= cy + radius; y++)
				{
					if (x < 0 || y < 0 || x >= cols || y >= rows) continue;

					int c = y * cols + x;
					if (blockedCells[c]) continue;

					float distance = Distance(c, cell);
					if (distance < bestDistance)
					{
						bestDistance = distance;
						best = c;
					}
				}
			}

			if (best >= 0) return best;
		}
		return -1;
	}

	// Liczy siatkę kratek raz na scenę 
	private void PrepareGrid()
	{
		if (blockedCells != null) return;

		Rect r = screenArea.rect;
		Vector2 a = ToLocal(screenArea.TransformPoint(new Vector2(r.xMin, r.yMin)));
		Vector2 b = ToLocal(screenArea.TransformPoint(new Vector2(r.xMax, r.yMax)));

		gridMin = Vector2.Min(a, b);
		Vector2 size = Vector2.Max(a, b) - gridMin;

		cols = Mathf.Max(8, gridColumns);
		cellSize = size.x / cols;
		rows = Mathf.Max(1, Mathf.CeilToInt(size.y / cellSize));

		blockedCells = new bool[cols * rows];
		for (int c = 0; c < blockedCells.Length; c++)
		{
			blockedCells[c] = IsBlocked(CellCenter(c));
		}
	}

	// Numer kratki, w której leży punkt (-1, jak punkt jest poza siatką)
	private int CellOf(Vector2 localPoint)
	{
		int x = Mathf.FloorToInt((localPoint.x - gridMin.x) / cellSize);
		int y = Mathf.FloorToInt((localPoint.y - gridMin.y) / cellSize);
		if (x < 0 || y < 0 || x >= cols || y >= rows) return -1;
		return y * cols + x;
	}

	// Środek kratki we współrzędnych postaci
	private Vector2 CellCenter(int cell)
	{
		int x = cell % cols;
		int y = cell / cols;
		return gridMin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
	}

	// Odległość między kratkami w kratkachdo A* 
	private float Distance(int a, int b)
	{
		float dx = (a % cols) - (b % cols);
		float dy = (a / cols) - (b / cols);
		return Mathf.Sqrt(dx * dx + dy * dy);
	}

	// Czy da się przejść prosto z a do b - sprawdzamy punkty co kawałek po drodze.
	private bool LineIsClear(Vector2 a, Vector2 b)
	{
		float length = Vector2.Distance(a, b);
		float stepLength = 10f;
		if (cellSize > 0) stepLength = cellSize * 0.4f;

		int steps = Mathf.CeilToInt(length / stepLength);
		for (int i = 1; i <= steps; i++)
		{
			Vector2 p = Vector2.Lerp(a, b, (float)i / steps);
			if (IsBlocked(p)) return false;
		}
		return true;
	}

	// Czy postać nie może tu stanąć?
	private bool IsBlocked(Vector2 localPosition)
	{
		Vector3 world = transform.parent.TransformPoint(localPosition);
		return !IsOnFloor(world) || Obstacle.IsBlocked(world);
	}

	// Czy punkt jest na podłodze (jak podłogi nie ma, liczy się cały ekran)
	private bool IsOnFloor(Vector3 worldPoint)
	{
		if (floorArea != null) return Inside(floorArea, worldPoint, edgeMargin);
		if (screenArea != null) return Inside(screenArea, worldPoint, edgeMargin);
		return true;
	}

	// Czy punkt jest w prostokącie UI
	private static bool Inside(RectTransform area, Vector3 worldPoint, float margin)
	{
		Vector2 p = area.InverseTransformPoint(worldPoint);
		Rect r = area.rect;
		return p.x >= r.xMin + margin && p.x <= r.xMax - margin
			&& p.y >= r.yMin + margin && p.y <= r.yMax - margin;
	}
}
