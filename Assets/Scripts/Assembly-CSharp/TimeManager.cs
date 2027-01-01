using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class TimeManager : MonoSingletonT<TimeManager>
{
	public delegate void TimerParammHandlerArgs(object args);

	private List<Timer> m_WaitWakeTimerList = new List<Timer>();

	private Dictionary<uint, Timer> m_WakeTimerList = new Dictionary<uint, Timer>();

	private Dictionary<uint, Timer> m_RemoveMap = new Dictionary<uint, Timer>();

	private ObjectPoolT<Timer> m_TimerPool = new ObjectPoolT<Timer>();

	private ObjectPoolT<TimerNexter> m_NexterPool = new ObjectPoolT<TimerNexter>();

	private List<Action> endActions = new List<Action>();

	public static int TimerIDIdx;

	public static uint TimerUIDIdx;

	private List<TimerNexter> mNextCallAction = new List<TimerNexter>();

	protected override void OnInit()
	{
		base.OnInit();
		MonoSingletonT<TimeManager>.Pause = false;
		m_TimerPool.SetFactoryFunc(OnSetTimerFactoryFunc);
		m_NexterPool.SetFactoryFunc(OnSetNexterFactoryFunc);
	}

	private TimerNexter OnSetNexterFactoryFunc()
	{
		return new TimerNexter();
	}

	private Timer OnSetTimerFactoryFunc()
	{
		return new Timer();
	}

	protected override void OnSingletonDestroy()
	{
		base.OnSingletonDestroy();
		endActions.Clear();
		mNextCallAction.Clear();
	}

	public void StopAllTimer()
	{
		foreach (Timer waitWakeTimer in m_WaitWakeTimerList)
		{
			BackTimerToPool(waitWakeTimer, includeWait: false);
		}
		foreach (Timer value in m_RemoveMap.Values)
		{
			BackTimerToPool(value);
		}
		foreach (Timer value2 in m_WakeTimerList.Values)
		{
			m_TimerPool.Push(value2);
		}
		foreach (TimerNexter item in mNextCallAction)
		{
			m_NexterPool.Push(item);
		}
		m_WaitWakeTimerList.Clear();
		m_WakeTimerList.Clear();
		m_RemoveMap.Clear();
		mNextCallAction.Clear();
	}

	public void StopCoroutines()
	{
		StopAllCoroutines();
	}

	public void Update()
	{
		if (MonoSingletonT<TimeManager>.Pause)
		{
			return;
		}
		UpdateNextFrameAction();
		if (m_RemoveMap.Count > 0)
		{
			foreach (Timer value in m_RemoveMap.Values)
			{
				BackTimerToPool(value);
			}
			m_RemoveMap.Clear();
		}
		if (m_WaitWakeTimerList.Count > 0)
		{
			lock (m_WaitWakeTimerList)
			{
				foreach (Timer waitWakeTimer in m_WaitWakeTimerList)
				{
					if (waitWakeTimer.markAsRemove)
					{
						PutInWaitForRemove(waitWakeTimer);
					}
					else
					{
						m_WakeTimerList.Add(waitWakeTimer.m_uID, waitWakeTimer);
					}
				}
				m_WaitWakeTimerList.Clear();
			}
		}
		foreach (Timer value2 in m_WakeTimerList.Values)
		{
			if (!(value2.m_TargetTime <= Time.realtimeSinceStartup))
			{
				continue;
			}
			lock (value2)
			{
				if (value2.Tick())
				{
					PutInWaitForRemove(value2);
				}
			}
		}
	}

	public void LateUpdate()
	{
		if (endActions.Count == 0)
		{
			return;
		}
		for (int i = 0; i < endActions.Count; i++)
		{
			if (endActions[i] != null)
			{
				endActions[i]();
			}
		}
		endActions.Clear();
	}

	private void UpdateNextFrameAction()
	{
		int frameCount = Time.frameCount;
		for (int num = mNextCallAction.Count - 1; num >= 0; num--)
		{
			TimerNexter timerNexter = mNextCallAction[num];
			if (timerNexter == null || timerNexter.callback == null)
			{
				mNextCallAction.RemoveAt(num);
			}
			else if (timerNexter.frameIdx == frameCount)
			{
				timerNexter.callback?.Invoke(timerNexter.Param);
				m_NexterPool.Push(timerNexter);
				mNextCallAction.RemoveAt(num);
			}
		}
	}

	public Timer DelayCall(float delayTime, TimerParammHandlerArgs callback, object args = null)
	{
		lock (m_TimerPool)
		{
			Timer timer = m_TimerPool.Get();
			if (MonoSingletonT<TimeManager>.Pause)
			{
				return timer;
			}
			timer.Wake(delayTime, callback, args);
			PutInWaitForWake(timer);
			return timer;
		}
	}

	public UniTask<uint> DelayCall(float delayTime, out uint timerUID)
	{
		AutoResetUniTaskCompletionSource<uint> autoResetUniTaskCompletionSource = AutoResetUniTaskCompletionSource<uint>.Create();
		lock (m_TimerPool)
		{
			Timer timer = m_TimerPool.Get();
			if (MonoSingletonT<TimeManager>.Pause)
			{
				timerUID = 0u;
				autoResetUniTaskCompletionSource.TrySetCanceled();
				return autoResetUniTaskCompletionSource.Task;
			}
			timer.Wake2(delayTime, autoResetUniTaskCompletionSource);
			PutInWaitForWake(timer);
			timerUID = timer.m_uID;
			return autoResetUniTaskCompletionSource.Task;
		}
	}

	public Timer DelayCallInterval(float delayTime, float interval, int intervalCount, TimerParammHandlerArgs intervalAct, TimerParammHandlerArgs completeAct = null, object args = null)
	{
		lock (m_TimerPool)
		{
			Timer timer = m_TimerPool.Get();
			if (MonoSingletonT<TimeManager>.Pause)
			{
				return timer;
			}
			timer.Wake(delayTime, interval, intervalCount, intervalAct, completeAct, args);
			PutInWaitForWake(timer);
			return timer;
		}
	}

	public void CallNextFrame(TimerParammHandlerArgs method, object args)
	{
		TimerNexter timerNexter = m_NexterPool.Get();
		timerNexter.Init(Time.frameCount + 1, method, args);
		mNextCallAction.Add(timerNexter);
	}

	public void StopTimer(uint uID)
	{
		if (uID == 0 || m_RemoveMap.ContainsKey(uID))
		{
			return;
		}
		if (!m_WakeTimerList.TryGetValue(uID, out var value))
		{
			value = m_WaitWakeTimerList.Find((Timer t) => t.m_uID == uID);
		}
		if (value != null)
		{
			Timer timer = value;
			value = null;
			timer.markAsRemove = true;
			PutInWaitForRemove(timer);
		}
	}

	public float GetTimerRuned(uint uID)
	{
		if (uID == 0)
		{
			return 0f;
		}
		if (m_WakeTimerList.TryGetValue(uID, out var value))
		{
			return value.RunedTime();
		}
		return 0f;
	}

	public bool GetTimer(uint uID, ref Timer timer)
	{
		if (m_WakeTimerList.TryGetValue(uID, out timer))
		{
			return true;
		}
		return false;
	}

	private void PutInWaitForWake(Timer timer)
	{
		if (m_WaitWakeTimerList.Contains(timer))
		{
			DebugUtil.LogE("PutInWaitForWake " + timer.m_uID);
		}
		else
		{
			m_WaitWakeTimerList.Add(timer);
		}
	}

	private void PutInWaitForRemove(Timer timer)
	{
		if (!m_RemoveMap.ContainsKey(timer.m_uID))
		{
			m_RemoveMap.Add(timer.m_uID, timer);
		}
	}

	private void BackTimerToPool(Timer timer, bool includeWait = true)
	{
		if (m_WaitWakeTimerList.Contains(timer) & includeWait)
		{
			m_WaitWakeTimerList.Remove(timer);
		}
		if (m_WakeTimerList.ContainsKey(timer.m_uID))
		{
			m_WakeTimerList.Remove(timer.m_uID);
		}
		m_TimerPool.Push(timer);
	}

	public IEnumerator StartCoroutineAsyn(IEnumerator ie)
	{
		StartCoroutine(ie);
		return ie;
	}

	public void StartCoroutineAsyn(string ie, object para)
	{
		StartCoroutine(ie, para);
	}

	public void StopCoroutineAsyn(string func)
	{
		StopCoroutine(func);
	}

	public void StopCoroutineAsyn(IEnumerator func)
	{
		StopCoroutine(func);
	}
}
