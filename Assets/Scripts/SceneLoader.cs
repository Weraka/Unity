using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
	private static readonly Stack<string> history = new Stack<string>();

	// Ładuje scenę i zapisuje poprzednią.
	public void Load(string sceneName)
	{
		history.Push(SceneManager.GetActiveScene().name);
		SceneManager.LoadScene(sceneName);
	}

	// Powrót do poprzedniej sceny
	public void GoBack()
	{
		if (history.Count > 0) SceneManager.LoadScene(history.Pop());
	}

	// Wyjście z gry
	public void Quit()
	{
		Application.Quit();
	}

	// Restart z menu
	public void Restart()
	{
		GameState.ResetProgress();
		history.Clear();
		SceneManager.LoadScene("TournamentHall");
	}

	// Powrót do ekranu tytułowego po turnieju. Czyścimy historię, żeby wstecz nie wracało do turnieju.
	public static void ToTitle()
	{
		history.Clear();
		SceneManager.LoadScene("Title");
	}
}
