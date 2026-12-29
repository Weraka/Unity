using UnityEngine;

public class RoleSelector : MonoBehaviour
{
	// Wybór roli z przycisku (0 zawodnik, 1 sędzia)
	public void SelectRole(int roleIndex)
	{
		GameState.CurrentRole = (Role)roleIndex;
		GameState.ResetProgress();
	}
}
