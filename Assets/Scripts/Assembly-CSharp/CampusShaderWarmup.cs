using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class CampusShaderWarmup
{
	private sealed class CampusBudget
	{
		private int frame = -1;

		private int slowFrames;

		public CampusShaderWarmup ride;

		public int remaining;

		public double deadline;

		public int BeginFrame()
		{
			if (frame != Time.frameCount)
			{
				frame = Time.frameCount;
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				slowFrames = ((unscaledDeltaTime > 0.05f) ? (slowFrames + 1) : 0);
				bool flag = ride != null && unscaledDeltaTime <= 0.033f;
				remaining = (flag ? 4 : ((ride == null) ? 1 : 2));
				if (slowFrames > 0)
				{
					remaining = ((slowFrames % 8 == 0) ? 1 : 0);
				}
				deadline = Time.realtimeSinceStartupAsDouble + (flag ? 0.005 : 0.002);
			}
			return remaining;
		}
	}

	private bool cancelled;

	private CampusBudget budget = new CampusBudget();

	private bool startupCascades;

	internal bool Ready { get; private set; }

	internal bool Failed { get; private set; }

	internal bool CampusRiding
	{
		get
		{
			return budget.ride == this;
		}
		set
		{
			if (value)
			{
				budget.ride = this;
			}
			else if (budget.ride == this)
			{
				budget.ride = null;
			}
		}
	}

	internal Campus134ShaderSet CampusSet { get; private set; }

	internal void Cancel()
	{
		cancelled = true;
		CampusRiding = false;
	}

	private bool PumpTier(Campus134ShaderSet set, int tier, bool cascades, double deadline, int limit)
	{
		Campus134ShaderSet.Tier tier2 = set.groups[tier];
		if (tier == 0 && !PumpCampus(set.Priority(cascades), deadline, limit))
		{
			return false;
		}
		if (!PumpCampus(tier2.Shadow(cascades), deadline, limit))
		{
			return false;
		}
		return PumpCampus(tier2.common, deadline, limit);
	}

	private bool PumpCampus(ShaderVariantCollection collection, double deadline, int limit)
	{
		if (collection.variantCount == 0 || collection.isWarmedUp)
		{
			return true;
		}
		for (int i = 0; i < limit; i++)
		{
			if (budget.remaining <= 0)
			{
				break;
			}
			if (!(Time.realtimeSinceStartupAsDouble < deadline))
			{
				break;
			}
			budget.remaining--;
			if (collection.WarmUpProgressively(1))
			{
				return true;
			}
		}
		return false;
	}

	private static bool UsesCascades()
	{
		UniversalRenderPipelineAsset universalRenderPipelineAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
		if ((bool)universalRenderPipelineAsset)
		{
			return universalRenderPipelineAsset.shadowCascadeCount > 1;
		}
		return false;
	}

	internal async UniTaskVoid WarmStartupAsync(CancellationToken token)
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			Ready = true;
			return;
		}
		double start = Time.realtimeSinceStartupAsDouble;
		try
		{
			await UniTask.NextFrame(token);
			Campus134ShaderSet set = (await Resources.LoadAsync<Campus134ShaderSet>("Campus134/ElevatorShaders")) as Campus134ShaderSet;
			token.ThrowIfCancellationRequested();
			if (!set || set.groups == null || set.groups.Length != 3)
			{
				throw new InvalidOperationException("缺少查岗首屏变体，请重新生成 134 清单。");
			}
			bool cascades = UsesCascades();
			CampusSet = set;
			startupCascades = cascades;
			int startupCount = set.Count(0, cascades);
			if (startupCount == 0)
			{
				throw new InvalidOperationException("请重新生成 134 分画质首屏清单。");
			}
			Debug.Log(string.Format("[查岗启动预热] {0}，后台预热首屏 {1} 个变体，登录流程继续。", cascades ? "级联阴影" : "普通阴影", startupCount));
			int num;
			do
			{
				await UniTask.NextFrame(token);
				if (UsesCascades() != cascades)
				{
					cancelled = true;
					Debug.Log("[查岗启动预热] 阴影模式已切换，停止旧队列，将在乘梯时按新画质补查。");
					return;
				}
				num = budget.BeginFrame();
			}
			while (num == 0 || !PumpTier(set, 0, cascades, budget.deadline, num));
			Ready = true;
			Debug.Log($"[查岗启动预热] 后台完成 {startupCount} 个，耗时 {(Time.realtimeSinceStartupAsDouble - start) * 1000.0:F0} ms。");
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			cancelled = true;
		}
		catch (Exception ex2)
		{
			Failed = true;
			Debug.LogWarning("[查岗启动预热] 后台预热中止，后续乘梯时补查。" + ex2.Message);
		}
	}

	internal async UniTaskVoid RunCampusAsync()
	{
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			Ready = true;
			return;
		}
		try
		{
			CampusShaderWarmup startup = (GameRoot.Inst ? GameRoot.Inst.CampusStartup : null);
			if (startup != null)
			{
				budget = startup.budget;
			}
			CampusRiding = true;
			Debug.Log("[查岗乘梯预热] 已关门发车，首屏和环境合计每帧最多 4 个、最多 8 个在途、预算 5ms。");
			await UniTask.NextFrame();
			if (cancelled)
			{
				return;
			}
			Campus134ShaderSet set = (await Resources.LoadAsync<Campus134ShaderSet>("Campus134/ElevatorShaders")) as Campus134ShaderSet;
			if (cancelled)
			{
				return;
			}
			if (!set || set.groups == null || set.groups.Length != 3)
			{
				throw new InvalidOperationException("缺少 134 变体集合，请重新生成查岗清单。");
			}
			CampusSet = set;
			bool cascades = UsesCascades();
			bool num = startup != null && !startup.Failed && !startup.cancelled && ((!startup.Ready && !startup.CampusSet) || (startup.CampusSet == set && startup.startupCascades == cascades));
			int num2 = (num ? 1 : 0);
			Debug.Log(num ? "[查岗乘梯预热] 复用启动任务，只预热剩余资源。" : "[查岗乘梯预热] 后台补查首屏并预热剩余资源。");
			for (int tier = num2; tier < set.groups.Length; tier++)
			{
				if (tier == 0 && set.Count(tier, cascades) == 0)
				{
					throw new InvalidOperationException($"134 第 {tier} 组变体缺失。");
				}
				while (!cancelled)
				{
					await UniTask.NextFrame();
					if (cancelled)
					{
						return;
					}
					bool flag = !CampusRiding;
					int num3 = budget.BeginFrame();
					if (num3 != 0)
					{
						double deadline = (flag ? Math.Min(budget.deadline, Time.realtimeSinceStartupAsDouble + 0.001) : budget.deadline);
						if (PumpTier(set, tier, cascades, deadline, num3))
						{
							break;
						}
					}
				}
				if (cancelled)
				{
					return;
				}
			}
			Ready = true;
		}
		catch (Exception arg)
		{
			if (!cancelled)
			{
				Failed = true;
				Debug.LogWarning($"查岗 Shader 预热停止，保留场景加载和落位检查。{arg}");
			}
		}
		finally
		{
			if (Failed || cancelled)
			{
				CampusRiding = false;
			}
		}
	}
}
