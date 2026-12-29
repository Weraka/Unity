using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Komputer sędziego: rundy, kojarzenia, przycisk Kojarz i tabela.
public class TournamentUI : MonoBehaviour
{
	[SerializeField] private Button pairButton;
	[SerializeField] private Button[] roundButtons;
	[SerializeField] private PairingRow[] rows;
	[SerializeField] private TMP_Text standingsText;

	[Header("Kolory przycisków rund")]
	[SerializeField] private Color notPairedColor = new Color(0.91f, 0.78f, 0.62f);
	[SerializeField] private Color pairedColor = new Color(0.56f, 0.82f, 0.52f);
	[SerializeField] private Color selectedColor = new Color(0.30f, 0.65f, 0.30f);

	private Tournament Tournament
	{
		get { return GameState.Tournament; }
	}

	// Która runda jest pokazana (-1 = jeszcze żadna).
	private int shownRound = -1;

	// Podpinamy przyciski i wiersze.Po powrocie pokazujemy ostatnią rundę.
	void Start()
	{
		for (int i = 0; i < rows.Length; i++)
		{
			rows[i].Init(this, i);
		}

		for (int i = 0; i < roundButtons.Length; i++)
		{
			int round = i;
			roundButtons[i].onClick.AddListener(() => ShowRound(round));
		}

		pairButton.onClick.AddListener(Pair);

		shownRound = Tournament.Rounds.Count - 1;
		Refresh();
	}

	// Kojarz następną rundę i ją pokaż. Sędzia najpierw sprawdza wyniki, a po ostatniej rundzie kończy turniej.
	public void Pair()
	{
		if (Referee.IsActive)
		{
			string problem = Referee.CheckResults();
			if (problem != null)
			{
				StoryUI.Instance.ShowDialog(new DialogNode("Komputer", problem, new DialogOption("OK", null)));
				return;
			}

			if (Tournament.Rounds.Count >= Tournament.MaxRounds)
			{
				Referee.Finish();
				Refresh();
				StoryUI.Instance.ShowDialog(RefereeDialogs.ResultsAccepted(OpenFinalStandings));
				return;
			}
		}

		if (!Tournament.CanPairNextRound) return;

		try
		{
			Tournament.PairNextRound();
		}
		catch (System.InvalidOperationException e)
		{
			Debug.LogWarning(e.Message);
			return;
		}

		shownRound = Tournament.Rounds.Count - 1;
		Refresh();

		if (Referee.IsActive) Referee.OnRoundPaired();
	}

	// Otwiera klasyfikację końcową, tak jak przycisk na komputerze.
	private void OpenFinalStandings()
	{
		FinalStandings standings = FindAnyObjectByType<FinalStandings>();
		if (standings != null) standings.Open();
	}

	// Pokaż wybraną rundę. Nie da się wejsc w rundy nieskojarzone
	public void ShowRound(int round)
	{
		if (round >= Tournament.Rounds.Count) return;

		shownRound = round;
		Refresh();
	}

	// Wynik z wiersza
	public void SetResult(int board, Result result)
	{
		if (shownRound != Tournament.Rounds.Count - 1) return;

		Tournament.SetResult(board, result);
		Refresh();
	}

	// Odśwież wszystko
	private void Refresh()
	{
		bool lastRoundDone = Tournament.Rounds.Count == Tournament.MaxRounds
			&& Tournament.IsCurrentRoundComplete && !Referee.Finished;
		pairButton.interactable = Tournament.CanPairNextRound || lastRoundDone;

		RefreshRoundButtons();
		RefreshRows();
		RefreshStandings();
	}

	// Kolory przycisków rund
	private void RefreshRoundButtons()
	{
		for (int i = 0; i < roundButtons.Length; i++)
		{
			bool paired = i < Tournament.Rounds.Count;

			roundButtons[i].interactable = paired;
			if (i == shownRound) roundButtons[i].image.color = selectedColor;
			else if (paired) roundButtons[i].image.color = pairedColor;
			else roundButtons[i].image.color = notPairedColor;
		}
	}

	// Wiersze z parami z pokazanej rundy.
	private void RefreshRows()
	{
		if (shownRound < 0)
		{
			foreach (PairingRow row in rows) row.ShowEmpty();
			return;
		}

		List<Pairing> round = Tournament.Rounds[shownRound];
		bool editable = shownRound == Tournament.Rounds.Count - 1 && !Referee.Finished;

		for (int i = 0; i < rows.Length; i++)
		{
			if (i < round.Count) rows[i].Show(round[i], editable);
			else rows[i].ShowEmpty();
		}
	}

	// Tabela wyników
	private void RefreshStandings()
	{
		StringBuilder sb = new StringBuilder();
		int place = 1;

		foreach (Player player in Tournament.GetStandings())
		{
			sb.AppendLine(place + ". " + player.Name + " – " + player.Points.ToString("0.#") + " pkt");
			place++;
		}

		standingsText.text = sb.ToString();
	}
}
