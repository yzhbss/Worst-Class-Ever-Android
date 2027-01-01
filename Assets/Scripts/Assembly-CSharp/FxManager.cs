using System.Collections.Generic;
using Mirror;
using UnityEngine;
using cfg;

public class FxManager : SingletonT<FxManager>
{
	public delegate void OnFxCreated(FxInstance fx);

	private uint m_InstanceFxCount;

	public List<FxInstance> spawnedFxList;

	protected override void OnInit()
	{
		spawnedFxList = new List<FxInstance>();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
	}

	public void SpawnFx(int cfgID, Vector3 pos, ulong owerUID = 0uL, OnFxCreated callback = null)
	{
		SpawnFx(cfgID, pos, Vector3.zero, owerUID, null, callback);
	}

	public void SpawnFx(int cfgID, Vector3 pos, Vector3 rotation, ulong owerUID = 0uL, Transform parent = null, OnFxCreated callback = null)
	{
		if (cfgID == 0)
		{
			return;
		}
		Fx fx = Tables.TbFx.Get(cfgID);
		if (fx == null)
		{
			DebugUtil.LogE("FX cfg is null :" + cfgID);
			return;
		}
		ObjectManager.Get(cfgID, fx.AssetPath, parent, (bool success, MonoObject obj) =>
		{
			if (!success)
			{
				DebugUtil.LogE("SpawnFx cfgID fail:" + cfgID);
			}
			else
			{
				FxInstance fxInstance = obj as FxInstance;
				if (fxInstance == null)
				{
					DebugUtil.LogE("FX IS NULL:" + cfgID);
				}
				else
				{
					fxInstance.OwerUID = owerUID;
					m_InstanceFxCount++;
					if (!fxInstance.m_Inited)
					{
						fxInstance.Prepare(m_InstanceFxCount, cfgID);
					}
					spawnedFxList.Add(fxInstance);
					if (fxInstance != null && fxInstance.m_Inited)
					{
						if (fxInstance.transform.localEulerAngles != Vector3.zero)
						{
							rotation = fxInstance.transform.localEulerAngles;
						}
						fxInstance.SetAwake(pos, rotation);
					}
					if (callback != null)
					{
						callback(fxInstance);
					}
				}
			}
		});
	}

	public void PrepareFx(int cfgID, OnFxCreated callback = null)
	{
		Fx fx = Tables.TbFx.Get(cfgID);
		if (fx == null)
		{
			return;
		}
		ObjectManager.Get(cfgID, fx.AssetPath, GameRoot.Inst.ObjPoolRoot, null, (bool success, MonoObject obj) =>
		{
			if (success && !(obj == null))
			{
				obj.Back();
				if (obj is FxInstance fx2)
				{
					callback?.Invoke(fx2);
				}
			}
		});
	}

	public void RecycleFx(FxInstance fx)
	{
		if (!(fx == null))
		{
			RecycleFx(fx.m_uID);
		}
	}

	public void UnregisterFx(FxInstance fx)
	{
		spawnedFxList.Remove(fx);
	}

	public void RecycleFx(ulong uid)
	{
		FxInstance fxInstance = spawnedFxList.Find((FxInstance sf) => sf.m_uID == uid);
		if (fxInstance != null)
		{
			spawnedFxList.Remove(fxInstance);
			fxInstance.Back();
		}
	}

	public void RecycleFx(int cfgID, ulong oweUID)
	{
		FxInstance fxInstance = spawnedFxList.Find((FxInstance sf) => sf.m_ID == cfgID && sf.OwerUID == oweUID);
		if (fxInstance != null)
		{
			spawnedFxList.Remove(fxInstance);
			fxInstance.Back();
		}
	}

	public void RecycleAll(int? cfgID = null)
	{
		int count = spawnedFxList.Count;
		if (count == 0)
		{
			return;
		}
		for (int num = count - 1; num >= 0; num--)
		{
			FxInstance fxInstance = spawnedFxList[num];
			if (!cfgID.HasValue || (fxInstance != null && fxInstance.m_ID == cfgID.Value))
			{
				RecycleFx(fxInstance);
			}
		}
	}

	public void SpawnFxSync(int cfgID, Vector3 pos, Vector3 rotation, ulong ownerPlayerUID, OnFxCreated callback = null)
	{
		SpawnFxSyncRequest_C2S spawnFxSyncRequest_C2S = new SpawnFxSyncRequest_C2S
		{
			EffectId = cfgID,
			BornPosition = pos,
			BornRotation = rotation,
			CreaterUID = ownerPlayerUID,
			Power = 1f
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSpawnFxSyncRequest(connectByPlayerUID, spawnFxSyncRequest_C2S);
		}
		else
		{
			SpawnFx(cfgID, pos, rotation, ownerPlayerUID, null, callback);
			MonoSingletonT<RoomManager>.Instance.SendToServer(spawnFxSyncRequest_C2S);
		}
	}

	public void RecycleFxSync(int cfgID, ulong owerUID)
	{
		RecycleFxSyncRequest_C2S recycleFxSyncRequest_C2S = new RecycleFxSyncRequest_C2S
		{
			CfgID = cfgID,
			OwerUID = owerUID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnRecycleFxSyncRequest(connectByPlayerUID, recycleFxSyncRequest_C2S);
		}
		else
		{
			RecycleFx(cfgID, owerUID);
			MonoSingletonT<RoomManager>.Instance.SendToServer(recycleFxSyncRequest_C2S);
		}
	}

	public void SpawnFxInComponentSync(int effectID, ulong ownerUID, float power, Vector3 offset, EUnitPartType eUnitPartType = EUnitPartType.None)
	{
		SpawnFxEffectRequest_C2S spawnFxEffectRequest_C2S = new SpawnFxEffectRequest_C2S
		{
			EffectId = effectID,
			FromUID = ownerUID,
			Power = power,
			Offset = offset,
			PartType = eUnitPartType
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSpawnFxEffectRequest(connectByPlayerUID, spawnFxEffectRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(spawnFxEffectRequest_C2S);
		}
	}

	public void RemoveFxInComponentSync(int effectID, ulong ownerUID)
	{
		RecycleFxEffectRequest_C2S recycleFxEffectRequest_C2S = new RecycleFxEffectRequest_C2S
		{
			EffectId = effectID,
			FromUID = ownerUID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnRecycleFxEffectRequest(connectByPlayerUID, recycleFxEffectRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(recycleFxEffectRequest_C2S);
		}
	}
}
