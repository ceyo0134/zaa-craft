using UnityEngine;

public class Billboard : MonoBehaviour
{
	private void Start()
	{
		m_Camera = Camera.main;
	}
	private void LateUpdate()
	{
		Vector3 forward = m_Camera.transform.rotation * Vector3.forward;
		if (ZaaCraftMode.On) forward = Quaternion.Euler(0f, m_Camera.transform.eulerAngles.y, 0f) * Vector3.forward; // yukarı/aşağı bakınca resimler yatmasın
		transform.LookAt(transform.position + forward); // Look towards the player
	}
	private Camera m_Camera;
}
