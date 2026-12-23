using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class InventorySafeArea : MonoBehaviour
{
	private RectTransform canvasRect;
	private RectTransform background;
	private RectTransform selector;
	private RectTransform slots;
	private Vector2 appliedOffset;

	private void Awake()
	{
		canvasRect = GetComponent<RectTransform>();
		background = transform.Find("ItemBG").GetComponent<RectTransform>();
		selector = transform.Find("ItemSelect").GetComponent<RectTransform>();
		slots = transform.Find("ItemSlots").GetComponent<RectTransform>();
	}

	private void LateUpdate()
	{
		Vector2 safeOffset = Vector2.zero;
		Rect safeArea = Screen.safeArea;
		if (safeArea.xMin > 0f || safeArea.yMin > 0f || safeArea.xMax < Screen.width || safeArea.yMax < Screen.height)
		{
			Vector2 safeTopRight;
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
				canvasRect, new Vector2(safeArea.xMax, safeArea.yMax), null, out safeTopRight))
			{
				safeOffset.x = Mathf.Min(0f, safeTopRight.x - canvasRect.rect.xMax);
				safeOffset.y = Mathf.Min(0f, safeTopRight.y - canvasRect.rect.yMax);
			}
		}

		ApplyOffset(background, safeOffset);
		ApplyOffset(selector, safeOffset);
		ApplyOffset(slots, safeOffset);
		appliedOffset = safeOffset;
	}

	private void ApplyOffset(RectTransform target, Vector2 safeOffset)
	{
		Vector2 position = target.anchoredPosition - appliedOffset + safeOffset;
		target.anchoredPosition = position;
	}
}
