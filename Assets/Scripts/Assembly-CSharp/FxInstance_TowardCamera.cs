using TMPro;

public class FxInstance_TowardCamera : FxInstance
{
	public TextMeshPro textMesh;

	protected override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
	}

	protected override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (!(MonoSingletonT<SceneManager>.Instance.CameraCtr == null) && !(MonoSingletonT<SceneManager>.Instance.CameraCtr.MainCamera == null))
		{
			base.transform.forward = MonoSingletonT<SceneManager>.Instance.CameraCtr.MainCamera.transform.forward;
		}
	}
}
