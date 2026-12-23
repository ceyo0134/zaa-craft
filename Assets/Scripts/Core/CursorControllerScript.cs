using UnityEngine;

public class CursorControllerScript : MonoBehaviour
{
	public void LockCursor()
	{
		ControlFreak2.CFCursor.lockState = CursorLockMode.Locked; // Lock the cursor(prevent it from moving)
		ControlFreak2.CFCursor.visible = false;
	}
	public void UnlockCursor()
	{
		ControlFreak2.CFCursor.lockState = CursorLockMode.None; // Unlock the cursor(allow it to move)
		ControlFreak2.CFCursor.visible = true;
	}
}
