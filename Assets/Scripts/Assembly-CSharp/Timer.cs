using Cysharp.Threading.Tasks;
using UnityEngine;

public class Timer : IRecycle
{
	public float m_Delay;

	public float m_Interval;

	public int m_IntervalCount;

	public int m_IntervalTotal;

	private AutoResetUniTaskCompletionSource<uint> _taskCompletionSource;

	public TimeManager.TimerParammHandlerArgs m_IntervalCallBack;

	public TimeManager.TimerParammHandlerArgs m_CompleteCallBack;

	private object m_IntervalArgs;

	private object m_CompleteArgs;

	public float m_StartTime;

	public float m_TargetTime;

	public float m_TotalTime;

	public bool markAsRemove;

	public bool paused;

	public bool completeFuncUsed;

	private float pauseRemainTime;

	public bool completed { get; private set; }

	public uint m_uID { get; private set; }

	public int m_ID { get; private set; }

	public Timer()
	{
		m_ID = TimeManager.TimerIDIdx++;
		m_uID = TimeManager.TimerUIDIdx++;
	}

	public void Wake(float delay, TimeManager.TimerParammHandlerArgs callback, object args)
	{
		Wake(delay, 0f, 0, null, callback, args);
	}

	public void Wake2(float delay, AutoResetUniTaskCompletionSource<uint> taskCompletionSource)
	{
		m_uID = TimeManager.TimerUIDIdx++;
		m_Delay = delay;
		m_Interval = 0f;
		m_IntervalCount = 0;
		m_IntervalTotal = 0;
		m_CompleteCallBack = null;
		m_IntervalCallBack = null;
		m_CompleteArgs = null;
		m_IntervalArgs = null;
		_taskCompletionSource = taskCompletionSource;
		m_StartTime = Time.realtimeSinceStartup;
		m_TargetTime = m_StartTime + m_Delay;
		m_TotalTime = m_Delay;
		completed = false;
	}

	public void Wake(float delay, float interval, int intervalCount, TimeManager.TimerParammHandlerArgs intervalCallback, TimeManager.TimerParammHandlerArgs completeCallback = null, object args = null)
	{
		m_uID = TimeManager.TimerUIDIdx++;
		m_Delay = delay;
		m_Interval = interval;
		m_IntervalCount = intervalCount;
		m_IntervalTotal = intervalCount;
		m_CompleteCallBack = completeCallback;
		m_IntervalCallBack = intervalCallback;
		m_CompleteArgs = args;
		m_IntervalArgs = args;
		_taskCompletionSource = null;
		m_StartTime = Time.realtimeSinceStartup;
		m_TargetTime = m_StartTime + m_Delay;
		m_TotalTime = m_Delay;
		if (intervalCount > 0)
		{
			m_TotalTime += interval * (float)(intervalCount - 1);
		}
		completed = false;
	}

	public void Pause()
	{
		paused = true;
		pauseRemainTime = RemainTime();
	}

	public void Resume()
	{
		if (paused)
		{
			paused = false;
			m_StartTime = Time.realtimeSinceStartup - (m_TotalTime - pauseRemainTime);
			m_TargetTime = Time.realtimeSinceStartup + pauseRemainTime;
		}
	}

	public float RunedTime()
	{
		return Time.realtimeSinceStartup - m_StartTime;
	}

	public float RemainTime()
	{
		return m_TargetTime - Time.realtimeSinceStartup;
	}

	public bool Tick()
	{
		if (completed)
		{
			return true;
		}
		if (markAsRemove)
		{
			return true;
		}
		if (paused)
		{
			return false;
		}
		if (m_IntervalCount > 0 && m_Interval != 0f)
		{
			m_IntervalCount--;
			OnInterval();
			if (m_IntervalCount > 0)
			{
				m_TargetTime = Time.realtimeSinceStartup + m_Interval;
				return false;
			}
		}
		OnComplete();
		return true;
	}

	private void OnComplete()
	{
		completeFuncUsed = true;
		completed = true;
		if (m_CompleteCallBack != null)
		{
			m_CompleteCallBack(m_CompleteArgs);
		}
		else if (_taskCompletionSource != null)
		{
			_taskCompletionSource.TrySetResult(m_uID);
		}
	}

	private void OnInterval()
	{
		if (m_IntervalCallBack != null)
		{
			m_IntervalCallBack(m_IntervalArgs);
		}
	}

	public void Stop()
	{
		if (!completed)
		{
			markAsRemove = true;
		}
	}

	public void Recycle()
	{
		m_Delay = 0f;
		m_Interval = 0f;
		m_StartTime = 0f;
		m_TargetTime = 0f;
		m_IntervalCount = 0;
		m_IntervalTotal = 0;
		m_TotalTime = 0f;
		m_CompleteCallBack = null;
		m_IntervalCallBack = null;
		m_CompleteArgs = null;
		m_IntervalArgs = null;
		_taskCompletionSource = null;
		markAsRemove = false;
		completeFuncUsed = false;
	}
}
