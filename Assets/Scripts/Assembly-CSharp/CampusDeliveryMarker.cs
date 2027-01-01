using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public sealed class CampusDeliveryMarker : MonoBehaviour
{
	[SerializeField]
	private RectTransform marker;

	[SerializeField]
	private Text distanceText;

	private Canvas canvas;

	private int displayedMeters = -1;

	private void Awake()
	{
		canvas = GetComponentInParent<Canvas>();
	}

	private void LateUpdate()
	{
		BoxCollider boxCollider = CampusGateLayoutComponent.ActiveLayout?.DeliveryZone;
		Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		Camera camera = (MonoSingletonT<SceneManager>.IsSingletonActive() ? MonoSingletonT<SceneManager>.Instance.MainCamera : null);
		if (boxCollider == null || !boxCollider.gameObject.activeInHierarchy || unit?.transform == null || camera == null)
		{
			marker.gameObject.SetActive(value: false);
		}
		else
		{
			UpdateMarker(camera, boxCollider, unit.Position);
		}
	}

	private void UpdateMarker(Camera camera, BoxCollider zone, Vector3 playerPosition)
	{
		Vector3 vector = zone.transform.TransformPoint(zone.center - Vector3.up * (zone.size.y * 0.5f));
		Vector3 vector2 = camera.WorldToScreenPoint(vector);
		Canvas rootCanvas = canvas.rootCanvas;
		Camera cam = ((rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : rootCanvas.worldCamera);
		if (vector2.z < camera.nearClipPlane || vector2.z > camera.farClipPlane || !camera.pixelRect.Contains(vector2) || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)base.transform, vector2, cam, out var localPoint))
		{
			marker.gameObject.SetActive(value: false);
			return;
		}
		marker.localPosition = localPoint;
		int num = Mathf.RoundToInt(Vector3.Distance(playerPosition, vector));
		if (num != displayedMeters)
		{
			displayedMeters = num;
			distanceText.text = $"{num} m";
		}
		marker.gameObject.SetActive(value: true);
	}

	private void OnDisable()
	{
		marker.gameObject.SetActive(value: false);
	}
}
