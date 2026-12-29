using UnityEngine;
using UnityEngine.EventSystems;

public class FloorClick : MonoBehaviour, IPointerClickHandler
{
	[SerializeField] private CharacterMover player;

	// Klik w podłogę -> przeliczamy na współrzędne postaci i wysyłamy ją tam.
	public void OnPointerClick(PointerEventData eventData)
	{
		RectTransform parent = (RectTransform)player.transform.parent;
		RectTransformUtility.ScreenPointToLocalPointInRectangle(
			parent, eventData.position, eventData.pressEventCamera, out Vector2 localPoint);

		player.MoveTo(localPoint);
	}
}
