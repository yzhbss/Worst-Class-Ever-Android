using System;
using System.Collections.Generic;
using Mirror;
using Unity.Sync.Relay.Transport.Mirror;
using UnityEngine;

public class FPSShower : MonoBehaviour
{
	private enum DisplayMode
	{
		Player = 0,
		Compact = 1,
		Detailed = 2
	}

	private const double UpdateInterval = 0.5;

	private const double FramePeakWindow = 60.0;

	private const double ShortFrameWindow = 5.0;

	private readonly List<(string Label, string Value)> mRows = new List<(string, string)>();

	private readonly Queue<(double SampledAt, float FrameMs)> mFrameSamples = new Queue<(double, float)>();

	private readonly Queue<(double SampledAt, float FrameMs)> mShortFrameSamples = new Queue<(double, float)>();

	private float[] mSlowestFrames = Array.Empty<float>();

	private string mFpsText;

	private string mRttText;

	private int mFrameCount;

	private double mLastUpdate;

	private double mShortFrameLow = -1.0;

	private DisplayMode mDisplayMode;

	private Vector2 mScrollPosition;

	private GUIStyle mLabelStyle;

	private GUIStyle mValueStyle;

	private NetworkConnection mDisplayedConnection;

	private bool mDisplayedAsHost;

	internal double FramesPerSecond { get; private set; } = -1.0;

	internal double FrameLow1Percent60s { get; private set; } = -1.0;

	internal double DisplayedShortFrameLow
	{
		get
		{
			if (!IsDetailed)
			{
				return -1.0;
			}
			return mShortFrameLow;
		}
	}

	private bool IsDetailed => mDisplayMode == DisplayMode.Detailed;

	private void OnEnable()
	{
		mDisplayMode = DisplayMode.Player;
		mScrollPosition = Vector2.zero;
		mFrameCount = 0;
		mShortFrameLow = -1.0;
		FramesPerSecond = -1.0;
		FrameLow1Percent60s = -1.0;
		mLastUpdate = Time.realtimeSinceStartupAsDouble;
		mDisplayedConnection = null;
		mDisplayedAsHost = false;
		mFrameSamples.Clear();
		mShortFrameSamples.Clear();
		mFpsText = "FPS: --";
		mRttText = "RTT: --";
		mRows.Clear();
	}

	private void Update()
	{
		bool keyDown = Input.GetKeyDown(KeyCode.F3);
		if (keyDown)
		{
			mDisplayMode = mDisplayMode switch
			{
				DisplayMode.Player => DisplayMode.Compact, 
				DisplayMode.Compact => DisplayMode.Detailed, 
				_ => DisplayMode.Player, 
			};
			mScrollPosition = Vector2.zero;
		}
		mFrameCount++;
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		float frameMs = Time.unscaledDeltaTime * 1000f;
		RecordFrame(mFrameSamples, 60.0, realtimeSinceStartupAsDouble, frameMs);
		RecordFrame(mShortFrameSamples, 5.0, realtimeSinceStartupAsDouble, frameMs);
		double num = realtimeSinceStartupAsDouble - mLastUpdate;
		bool active = NetworkServer.active;
		NetworkConnectionToServer networkConnectionToServer = ((NetworkClient.isConnected && !active) ? NetworkClient.connection : null);
		if (!(num < 0.5) || keyDown || networkConnectionToServer != mDisplayedConnection || active != mDisplayedAsHost)
		{
			if (num >= 0.5)
			{
				FramesPerSecond = (double)mFrameCount / num;
				mFpsText = $"FPS: {FramesPerSecond:F0}";
				FrameLow1Percent60s = CalculateFrameLow(mFrameSamples);
				mFrameCount = 0;
				mLastUpdate = realtimeSinceStartupAsDouble;
			}
			mDisplayedConnection = networkConnectionToServer;
			mDisplayedAsHost = active;
			if (mDisplayMode == DisplayMode.Player)
			{
				double num2 = ((networkConnectionToServer != null) ? MonoSingletonT<NetManager>.Instance.GetLocalRttMs() : double.NaN);
				mRttText = (double.IsNaN(num2) ? "RTT: --" : $"RTT: {num2:F1}ms");
			}
			else
			{
				UpdateRows(networkConnectionToServer != null, active);
			}
		}
	}

	private void UpdateRows(bool connected, bool host)
	{
		mRows.Clear();
		if (IsDetailed)
		{
			mRows.Add(("网络详情", "F3 切换"));
		}
		if (FramesPerSecond >= 0.0)
		{
			mRows.Add((IsDetailed ? "帧率" : "帧", $"{FramesPerSecond:F0}"));
		}
		if (IsDetailed)
		{
			mShortFrameLow = CalculateFrameLow(mShortFrameSamples);
			if (mShortFrameLow >= 0.0)
			{
				mRows.Add(("5 秒 1% Low", $"{mShortFrameLow:F0}"));
			}
			AddMilliseconds("5 秒最慢帧", GetFramePeakMs(mShortFrameSamples));
			if (FrameLow1Percent60s >= 0.0)
			{
				mRows.Add(("60 秒 1% Low", $"{FrameLow1Percent60s:F0}"));
			}
			AddMilliseconds("60 秒最慢帧", GetFramePeakMs());
		}
		if (connected)
		{
			NetworkTime.ClientProbeStats clientProbeStats = NetworkTime.GetClientProbeStats();
			AddMilliseconds(IsDetailed ? "当前 RTT" : "RTT", clientProbeStats.RttMs);
			AddMilliseconds(IsDetailed ? "30 秒 RTT P95" : "P95", clientProbeStats.P95Ms);
			if (IsDetailed)
			{
				AddMilliseconds("30 秒 RTT P99", clientProbeStats.P99Ms);
				if (NetworkClient.bufferTime > 0.0)
				{
					AddMilliseconds("插值缓冲", NetworkClient.bufferTime * 1000.0);
				}
			}
		}
		if (!connected && !host)
		{
			return;
		}
		Transport active = Transport.active;
		if (IsDetailed)
		{
			if (active != null)
			{
				string item = ((active is RelayTransportMirror relayTransportMirror) ? $"UOS/{relayTransportMirror.m_transportType}" : active.GetType().Name);
				mRows.Add(("传输", item));
			}
			if (host && NetworkServer.actualTickRate > 0)
			{
				mRows.Add(("房主 Tick", $"{NetworkServer.actualTickRate} Hz"));
			}
		}
		if (!(active is RelayTransportMirror relayTransportMirror2) || !relayTransportMirror2.TryGetLinkDiagnostics(out var sample))
		{
			return;
		}
		AddMilliseconds(IsDetailed ? "中继 RTT" : "中继", sample.rttMs);
		if (IsDetailed)
		{
			if (sample.reliableResends >= 0)
			{
				mRows.Add(("可靠重传累计", sample.reliableResends.ToString()));
			}
			mRows.Add(("可靠待发", sample.pendingSegments.ToString()));
			mRows.Add(("本局可靠待发峰值", sample.peakPendingSegments.ToString()));
			if (sample.pendingSegments > 0)
			{
				AddMilliseconds("最老包等待", sample.oldestPendingMs);
			}
		}
	}

	private void AddMilliseconds(string label, double value)
	{
		mRows.Add((label, (value >= 0.0 && !double.IsNaN(value) && !double.IsInfinity(value)) ? $"{value:F0} ms" : "--"));
	}

	private static void RecordFrame(Queue<(double SampledAt, float FrameMs)> samples, double window, double now, float frameMs)
	{
		if (frameMs > 0f && !float.IsNaN(frameMs) && !float.IsInfinity(frameMs))
		{
			samples.Enqueue((now, frameMs));
		}
		while (samples.Count > 0 && now - samples.Peek().SampledAt > window)
		{
			samples.Dequeue();
		}
	}

	private double CalculateFrameLow(Queue<(double SampledAt, float FrameMs)> samples)
	{
		if (samples.Count == 0)
		{
			return -1.0;
		}
		int num = Mathf.Max(1, Mathf.CeilToInt((float)samples.Count * 0.01f));
		if (mSlowestFrames.Length < num)
		{
			mSlowestFrames = new float[Mathf.NextPowerOfTwo(num)];
		}
		else
		{
			Array.Clear(mSlowestFrames, 0, num);
		}
		foreach (var sample in samples)
		{
			float item = sample.FrameMs;
			if (item <= mSlowestFrames[0])
			{
				continue;
			}
			int num2 = 0;
			for (int num3 = 1; num3 < num; num3 = num2 * 2 + 1)
			{
				if (num3 + 1 < num && mSlowestFrames[num3 + 1] < mSlowestFrames[num3])
				{
					num3++;
				}
				if (item <= mSlowestFrames[num3])
				{
					break;
				}
				mSlowestFrames[num2] = mSlowestFrames[num3];
				num2 = num3;
			}
			mSlowestFrames[num2] = item;
		}
		if (num > 1)
		{
			Array.Sort(mSlowestFrames, 0, num);
		}
		double num4 = 0.0;
		for (int i = 0; i < num; i++)
		{
			num4 += (double)mSlowestFrames[i];
		}
		return 1000.0 * (double)num / num4;
	}

	internal float GetFramePeakMs()
	{
		return GetFramePeakMs(mFrameSamples);
	}

	private static float GetFramePeakMs(Queue<(double SampledAt, float FrameMs)> samples)
	{
		if (samples.Count == 0)
		{
			return float.NaN;
		}
		float num = 0f;
		foreach (var sample in samples)
		{
			num = Mathf.Max(num, sample.FrameMs);
		}
		return num;
	}

	private void OnGUI()
	{
		if (mDisplayMode == DisplayMode.Player)
		{
			if (Event.current.type == EventType.Repaint)
			{
				GUI.Label(new Rect((float)Screen.width - 80f, 0f, 80f, 25f), mFpsText);
				if (mDisplayedConnection != null)
				{
					GUI.Label(new Rect((float)Screen.width - 180f, 0f, 100f, 25f), mRttText);
				}
			}
		}
		else
		{
			if (mRows.Count == 0)
			{
				return;
			}
			float num = Mathf.Clamp((float)Screen.height / 1080f, 1f, 1.75f);
			float num2 = 12f * num;
			float num3 = 8f * num;
			float num4 = Mathf.Min((IsDetailed ? 330f : 164f) * num, (float)Screen.width - num2 * 2f);
			float num5 = (IsDetailed ? 24f : 27f) * num;
			float num6 = (float)mRows.Count * num5 + num3 * 2f;
			float num7 = Mathf.Min(num6, (float)Screen.height - num2 * 2f);
			if (num4 <= 0f || num7 <= 0f)
			{
				return;
			}
			bool flag = num7 < num6;
			bool flag2 = Event.current.type == EventType.Repaint;
			if (!flag && !flag2)
			{
				return;
			}
			Rect position = new Rect((float)Screen.width - num2 - num4, num2, num4, num7);
			if (flag2)
			{
				Color color = GUI.color;
				GUI.color = new Color(0f, 0f, 0f, 0.36f);
				GUI.DrawTexture(position, Texture2D.whiteTexture);
				GUI.color = color;
			}
			if (flag)
			{
				float num8 = Mathf.Max(0f, num4 - GUI.skin.verticalScrollbar.fixedWidth - 4f);
				mScrollPosition = GUI.BeginScrollView(position, mScrollPosition, new Rect(0f, 0f, num8, num6));
				if (flag2)
				{
					DrawRows(num3, num3, num8 - 2f * num3, num5, num);
				}
				GUI.EndScrollView();
			}
			else
			{
				DrawRows(position.x + num3, position.y + num3, num4 - 2f * num3, num5, num);
			}
		}
	}

	private void DrawRows(float x, float y, float width, float rowHeight, float scale)
	{
		if (mLabelStyle == null)
		{
			mLabelStyle = new GUIStyle(GUI.skin.label)
			{
				alignment = TextAnchor.MiddleLeft,
				normal = 
				{
					textColor = new Color(0.9f, 0.9f, 0.9f)
				}
			};
		}
		if (mValueStyle == null)
		{
			mValueStyle = new GUIStyle(GUI.skin.label)
			{
				alignment = TextAnchor.MiddleRight,
				fontStyle = FontStyle.Bold,
				normal = 
				{
					textColor = Color.white
				}
			};
		}
		mLabelStyle.fontSize = Mathf.RoundToInt((IsDetailed ? 14f : 13f) * scale);
		mValueStyle.fontSize = Mathf.RoundToInt((IsDetailed ? 18f : 23f) * scale);
		Rect position = new Rect(x, y, width, rowHeight);
		foreach (var (text, text2) in mRows)
		{
			GUI.Label(position, text, mLabelStyle);
			GUI.Label(position, text2, mValueStyle);
			position.y += rowHeight;
		}
	}
}
