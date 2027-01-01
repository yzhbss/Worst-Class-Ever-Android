using System;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class ToiletFlushEffect : MonoBehaviour
{
	[Header("预制体节点")]
	public Renderer waterSurface;

	public Renderer rimFlow;

	public ParticleSystem droplets;

	[Header("水的外观")]
	[Tooltip("低饱和水色，轻微叠加在盆底上。")]
	public Color waterColor = new Color(0.38f, 0.44f, 0.42f, 1f);

	[Range(0f, 0.8f)]
	[Tooltip("越低越透明，盆底和物品越清晰。")]
	public float waterOpacity = 0.42f;

	[Range(0f, 1f)]
	public float reflectionStrength = 0.35f;

	[Range(0f, 1f)]
	public float foamAmount = 0.42f;

	[Header("水位与吸入（米）")]
	[Range(-0.04f, 0.02f)]
	[Tooltip("默认水位相对原网格的高度偏移。负数降低水面。")]
	public float idleLevelOffset = -0.013f;

	[Range(0f, 0.08f)]
	[Tooltip("整体水位下降量，按物品的平方下沉曲线同步；物品下沉距离改变时同比调整。")]
	public float waterLevelDrop = 0.054f;

	[Range(0f, 0.04f)]
	[Tooltip("中心漏斗在整体降水位之外的额外下陷深度。")]
	public float funnelDepth = 0.018f;

	[Range(0f, 0.02f)]
	[Tooltip("吸入完成时再往下吸一下的距离，然后开始回水。")]
	public float siphonDip = 0.008f;

	[Range(0.05f, 0.4f)]
	[Tooltip("吸到底部的短暂停顿。")]
	public float bottomHoldDuration = 0.12f;

	[Range(0.2f, 2f)]
	[Tooltip("从最低点回升到默认水位的时长。")]
	public float refillDuration = 0.85f;

	[Header("动画同步与预览")]
	[Range(0.1f, 2f)]
	[Tooltip("1 与物品公转角速度一致。游戏中会自动读取物品动画时长和圈数。")]
	public float swirlSpeed = 1f;

	[Min(0.1f)]
	[Tooltip("独立冲水和编辑器预览时长；绑定马桶时自动使用物品冲走时长。")]
	public float duration = 1f;

	[Min(0f)]
	[Tooltip("独立冲水的圈数；游戏中自动使用物品公转圈数。")]
	public float orbitTurns = 2f;

	[Tooltip("旋涡中心相对水面 UV 中心的偏移；绑定马桶时自动对齐物品冲水挂点。")]
	public Vector2 vortexCenter = new Vector2(-0.14f, -0.12f);

	[Range(0f, 25f)]
	public float dropletRate = 5f;

	private MaterialPropertyBlock properties;

	private float elapsed = -1f;

	private float strength;

	private float flowTime;

	private float drainAmount;

	private float levelDrop;

	private float progress;

	private float previousProgress;

	private float peakProgress;

	private float sinkDepth = 0.06f;

	private float recovery = -1f;

	private float recoveryDrop;

	private float recoveryDrain;

	private bool synchronized;

	private bool clogged;

	private float AngularSpeed => MathF.PI * 2f * orbitTurns / Mathf.Max(0.1f, duration);

	private void OnEnable()
	{
		ResetEffect();
	}

	private void OnDisable()
	{
		ResetEffect();
	}

	private void OnValidate()
	{
		duration = Mathf.Max(0.1f, duration);
		if (base.isActiveAndEnabled)
		{
			Apply();
		}
	}

	private void Update()
	{
		if (Application.isPlaying)
		{
			Tick(Time.deltaTime);
		}
	}

	public void ConfigureTiming(float seconds, float turns, float itemSinkDepth, Vector3 center)
	{
		duration = Mathf.Max(0.1f, seconds);
		orbitTurns = turns;
		sinkDepth = itemSinkDepth;
		if (waterSurface != null)
		{
			MeshFilter component = waterSurface.GetComponent<MeshFilter>();
			if (component != null && component.sharedMesh != null)
			{
				Vector3 vector = waterSurface.transform.InverseTransformPoint(center);
				Vector3 extents = component.sharedMesh.bounds.extents;
				vortexCenter = new Vector2(vector.x / Mathf.Max(0.01f, extents.x), vector.z / Mathf.Max(0.01f, extents.z));
			}
		}
	}

	public void SyncItemFlush(bool active, bool isClogged, float itemProgress)
	{
		bool flag = synchronized;
		clogged = isClogged;
		if (active)
		{
			float num = Mathf.Clamp01(itemProgress);
			if (!flag)
			{
				elapsed = (recovery = -1f);
				flowTime = num * orbitTurns * MathF.PI * 2f;
				peakProgress = num;
			}
			else
			{
				flowTime += Mathf.Max(0f, num - previousProgress) * orbitTurns * MathF.PI * 2f;
				peakProgress = Mathf.Max(peakProgress, num);
			}
			previousProgress = (progress = num);
			synchronized = true;
			SetSuction(peakProgress);
		}
		else
		{
			synchronized = false;
			if (flag || (clogged && elapsed >= 0f))
			{
				BeginRecovery();
			}
		}
		Apply();
	}

	[ContextMenu("Preview Flush / 预览冲水")]
	public void PlayFlush()
	{
		ResetEffect();
		elapsed = 0f;
		if (droplets != null)
		{
			droplets.Play(withChildren: true);
		}
	}

	[ContextMenu("Reset Water / 恢复静水")]
	public void ResetEffect()
	{
		elapsed = (recovery = -1f);
		strength = (flowTime = (drainAmount = (levelDrop = 0f)));
		progress = (previousProgress = (peakProgress = 0f));
		synchronized = (clogged = false);
		if (droplets != null)
		{
			ParticleSystem.EmissionModule emission = droplets.emission;
			emission.rateOverTime = 0f;
			droplets.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		Apply();
	}

	private void SetSuction(float p)
	{
		levelDrop = waterLevelDrop * (sinkDepth / 0.06f) * p * p;
		drainAmount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.9f, p));
	}

	private void BeginRecovery()
	{
		elapsed = -1f;
		recovery = 0f;
		recoveryDrop = levelDrop;
		recoveryDrain = drainAmount;
	}

	private void Tick(float dt)
	{
		if (!synchronized && elapsed < 0f && recovery < 0f && strength == 0f)
		{
			return;
		}
		if (!synchronized && elapsed >= 0f)
		{
			elapsed += dt;
			progress = Mathf.Clamp01(elapsed / duration);
			flowTime = progress * orbitTurns * MathF.PI * 2f;
			SetSuction(progress);
			if (elapsed >= duration)
			{
				BeginRecovery();
			}
		}
		bool flag = synchronized || elapsed >= 0f;
		float target = ((flag && !clogged) ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((synchronized ? peakProgress : progress) / 0.12f)) : 0f);
		strength = Mathf.MoveTowards(strength, target, dt * 10f);
		if (recovery >= 0f)
		{
			recovery += dt;
			float num = (clogged ? 0f : bottomHoldDuration);
			float num2 = (clogged ? Mathf.Min(0.55f, refillDuration) : refillDuration);
			float num3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num, num + num2, recovery));
			float num4 = (clogged ? 0f : (siphonDip * Mathf.Sin(Mathf.Clamp01(recovery / Mathf.Max(0.01f, num)) * MathF.PI * 0.5f)));
			levelDrop = (recoveryDrop + num4) * (1f - num3);
			drainAmount = recoveryDrain * (1f - num3);
			if (!clogged)
			{
				flowTime += AngularSpeed * strength * strength * dt;
			}
			if (recovery >= num + num2)
			{
				recovery = -1f;
				levelDrop = (drainAmount = 0f);
			}
		}
		if (droplets != null)
		{
			ParticleSystem.EmissionModule emission = droplets.emission;
			emission.rateOverTime = strength * (clogged ? 0f : dropletRate);
			if (strength > 0.1f && !clogged && !droplets.isPlaying)
			{
				droplets.Play(withChildren: true);
			}
			if (!flag && strength < 0.01f)
			{
				droplets.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
		Apply();
	}

	public void SamplePreview(float seconds)
	{
		PlayFlush();
		for (float num = 0f; num < seconds; num += 1f / 120f)
		{
			Tick(Mathf.Min(1f / 120f, seconds - num));
		}
		if (droplets != null)
		{
			droplets.Simulate(seconds, withChildren: true, restart: true);
		}
	}

	private void Apply()
	{
		if (properties == null)
		{
			properties = new MaterialPropertyBlock();
		}
		properties.SetColor("_WaterColor", waterColor);
		properties.SetFloat("_Opacity", waterOpacity);
		properties.SetFloat("_Reflection", reflectionStrength);
		properties.SetFloat("_FoamAmount", foamAmount);
		properties.SetFloat("_SwirlSpeed", swirlSpeed);
		properties.SetFloat("_FunnelDepth", funnelDepth);
		properties.SetFloat("_IdleLevelOffset", idleLevelOffset);
		properties.SetFloat("_WaterDrop", levelDrop);
		properties.SetVector("_VortexCenter", new Vector4(vortexCenter.x, vortexCenter.y, 0f, 0f));
		properties.SetFloat("_Flush", strength);
		properties.SetFloat("_FlowTime", flowTime);
		properties.SetFloat("_Drain", drainAmount);
		if (waterSurface != null)
		{
			waterSurface.SetPropertyBlock(properties);
		}
		if (droplets != null && waterSurface != null)
		{
			MeshFilter component = waterSurface.GetComponent<MeshFilter>();
			if (component != null && component.sharedMesh != null)
			{
				Vector3 extents = component.sharedMesh.bounds.extents;
				float num = 1f - levelDrop * 1.8f - drainAmount * 0.06f;
				Vector3 position = new Vector3(vortexCenter.x * extents.x * num, idleLevelOffset - levelDrop - drainAmount * funnelDepth + 0.002f, vortexCenter.y * extents.z * num);
				droplets.transform.position = waterSurface.transform.TransformPoint(position);
			}
		}
		if (rimFlow != null)
		{
			rimFlow.enabled = strength > 0.005f;
			rimFlow.SetPropertyBlock(properties);
		}
	}
}
