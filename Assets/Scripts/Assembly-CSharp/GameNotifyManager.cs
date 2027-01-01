using System.Collections.Generic;
using UnityEngine;

public class GameNotifyManager : MonoSingletonT<GameNotifyManager>
{
	private sealed class PersistentTip
	{
		public string id;

		public string text;

		public bool active;
	}

	private sealed class LocalizedNotice
	{
		public string key;

		public object[] args;

		public ulong playerUID;

		public int floor;

		public EClassroomState state;
	}

	public const string EnergyRecoveryTip = "EnergyRecovery";

	public const string MechanismAvailableTip = "MechanismAvailable";

	private readonly List<PersistentTip> persistentTips = new List<PersistentTip>();

	private Dictionary<EGameNotifyType, Queue<GameNotifyInfo>> _notifyQueueDict = new Dictionary<EGameNotifyType, Queue<GameNotifyInfo>>();

	private Dictionary<EGameNotifyType, GameNotifyInfo> _currentNotifyInfoDict = new Dictionary<EGameNotifyType, GameNotifyInfo>();

	private List<GameNotifyInfo> _itemGetList = new List<GameNotifyInfo>();

	private List<GameNotifyInfo> _expGetList = new List<GameNotifyInfo>();

	private string lastRejectedKey;

	private float lastRejectedAt = -999f;

	private float commonBusyUntil;

	private readonly Queue<LocalizedNotice> localizedNotices = new Queue<LocalizedNotice>();

	public string CurrentPersistentTip => GetPersistentTip(null);

	public string GetPersistentTip(string id)
	{
		for (int num = persistentTips.Count - 1; num >= 0; num--)
		{
			PersistentTip persistentTip = persistentTips[num];
			if (persistentTip.active && (id == null || persistentTip.id == id))
			{
				return persistentTip.text;
			}
		}
		return string.Empty;
	}

	public bool IsPersistentTipActive(string id)
	{
		return persistentTips.Exists((PersistentTip tip) => tip.id == id && tip.active);
	}

	public void ShowPersistentTip(string id, string text)
	{
		PersistentTip persistentTip = persistentTips.Find((PersistentTip item) => item.id == id);
		if (persistentTip != null && persistentTip.active)
		{
			persistentTip.text = text;
			return;
		}
		if (persistentTip == null)
		{
			persistentTip = new PersistentTip
			{
				id = id
			};
		}
		else
		{
			persistentTips.Remove(persistentTip);
		}
		persistentTip.text = text;
		persistentTip.active = true;
		persistentTips.Add(persistentTip);
	}

	public void HidePersistentTip(string id)
	{
		PersistentTip persistentTip = persistentTips.Find((PersistentTip item) => item.id == id);
		if (persistentTip != null)
		{
			persistentTip.active = false;
		}
	}

	public void ClearPersistentTips()
	{
		persistentTips.Clear();
	}

	public void ShowRejected(string key)
	{
		if (!string.IsNullOrEmpty(key) && (!(lastRejectedKey == key) || !(Time.unscaledTime - lastRejectedAt < 0.75f)))
		{
			lastRejectedKey = key;
			lastRejectedAt = Time.unscaledTime;
			LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
			string text = ((!(key == "Backpack_Full")) ? instance.GetText(key) : (instance.GetCurrentLanguage() switch
			{
				ELanguage.zh => "背包已满", 
				ELanguage.zht => "背包已滿", 
				_ => "Backpack is full", 
			}));
			string notifyInfo = text;
			ShowCommonNotify(notifyInfo, null, 2f);
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_MPNotEnough_sfx);
		}
	}

	public void RejectForPlayer(Unit player, string key)
	{
		if (player != null && player.isPlayer && NetRuntime.IsServer)
		{
			if (player.isLocalPlayer)
			{
				ShowRejected(key);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToClientByUID(player.UID, new InteractionRejected_S2C
			{
				key = key
			});
		}
	}

	public void QueueLocalizedNotice(string key, params object[] args)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer != null)
		{
			localizedNotices.Enqueue(new LocalizedNotice
			{
				key = key,
				args = args,
				playerUID = localPlayer.UID,
				floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor,
				state = MonoSingletonT<ClassroomManager>.Instance.curState
			});
			PumpLocalizedNotices();
		}
	}

	private void PumpLocalizedNotices()
	{
		if (Time.unscaledTime < commonBusyUntil)
		{
			return;
		}
		while (localizedNotices.Count > 0)
		{
			LocalizedNotice localizedNotice = localizedNotices.Peek();
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer == null || localPlayer.UID != localizedNotice.playerUID || MonoSingletonT<ClassroomManager>.Instance.currentFloor != localizedNotice.floor || MonoSingletonT<ClassroomManager>.Instance.curState != localizedNotice.state)
			{
				localizedNotices.Dequeue();
				continue;
			}
			if (!(GameRoot.Inst != null) || !GameRoot.Inst.IsLoadingUIVisible)
			{
				localizedNotices.Dequeue();
				string text = SingletonT<LocalizationMgr>.Instance.GetText(localizedNotice.key);
				if (localizedNotice.args != null && localizedNotice.args.Length != 0)
				{
					text = string.Format(text, localizedNotice.args);
				}
				ShowCommonNotify(text, null, 2.5f);
			}
			break;
		}
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		PumpLocalizedNotices();
	}

	protected override void OnInit()
	{
		base.OnInit();
	}

	public void ShowCommonNotify(string notifyInfo, Sprite icon, float duration)
	{
		commonBusyUntil = Time.unscaledTime + duration;
		MsgCenter.Broadcast(420, notifyInfo, icon, duration);
	}
}
