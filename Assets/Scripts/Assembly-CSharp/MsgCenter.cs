using System;
using System.Collections.Generic;
using UnityEngine;

public class MsgCenter : SingletonT<MsgCenter>
{
	private Dictionary<int, Msg> mMessages;

	private ObjectPoolT<Msg> mMessagePool;

	protected override void OnInit()
	{
		mMessages = new Dictionary<int, Msg>();
		mMessagePool = ObjectManager.comPools.GetObjPool<Msg>();
	}

	protected override void OnReset()
	{
		base.OnReset();
		Clear();
	}

	public void Clear()
	{
		foreach (Msg value in mMessages.Values)
		{
			mMessagePool.Push(value);
		}
		mMessages.Clear();
	}

	public static void Register(int key, Action subscriber)
	{
		Action safeCallback = () =>
		{
			try
			{
				subscriber();
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0>(int key, Action<T0> subscriber)
	{
		Action<T0> safeCallback = (T0 argument0) =>
		{
			try
			{
				subscriber(argument0);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1>(int key, Action<T0, T1> subscriber)
	{
		Action<T0, T1> safeCallback = (T0 argument0, T1 argument1) =>
		{
			try
			{
				subscriber(argument0, argument1);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2>(int key, Action<T0, T1, T2> subscriber)
	{
		Action<T0, T1, T2> safeCallback = (T0 argument0, T1 argument1, T2 argument2) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2, T3>(int key, Action<T0, T1, T2, T3> subscriber)
	{
		Action<T0, T1, T2, T3> safeCallback = (T0 argument0, T1 argument1, T2 argument2, T3 argument3) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2, argument3);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2, T3, T4>(int key, Action<T0, T1, T2, T3, T4> subscriber)
	{
		Action<T0, T1, T2, T3, T4> safeCallback = (T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2, argument3, argument4);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2, T3, T4, T5>(int key, Action<T0, T1, T2, T3, T4, T5> subscriber)
	{
		Action<T0, T1, T2, T3, T4, T5> safeCallback = (T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2, argument3, argument4, argument5);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2, T3, T4, T5, T6>(int key, Action<T0, T1, T2, T3, T4, T5, T6> subscriber)
	{
		Action<T0, T1, T2, T3, T4, T5, T6> safeCallback = (T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2, argument3, argument4, argument5, argument6);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	public static void Register<T0, T1, T2, T3, T4, T5, T6, T7>(int key, Action<T0, T1, T2, T3, T4, T5, T6, T7> subscriber)
	{
		Action<T0, T1, T2, T3, T4, T5, T6, T7> safeCallback = (T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6, T7 argument7) =>
		{
			try
			{
				subscriber(argument0, argument1, argument2, argument3, argument4, argument5, argument6, argument7);
			}
			catch (Exception exception)
			{
				LogSubscriberException(key, exception);
			}
		};
		AddRegister(key, subscriber, safeCallback);
	}

	private static void AddRegister(int key, Delegate subscriber, Delegate safeCallback)
	{
		if ((object)subscriber == null)
		{
			throw new ArgumentNullException("subscriber");
		}
		MsgCenter instance = SingletonT<MsgCenter>.Instance;
		if (!instance.mMessages.TryGetValue(key, out var value))
		{
			value = instance.mMessagePool.Get();
			instance.mMessages.Add(key, value);
		}
		if ((object)value.Handlers != null && value.Handlers.GetType() != safeCallback.GetType())
		{
			throw new InvalidOperationException($"消息 {key} 的监听类型不一致：已有 {value.Handlers.GetType()}，新增 {safeCallback.GetType()}。");
		}
		value.Add(subscriber, safeCallback);
	}

	public static void UnRegister(int key)
	{
		MsgCenter instance = SingletonT<MsgCenter>.Instance;
		if (instance.mMessages.TryGetValue(key, out var value))
		{
			instance.mMessages.Remove(key);
			instance.mMessagePool.Push(value);
		}
	}

	public static void UnRegister(int key, object obj)
	{
		if (SingletonT<MsgCenter>.Instance.mMessages.TryGetValue(key, out var value))
		{
			value.RemoveObjFuncs(obj);
		}
	}

	public static void UnRegisterObj(object obj)
	{
		MsgCenter instance = SingletonT<MsgCenter>.Instance;
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, Msg> mMessage in instance.mMessages)
		{
			mMessage.Value.RemoveObjFuncs(obj);
			if (mMessage.Value.Count == 0)
			{
				list.Add(mMessage.Key);
			}
		}
		foreach (int item in list)
		{
			UnRegister(item);
		}
	}

	private static TCallback GetHandlers<TCallback>(int key) where TCallback : Delegate
	{
		if (!SingletonT<MsgCenter>.Instance.mMessages.TryGetValue(key, out var value))
		{
			return null;
		}
		if (value.Count == 0)
		{
			UnRegister(key);
			return null;
		}
		Delegate handlers = value.Handlers;
		if (handlers is TCallback result)
		{
			return result;
		}
		Debug.LogError($"消息 {key} 的广播类型不匹配：监听为 {handlers.GetType()}，广播为 {typeof(TCallback)}。");
		return null;
	}

	private static void LogSubscriberException(int key, Exception exception)
	{
		Debug.LogError("cs消息广播" + key + "接收方函数有报错=" + exception);
	}

	public static void Broadcast(int key)
	{
		GetHandlers<Action>(key)?.Invoke();
	}

	public static void Broadcast(MsgID msgID)
	{
		Broadcast((int)msgID);
	}

	public static void Broadcast<T0>(int key, T0 argument0)
	{
		GetHandlers<Action<T0>>(key)?.Invoke(argument0);
	}

	public static void Broadcast<T0>(MsgID msgID, T0 argument0)
	{
		Broadcast((int)msgID, argument0);
	}

	public static void Broadcast<T0, T1>(int key, T0 argument0, T1 argument1)
	{
		GetHandlers<Action<T0, T1>>(key)?.Invoke(argument0, argument1);
	}

	public static void Broadcast<T0, T1>(MsgID msgID, T0 argument0, T1 argument1)
	{
		Broadcast((int)msgID, argument0, argument1);
	}

	public static void Broadcast<T0, T1, T2>(int key, T0 argument0, T1 argument1, T2 argument2)
	{
		GetHandlers<Action<T0, T1, T2>>(key)?.Invoke(argument0, argument1, argument2);
	}

	public static void Broadcast<T0, T1, T2>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2)
	{
		Broadcast((int)msgID, argument0, argument1, argument2);
	}

	public static void Broadcast<T0, T1, T2, T3>(int key, T0 argument0, T1 argument1, T2 argument2, T3 argument3)
	{
		GetHandlers<Action<T0, T1, T2, T3>>(key)?.Invoke(argument0, argument1, argument2, argument3);
	}

	public static void Broadcast<T0, T1, T2, T3>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2, T3 argument3)
	{
		Broadcast((int)msgID, argument0, argument1, argument2, argument3);
	}

	public static void Broadcast<T0, T1, T2, T3, T4>(int key, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4)
	{
		GetHandlers<Action<T0, T1, T2, T3, T4>>(key)?.Invoke(argument0, argument1, argument2, argument3, argument4);
	}

	public static void Broadcast<T0, T1, T2, T3, T4>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4)
	{
		Broadcast((int)msgID, argument0, argument1, argument2, argument3, argument4);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5>(int key, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5)
	{
		GetHandlers<Action<T0, T1, T2, T3, T4, T5>>(key)?.Invoke(argument0, argument1, argument2, argument3, argument4, argument5);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5)
	{
		Broadcast((int)msgID, argument0, argument1, argument2, argument3, argument4, argument5);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5, T6>(int key, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6)
	{
		GetHandlers<Action<T0, T1, T2, T3, T4, T5, T6>>(key)?.Invoke(argument0, argument1, argument2, argument3, argument4, argument5, argument6);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5, T6>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6)
	{
		Broadcast((int)msgID, argument0, argument1, argument2, argument3, argument4, argument5, argument6);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5, T6, T7>(int key, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6, T7 argument7)
	{
		GetHandlers<Action<T0, T1, T2, T3, T4, T5, T6, T7>>(key)?.Invoke(argument0, argument1, argument2, argument3, argument4, argument5, argument6, argument7);
	}

	public static void Broadcast<T0, T1, T2, T3, T4, T5, T6, T7>(MsgID msgID, T0 argument0, T1 argument1, T2 argument2, T3 argument3, T4 argument4, T5 argument5, T6 argument6, T7 argument7)
	{
		Broadcast((int)msgID, argument0, argument1, argument2, argument3, argument4, argument5, argument6, argument7);
	}
}
