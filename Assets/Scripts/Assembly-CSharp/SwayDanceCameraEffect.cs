using Cinemachine;
using UnityEngine;

public sealed class SwayDanceCameraEffect : CinemachineExtension
{
	protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
	{
		if (stage != CinemachineCore.Stage.Finalize || !SettingManager.CameraMotionEnabled || !MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || localPlayer.IsStun)
		{
			return;
		}
		CameraComponent component = localPlayer.GetComponent<CameraComponent>();
		if (component == null || !component.IsActive || component.isSpectatorView || component.IsCameraLimited() || vcam.Follow == null || vcam.Follow != component.cameraPos_Stand)
		{
			return;
		}
		StudentRadioExerciseComponent component2 = localPlayer.GetComponent<StudentRadioExerciseComponent>();
		if (component2 == null || component2.Timeline?.IsShowtime != true)
		{
			Vector3 vector = localPlayer.GetComponent<StudentExpressionComponent>()?.GetExpressionCameraRotation() ?? Vector3.zero;
			if (!component.IsRadioExerciseChaseView)
			{
				vector += localPlayer.GetComponent<StudentRadioExercisePoseComponent>()?.CameraRotation ?? Vector3.zero;
			}
			if (vector != Vector3.zero)
			{
				state.OrientationCorrection *= Quaternion.Euler(vector);
			}
		}
	}
}
