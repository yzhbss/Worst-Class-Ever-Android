using Cinemachine;

public sealed class RadioExerciseCameraEffect : CinemachineExtension
{
	protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
	{
		if (stage == CinemachineCore.Stage.Finalize && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			CameraComponent obj = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<CameraComponent>();
			obj?.ApplyRadioExerciseFraming(vcam, ref state);
			obj?.ApplyThirdPersonStunFeedback(vcam, ref state);
		}
	}
}
