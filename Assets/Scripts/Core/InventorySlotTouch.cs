using UnityEngine;
using UnityEngine.EventSystems;

public class InventorySlotTouch : MonoBehaviour, IPointerClickHandler
{
	[SerializeField] private int slotIndex;
	private GameControllerScript gameController;

	private void Awake()
	{
		gameController = FindObjectOfType<GameControllerScript>();
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left && gameController != null)
		{
			gameController.SelectInventorySlotFromTouch(slotIndex);
		}
	}
}
