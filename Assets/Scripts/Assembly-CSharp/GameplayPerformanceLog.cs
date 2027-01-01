using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

internal sealed class GameplayPerformanceLog
{
	private sealed class Sample
	{
		internal string marker;

		internal string asset;

		internal int calls;

		internal int peakFrame;

		internal int slowestFrame;

		internal int unitId;

		internal int currentFrame = -1;

		internal ulong uid;

		internal double totalMs;

		internal double peakFrameMs;

		internal double slowestCallMs;

		internal double currentFrameMs;
	}

	private const int RowsPerReport = 12;

	private readonly Dictionary<string, Sample> samples = new Dictionary<string, Sample>();

	private double nextReportTime;

	internal static GameplayPerformanceLog Active { get; private set; }

	internal static void Tick(bool enabled)
	{
		if (!enabled)
		{
			if (Active != null)
			{
				Active.Report();
			}
			Active = null;
			return;
		}
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (Active == null)
		{
			Active = new GameplayPerformanceLog
			{
				nextReportTime = realtimeSinceStartupAsDouble + 5.0
			};
		}
		else if (realtimeSinceStartupAsDouble >= Active.nextReportTime)
		{
			Active.Report();
			Active.nextReportTime = realtimeSinceStartupAsDouble + 5.0;
		}
	}

	internal void RecordGameplay(string marker, long ticks, int unitId, ulong uid, string asset)
	{
		if (!samples.TryGetValue(marker, out var value))
		{
			value = new Sample
			{
				marker = marker
			};
			samples.Add(marker, value);
		}
		int frameCount = Time.frameCount;
		if (value.currentFrame != frameCount)
		{
			value.currentFrame = frameCount;
			value.currentFrameMs = 0.0;
		}
		double num = (double)ticks * (1000.0 / (double)Stopwatch.Frequency);
		value.calls++;
		value.totalMs += num;
		value.currentFrameMs += num;
		if (value.currentFrameMs > value.peakFrameMs)
		{
			value.peakFrameMs = value.currentFrameMs;
			value.peakFrame = frameCount;
		}
		if (num > value.slowestCallMs)
		{
			value.slowestCallMs = num;
			value.slowestFrame = frameCount;
			value.unitId = unitId;
			value.uid = uid;
			value.asset = asset;
		}
	}

	private void Report()
	{
		if (samples.Count == 0)
		{
			return;
		}
		List<Sample> list = new List<Sample>(samples.Values);
		list.Sort((Sample a, Sample b) => b.peakFrameMs.CompareTo(a.peakFrameMs));
		StringBuilder stringBuilder = new StringBuilder("[GameplayCPU] 窗口内按同帧累计峰值排序（含子调用）");
		for (int num = 0; num < Math.Min(12, list.Count); num++)
		{
			Sample sample = list[num];
			stringBuilder.AppendFormat("\n{0}  帧峰值 {1:F2} ms @ {2}  最慢调用 {3:F2} ms @ {4}  窗口合计 {5:F2} ms / {6} 次", sample.marker, sample.peakFrameMs, sample.peakFrame, sample.slowestCallMs, sample.slowestFrame, sample.totalMs, sample.calls);
			if (sample.uid != 0L)
			{
				stringBuilder.AppendFormat("  单位 {0} / UID {1}", sample.unitId, sample.uid);
			}
			if (!string.IsNullOrEmpty(sample.asset))
			{
				stringBuilder.Append("  ").Append(sample.asset);
			}
		}
		samples.Clear();
		DebugUtil.LogI(stringBuilder.ToString());
	}
}
