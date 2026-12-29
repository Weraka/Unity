using UnityEngine;

public class RoleOnly : MonoBehaviour
{
	[SerializeField] private Role[] visibleFor;

	// Pokazuje obiekt tylko dla ról z listy visibleFor
	void Awake()
	{
		bool visible = System.Array.IndexOf(visibleFor, GameState.CurrentRole) >= 0;
		gameObject.SetActive(visible);
	}
}
