using UnityEngine;

[DefaultExecutionOrder(-100)]
public class LateCameraUpdateDriver : MonoBehaviour
{
	private static LateCameraUpdateDriver _instance;

	private CameraComponent _cameraComponent;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Create()
	{
		if (!(_instance != null))
		{
			GameObject obj = new GameObject("[LateCameraUpdateDriver]");
			Object.DontDestroyOnLoad(obj);
			_instance = obj.AddComponent<LateCameraUpdateDriver>();
		}
	}

	private void LateUpdate()
	{
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		Unit unit = ((instance != null) ? instance.localPlayer : null);
		if (unit == null)
		{
			_cameraComponent = null;
			return;
		}
		if (_cameraComponent == null || _cameraComponent.owner != unit)
		{
			_cameraComponent = unit.GetComponent<CameraComponent>();
		}
		_cameraComponent?.ApplyCameraPoseLate(Time.deltaTime);
	}
}
