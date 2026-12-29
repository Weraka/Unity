using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Jeden wiersz kojarzenia: białe | wynik | czarne.
public class PairingRow : MonoBehaviour
{
	[SerializeField] private TMP_Text whiteText;
	[SerializeField] private TMP_Text blackText;
	[SerializeField] private TMP_Dropdown resultDropdown;

	// Kolejność taka jak w enumie Result!
	private static readonly List<string> Options = new List<string> { "–", "1-0", "1/2-1/2", "0-1" };

	private int board;
	private TournamentUI owner;

	// Zapamiętuje ekran i numer deski. Dodaje do rozwijanej listy wynik
	public void Init(TournamentUI ui, int boardIndex)
	{
		owner = ui;
		board = boardIndex;

		resultDropdown.ClearOptions();
		resultDropdown.AddOptions(Options);
		resultDropdown.onValueChanged.AddListener(OnResultChanged);
	}

	// Pusty wiersz, jak nie ma pary
	public void ShowEmpty()
	{
		whiteText.text = "";
		blackText.text = "";
		resultDropdown.SetValueWithoutNotify(0);
		resultDropdown.gameObject.SetActive(false);
	}

	// Wpisuje parę i wynik. Wynik da się zmienić tylko jak editable = true.
	public void Show(Pairing pairing, bool editable)
	{
		whiteText.text = pairing.White.Name;
		blackText.text = pairing.Black.Name;

		resultDropdown.gameObject.SetActive(true);
		resultDropdown.SetValueWithoutNotify((int)pairing.Result);
		resultDropdown.interactable = editable;
	}

	// Wybrano wynik z listy.
	// Przekazujemy dalej do TournamentUI.
	private void OnResultChanged(int index)
	{
		owner.SetResult(board, (Result)index);
	}
}
