using UnityEngine;

[ExecuteAlways]
public class ScreenSpacePlacement : MonoBehaviour
{
	[SerializeField]
	private Camera m_Cam;

	[SerializeField]
	private Transform m_FlareObject;

	private bool m_MouseDown;

	private void OnGUI()
	{
		Event current = Event.current;
		Vector2 vector = default;
		if (current.type == EventType.MouseDown)
		{
			m_MouseDown = true;
		}
		if (current.type == EventType.MouseUp)
		{
			m_MouseDown = false;
		}
		vector.x = current.mousePosition.x;
		vector.y = (float)m_Cam.pixelHeight - current.mousePosition.y;
		if (m_FlareObject != null && vector.x > 0f && vector.y > 0f && vector.x < (float)m_Cam.pixelWidth && vector.y < (float)m_Cam.pixelHeight)
		{
			Vector3 position = m_Cam.ScreenToWorldPoint(new Vector3(vector.x, vector.y, m_Cam.nearClipPlane));
			if (m_MouseDown)
			{
				m_FlareObject.position = position;
			}
		}
	}
}
