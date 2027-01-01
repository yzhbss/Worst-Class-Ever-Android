using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DroneRotorVisual : MonoBehaviour
{
	[Serializable]
	private struct Rotor
	{
		[InspectorName("桨叶")]
		public Transform target;

		[InspectorName("本地旋转轴")]
		public Vector3 localAxis;

		[InspectorName("反向旋转")]
		public bool reverse;

		[InspectorName("静态桨叶")]
		public Renderer bladeRenderer;

		[InspectorName("高速桨盘")]
		public Renderer blurRenderer;
	}

	[SerializeField]
	[InspectorName("飞行转速（转/分钟）")]
	[Min(0f)]
	[Tooltip("运行游戏时可直接调整。由飞行逻辑控制启停；相邻旋翼反向旋转。")]
	private float revolutionsPerMinute = 2400f;

	[SerializeField]
	[InspectorName("画面显示转速上限（转/分钟）")]
	[Min(0f)]
	[Tooltip("独立限制画面里的桨叶速度，避免高转速与帧率撞频。推力与转向负载仍影响显示速度和拖影。")]
	private float visualRevolutionsPerMinute = 320f;

	[SerializeField]
	[InspectorName("桨叶配置")]
	private Rotor[] rotors = Array.Empty<Rotor>();

	private float speedMultiplier;

	private float thrustLoad;

	private float yawLoad;

	private float shownThrust;

	private float shownYaw;

	private MaterialPropertyBlock blurProperties;

	private static readonly int MotionStrength = Shader.PropertyToID("_MotionStrength");

	private static readonly int SpinDirection = Shader.PropertyToID("_SpinDirection");

	public float RevolutionsPerMinute
	{
		get
		{
			return revolutionsPerMinute;
		}
		set
		{
			revolutionsPerMinute = Mathf.Max(0f, value);
		}
	}

	public void SetSpeedMultiplier(float value)
	{
		speedMultiplier = Mathf.Max(0f, value);
		if (speedMultiplier <= 0f)
		{
			thrustLoad = (yawLoad = (shownThrust = (shownYaw = 0f)));
			SetBlur(enabled: false);
		}
	}

	public void SetFlightLoad(float thrust, float yaw)
	{
		thrustLoad = Mathf.Clamp01(thrust);
		yawLoad = Mathf.Clamp(yaw, -1f, 1f);
	}

	private void Update()
	{
		Tick(Time.deltaTime);
	}

	private void Tick(float dt)
	{
		if (speedMultiplier <= 0f || dt <= 0f)
		{
			return;
		}
		float t = 1f - Mathf.Exp((0f - dt) / 0.08f);
		shownThrust = Mathf.Lerp(shownThrust, thrustLoad, t);
		shownYaw = Mathf.Lerp(shownYaw, yawLoad, t);
		for (int i = 0; i < rotors.Length; i++)
		{
			Rotor rotor = rotors[i];
			float num = Mathf.Max(0f, revolutionsPerMinute) * speedMultiplier * (1f + shownThrust * 0.18f + (rotor.reverse ? 1f : (-1f)) * shownYaw * 0.12f);
			float num2 = Mathf.Min(Mathf.Min(num, Mathf.Max(0f, visualRevolutionsPerMinute) * speedMultiplier * (1f + shownThrust * 0.18f + (rotor.reverse ? 1f : (-1f)) * shownYaw * 0.12f)) * 6f * dt, 45f);
			if (rotor.target != null && rotor.localAxis.sqrMagnitude > 0f)
			{
				rotor.target.Rotate(rotor.localAxis, rotor.reverse ? (0f - num2) : num2, Space.Self);
			}
			bool flag = num >= 600f && rotor.blurRenderer != null;
			if (rotor.bladeRenderer != null)
			{
				rotor.bladeRenderer.enabled = true;
			}
			if (!(rotor.blurRenderer != null))
			{
				continue;
			}
			rotor.blurRenderer.enabled = flag;
			if (flag)
			{
				if (blurProperties == null)
				{
					blurProperties = new MaterialPropertyBlock();
				}
				rotor.blurRenderer.GetPropertyBlock(blurProperties);
				blurProperties.SetFloat(MotionStrength, Mathf.Clamp(num / 2400f, 0f, 1.5f));
				blurProperties.SetFloat(SpinDirection, rotor.reverse ? (-1f) : 1f);
				rotor.blurRenderer.SetPropertyBlock(blurProperties);
			}
		}
	}

	private void SetBlur(bool enabled)
	{
		Rotor[] array = rotors;
		for (int i = 0; i < array.Length; i++)
		{
			Rotor rotor = array[i];
			if (rotor.bladeRenderer != null)
			{
				rotor.bladeRenderer.enabled = true;
			}
			if (rotor.blurRenderer != null)
			{
				rotor.blurRenderer.enabled = enabled;
			}
		}
	}

	private void OnDisable()
	{
		SetSpeedMultiplier(0f);
	}
}
