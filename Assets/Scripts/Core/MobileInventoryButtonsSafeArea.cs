using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class MobileInventoryButtonsSafeArea : MonoBehaviour
{
	private const float SlotWidthFill = 0.85f;
	private const float SlotHeightFill = 0.73f;

	private RectTransform canvasRect;
	private RectTransform panelRect;
	private RectTransform inventorySlotsRect;
	private RectTransform[] itemButtons;
	private readonly Vector3[] inventoryCorners = new Vector3[4];
	private readonly Vector2[] panelCorners = new Vector2[4];
	private Canvas mobileCanvas;
	private Canvas inventoryCanvas;
	private Vector2 appliedSafeOffset;

	private void Awake()
	{
		mobileCanvas = GetComponent<Canvas>();
		canvasRect = GetComponent<RectTransform>();
		Transform panel = transform.Find("CF2-Panel");
		if (panel == null)
		{
			return;
		}

		panelRect = panel.GetComponent<RectTransform>();
		itemButtons = new RectTransform[5];
		for (int i = 0; i < itemButtons.Length; i++)
		{
			Transform button = panel.Find("Item" + i);
			if (button != null)
			{
				itemButtons[i] = button.GetComponent<RectTransform>();
			}
		}

		GameObject hud = GameObject.Find("Hud");
		if (hud != null)
		{
			Transform slots = hud.transform.Find("ItemSlots");
			if (slots != null)
			{
				inventorySlotsRect = slots.GetComponent<RectTransform>();
				inventoryCanvas = slots.GetComponentInParent<Canvas>();
			}
		}
	}

	private void LateUpdate()
	{
		if (inventorySlotsRect != null && panelRect != null)
		{
			AlignButtonsToInventory();
		}
		else
		{
			ApplySafeAreaOffset();
		}
	}

	private void AlignButtonsToInventory()
	{
		inventorySlotsRect.GetWorldCorners(inventoryCorners);
		Camera inventoryCamera = GetCanvasCamera(inventoryCanvas);
		Camera mobileCamera = GetCanvasCamera(mobileCanvas);
		Vector2 topLeft = ScreenToPanelLocal(
			RectTransformUtility.WorldToScreenPoint(inventoryCamera, inventoryCorners[1]), mobileCamera);
		Vector2 topRight = ScreenToPanelLocal(
			RectTransformUtility.WorldToScreenPoint(inventoryCamera, inventoryCorners[2]), mobileCamera);
		Vector2 bottomLeft = ScreenToPanelLocal(
			RectTransformUtility.WorldToScreenPoint(inventoryCamera, inventoryCorners[0]), mobileCamera);
		Vector2 bottomRight = ScreenToPanelLocal(
			RectTransformUtility.WorldToScreenPoint(inventoryCamera, inventoryCorners[3]), mobileCamera);

		float slotWidth = Vector2.Distance(topLeft, topRight) / itemButtons.Length;
		float barHeight = (Vector2.Distance(topLeft, bottomLeft) +
			Vector2.Distance(topRight, bottomRight)) * 0.5f;
		Vector2 anchorOrigin = new Vector2(panelRect.rect.xMax, panelRect.rect.yMax);
		for (int i = 0; i < itemButtons.Length; i++)
		{
			RectTransform button = itemButtons[i];
			if (button == null)
			{
				continue;
			}

			float t = (i + 0.5f) / itemButtons.Length;
			Vector2 center = Vector2.Lerp(Vector2.Lerp(topLeft, topRight, t),
				Vector2.Lerp(bottomLeft, bottomRight, t), 0.5f);
			button.anchoredPosition = center - anchorOrigin;
			button.sizeDelta = new Vector2(slotWidth * SlotWidthFill, barHeight * SlotHeightFill);
		}
	}

	private Vector2 ScreenToPanelLocal(Vector2 screenPoint, Camera eventCamera)
	{
		Vector2 localPoint;
		RectTransformUtility.ScreenPointToLocalPointInRectangle(
			panelRect, screenPoint, eventCamera, out localPoint);
		return localPoint;
	}

	private Camera GetCanvasCamera(Canvas canvas)
	{
		return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
			? canvas.worldCamera
			: null;
	}

	private void ApplySafeAreaOffset()
	{
		if (canvasRect == null || itemButtons == null)
		{
			return;
		}

		Rect safeArea = Screen.safeArea;
		Vector2 safeOffset = Vector2.zero;
		if (safeArea.xMax < Screen.width || safeArea.yMax < Screen.height)
		{
			Vector2 safeTopRight;
			Camera eventCamera = GetCanvasCamera(mobileCanvas);
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
				canvasRect, new Vector2(safeArea.xMax, safeArea.yMax), eventCamera, out safeTopRight))
			{
				safeOffset = new Vector2(
					Mathf.Min(0f, safeTopRight.x - canvasRect.rect.xMax),
					Mathf.Min(0f, safeTopRight.y - canvasRect.rect.yMax));
			}
		}
		for (int i = 0; i < itemButtons.Length; i++)
		{
			if (itemButtons[i] != null)
			{
				itemButtons[i].anchoredPosition = itemButtons[i].anchoredPosition -
					appliedSafeOffset + safeOffset;
			}
		}
		appliedSafeOffset = safeOffset;
	}
}
