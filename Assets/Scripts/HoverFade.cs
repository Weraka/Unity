using UnityEngine;
using UnityEngine.EventSystems;

public class HoverFade : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[SerializeField] private CanvasGroup label;
	[SerializeField] private float speed = 4f;

	private float targetAlpha;

	// Po najechaniu kursora ma sie pojawic tekst
	public void OnPointerEnter(PointerEventData eventData)
	{
		targetAlpha = 1f;
	}

	// Po odsunięciu kursora usuwa z widoku tekst
	public void OnPointerExit(PointerEventData eventData)
	{
		targetAlpha = 0f;
	}

	// Płynne pojawianie i znikanie napisu
	void Update()
	{
		label.alpha = Mathf.MoveTowards(label.alpha, targetAlpha, speed * Time.deltaTime);
	}
}
