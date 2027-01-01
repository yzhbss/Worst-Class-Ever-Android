using Cinemachine;
using UnityEngine;

namespace WorstClassEver.Music
{
	[AddComponentMenu("")]
	public sealed class BeatCameraEffect : CinemachineExtension
	{
		private int lastFrame = -2;

		private Quaternion lastOrientation;

		private float weight;

		protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
		{
			if (stage != CinemachineCore.Stage.Finalize)
			{
				return;
			}
			if (!SettingManager.CameraMotionEnabled || !MonoSingletonT<UnitManager>.IsSingletonActive() || !Dance.TryGetCameraNod(out var nod))
			{
				ResetMotion();
				return;
			}
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			CameraComponent cameraComponent = localPlayer?.GetComponent<CameraComponent>();
			if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || cameraComponent == null || !cameraComponent.IsActive || cameraComponent.isSpectatorView || vcam != cameraComponent.VirtualCamera || vcam.Follow == null)
			{
				ResetMotion();
				return;
			}
			int frameCount = Time.frameCount;
			float unscaledDeltaTime;
			int num;
			if (frameCount != lastFrame)
			{
				unscaledDeltaTime = Time.unscaledDeltaTime;
				if (frameCount == lastFrame + 1)
				{
					num = ((deltaTime >= 0f) ? 1 : 0);
					if (num != 0)
					{
						goto IL_00c5;
					}
				}
				else
				{
					num = 0;
				}
				weight = 0f;
				goto IL_00c5;
			}
			goto IL_01ae;
			IL_01ae:
			if (nod != 0f)
			{
				state.OrientationCorrection *= Quaternion.Euler(nod * weight, 0f, 0f);
			}
			return;
			IL_00c5:
			float value = ((num != 0 && unscaledDeltaTime > 0f) ? (Quaternion.Angle(lastOrientation, state.RawOrientation) / unscaledDeltaTime) : 0f);
			Vector3 vector = localPlayer.GetComponent<ForceComponent>()?.Velocity ?? Vector3.zero;
			float a = Mathf.InverseLerp(0.25f, 2.5f, new Vector2(vector.x, vector.z).magnitude);
			float b = Mathf.InverseLerp(30f, 150f, value);
			float num2 = Mathf.Lerp(1f, 0.2f, Mathf.Max(a, b));
			float num3 = ((num2 < weight) ? 16f : 6f);
			weight = Mathf.Lerp(weight, num2, 1f - Mathf.Exp((0f - num3) * unscaledDeltaTime));
			lastOrientation = state.RawOrientation;
			lastFrame = frameCount;
			goto IL_01ae;
		}

		private void ResetMotion()
		{
			lastFrame = -2;
			weight = 0f;
		}
	}
}
