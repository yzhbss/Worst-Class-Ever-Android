using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

public class GameUtility
{
	public static bool IsDrink(int itemID)
	{
		if (itemID != 6013 && itemID != 6101)
		{
			return itemID == 6103;
		}
		return true;
	}

	public static void SetParent(Transform child, Transform parent, bool worldStay = false)
	{
		if (!(child == null))
		{
			child.SetParent(parent, worldStay);
			if (!worldStay)
			{
				ResetTransform(child);
			}
		}
	}

	public static void ResetTransform(Transform trans)
	{
		if (!(trans == null))
		{
			trans.localPosition = Vector3.zero;
			trans.localEulerAngles = Vector3.zero;
			trans.localScale = Vector3.one;
		}
	}

	public static Vector3 GetPointOnCircle(Vector3 center, float radius, float angleDegrees)
	{
		float f = angleDegrees * (MathF.PI / 180f);
		return new Vector3(center.x + radius * Mathf.Cos(f), z: center.z + radius * Mathf.Sin(f), y: center.y);
	}

	public static string GetCustomJoinCode()
	{
		return GameRoot.Inst.NetworkType switch
		{
			ENetworkType.Local => "LC_" + GetLocalIPv4(), 
			ENetworkType.UOS => GetUOSJoinCode(), 
			ENetworkType.Steam => MonoSingletonT<SteamLobbyManager>.Instance.GetShareCode(), 
			ENetworkType.Edgegap => EdgegapRoomInvite.IsValidShareCode(MonoSingletonT<NetManager>.Instance.EdgegapJoinCode) ? MonoSingletonT<NetManager>.Instance.EdgegapJoinCode : string.Empty, 
			_ => string.Empty, 
		};
	}

	private static string GetUOSJoinCode()
	{
		NetManager instance = MonoSingletonT<NetManager>.Instance;
		return UOSRoomInvite.GetShareCode(instance.UOSRoomCode, instance.IsPrivateRoom, instance.UOSJoinCode);
	}

	public static bool IsSixCharacterRoomCode(string code)
	{
		if (code == null || code.Length != 6)
		{
			return false;
		}
		foreach (char c in code)
		{
			if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9'))
			{
				return false;
			}
		}
		return true;
	}

	public static string GetLocalIPv4()
	{
		// Android 上 Dns.GetHostEntry(Dns.GetHostName()) 经常只返回 127.0.0.1，导致局域网联机码不可用。
		// 优先用 UDP 路由探测拿 Wi-Fi 局域网地址，其次枚举网卡地址。
		try
		{
			using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
			{
				socket.Connect("8.8.8.8", 65530);
				if (socket.LocalEndPoint is IPEndPoint local && local.Address != null && !IPAddress.IsLoopback(local.Address))
				{
					return local.Address.ToString();
				}
			}
		}
		catch
		{
		}
		try
		{
			NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
			for (int i = 0; i < nics.Length; i++)
			{
				NetworkInterface nic = nics[i];
				if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
				{
					continue;
				}
				UnicastIPAddressInformationCollection addrs = nic.GetIPProperties().UnicastAddresses;
				foreach (UnicastIPAddressInformation ua in addrs)
				{
					if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
					{
						return ua.Address.ToString();
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			IPAddress[] addressList = Dns.GetHostEntry(Dns.GetHostName()).AddressList;
			foreach (IPAddress iPAddress in addressList)
			{
				if (iPAddress.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(iPAddress))
				{
					return iPAddress.ToString();
				}
			}
		}
		catch
		{
		}
		return "127.0.0.1";
	}

	public static ENetworkType GetNetworkTypeByCode(string code, out string joinCode)
	{
		joinCode = string.Empty;
		if (string.IsNullOrEmpty(code))
		{
			joinCode = code;
			return ENetworkType.None;
		}
		code = code.Trim();
		if (EdgegapRoomInvite.TryNormalizeShareCode(code, out var shareCode))
		{
			joinCode = shareCode;
			return ENetworkType.Edgegap;
		}
		if (code.StartsWith("EG_", StringComparison.OrdinalIgnoreCase))
		{
			return ENetworkType.None;
		}
		if (UOSRoomInvite.TryParseShareCode(code, out var _, out var joinCode2))
		{
			joinCode = code;
			return ENetworkType.UOS;
		}
		if (code.StartsWith("ST_", StringComparison.OrdinalIgnoreCase))
		{
			if (!SteamRoomInvite.TryParse(code, out var _, out joinCode2))
			{
				return ENetworkType.None;
			}
			joinCode = code.Substring("ST_".Length);
			return ENetworkType.Steam;
		}
		if (code.Contains("LC_"))
		{
			joinCode = code.Split("LC_")[1];
			return ENetworkType.Local;
		}
		return ENetworkType.None;
	}

	public static bool CheckDownPosItem(Transform transform, float checkDistance, LayerMask layer, float offSetDis, out RaycastHit hit)
	{
		if (transform == null)
		{
			hit = default;
			return false;
		}
		Debug.DrawRay(transform.position + new Vector3(0f, offSetDis, 0f), Vector3.down * (checkDistance + offSetDis), Color.red);
		return Physics.Raycast(transform.position + new Vector3(0f, offSetDis, 0f), Vector3.down, out hit, checkDistance + offSetDis, layer);
	}

	public static void ChangeEffectStateByLoop(bool state, GameObject effectParent)
	{
		if (!effectParent)
		{
			return;
		}
		ParticleSystem[] componentsInChildren = effectParent.GetComponentsInChildren<ParticleSystem>();
		if (componentsInChildren.IsNullOrEmpty())
		{
			return;
		}
		if (state)
		{
			ParticleSystem[] array = componentsInChildren;
			foreach (ParticleSystem obj in array)
			{
				ParticleSystem.MainModule main = obj.main;
				main.loop = true;
				obj.Play();
			}
		}
		else
		{
			ParticleSystem[] array = componentsInChildren;
			for (int i = 0; i < array.Length; i++)
			{
				ParticleSystem.MainModule main2 = array[i].main;
				main2.loop = false;
			}
		}
	}

	public static Vector3 CalStretchyArmForce(float force, Vector3 dir, Vector3 rigidbodyVec)
	{
		Vector3 normalized = dir.normalized;
		float num = Vector3.Dot(rigidbodyVec, normalized);
		force -= num * 20f;
		force = Mathf.Min(force, 300f);
		return normalized * Mathf.Max(0f, force);
	}

	public static void SetLayerRecursively(GameObject obj, int layer)
	{
		if (obj == null)
		{
			return;
		}
		obj.layer = layer;
		foreach (Transform item in obj.transform)
		{
			SetLayerRecursively(item.gameObject, layer);
		}
	}

	public static bool IsInForwardArea(Vector3 hitPoint, Vector3 center, Vector3 moveDir, float radius)
	{
		Vector3 rhs = Vector3.ProjectOnPlane(moveDir, Vector3.up);
		if (rhs.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		rhs.Normalize();
		Vector3 lhs = Vector3.ProjectOnPlane(hitPoint - center, Vector3.up);
		if (lhs.sqrMagnitude > radius * radius)
		{
			return false;
		}
		return Vector3.Dot(lhs, rhs) >= 0f;
	}

	public static string ConvertSecondToStr_ms(int timeCount)
	{
		int num = timeCount / 60;
		int num2 = timeCount % 60;
		return $"{num:D2}:{num2:D2}";
	}

	public static string ConvertSecondToStr_hms(int timeCount)
	{
		int num = timeCount / 3600;
		int num2 = timeCount / 60;
		int num3 = timeCount % 60;
		return $"{num:D2}: {num2:D2}: {num3:D2}";
	}

	public static string ConvertTimeStampToStr_Format(long ts, string format)
	{
		return DateTimeOffset.FromUnixTimeMilliseconds(ts).ToLocalTime().ToString(format);
	}

	public static bool TryGetOtherSide(RaycastHit hit1, float surfaceOffset, out Vector3 pos2, out Vector3 normal2)
	{
		pos2 = default;
		normal2 = default;
		Vector3 normalized = hit1.normal.normalized;
		float num = hit1.collider.bounds.size.magnitude + 0.1f;
		Vector3 origin = hit1.point - normalized * num;
		Ray ray = new Ray(origin, normalized);
		if (!hit1.collider.Raycast(ray, out var hitInfo, num * 2f))
		{
			return false;
		}
		pos2 = hitInfo.point + hitInfo.normal * surfaceOffset;
		normal2 = hitInfo.normal;
		return true;
	}

	public static async void ShowCommonConfirmPop(string content, string confirm, string cancel, Action confirmAction, Action cancelAction)
	{
		UICommonPopupView uICommonPopupView = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup)) as UICommonPopupView;
		if (uICommonPopupView != null)
		{
			uICommonPopupView.SetInfo(content, confirm, cancel, confirmAction, cancelAction);
		}
	}

	public static bool IsPointInView(Camera cam, Vector3 worldPos, float viewportScale = 1f)
	{
		Vector3 vector = cam.WorldToViewportPoint(worldPos);
		float num = (viewportScale - 1f) * 0.5f;
		if (vector.z > 0f && vector.x >= 0f - num && vector.x <= 1f + num && vector.y >= 0f - num)
		{
			return vector.y <= 1f + num;
		}
		return false;
	}

	public static float GetStudentEatingDuration(float baseDuration)
	{
		if (baseDuration <= 0f)
		{
			return baseDuration;
		}
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.DebugFastEating)
		{
			return 0.1f;
		}
		float currentFloatValue = SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.StudentCSWSD);
		if (currentFloatValue <= 0f || float.IsNaN(currentFloatValue) || float.IsInfinity(currentFloatValue))
		{
			return baseDuration;
		}
		return baseDuration * currentFloatValue;
	}

	public static float CalculateScore(float baseScore)
	{
		int num = MonoSingletonT<UnitManager>.Instance.playerList.Count((Unit unit) => unit.IsStudent);
		int num2 = MonoSingletonT<UnitManager>.Instance.playerList.Count((Unit unit) => unit.IsStudent && unit.CurState() != 102 && unit.CurState() != 103);
		double val = Math.Pow((float)num / (float)num2, ConfigManager.LevelSceneSetting.scoreFormulaK);
		float num3 = (float)Math.Min(ConfigManager.LevelSceneSetting.scoreFormulaMmax, val);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("计算倍率：" + num3);
		}
		return num3 * baseScore;
	}
}
