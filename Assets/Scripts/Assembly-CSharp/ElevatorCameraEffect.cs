using Cinemachine;
using UnityEngine;

public sealed class ElevatorCameraEffect : CinemachineExtension
{
	public ElevatorComponent Elevator { get; set; }

	protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
	{
		if (stage == CinemachineCore.Stage.Finalize && Elevator != null && SettingManager.CameraMotionEnabled && Elevator.GetCameraMotion(out var offset, out var roll))
		{
			state.PositionCorrection += offset;
			state.OrientationCorrection *= Quaternion.Euler(0f, 0f, roll);
		}
	}
}
