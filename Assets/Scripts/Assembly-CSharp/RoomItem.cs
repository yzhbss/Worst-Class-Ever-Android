using Unity.Sync.Relay.Lobby;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RoomItem : MonoBehaviour, IPointerDownHandler, IEventSystemHandler
{
	[SerializeField]
	private Text mNameTxt;

	[SerializeField]
	private Text mStateTxt;

	[SerializeField]
	private Text mAreaTxt;

	[SerializeField]
	private Text mPingTxt;

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			RoomListNavigation componentInParent = GetComponentInParent<RoomListNavigation>();
			if (componentInParent != null)
			{
				EventSystem.current.SetSelectedGameObject(componentInParent.gameObject, eventData);
			}
		}
	}

	public void SetData(LobbyRoom roomItemData)
	{
		mNameTxt.SetText(UOSRoomUtility.GetDisplayName(roomItemData));
		mStateTxt.SetText((roomItemData.Status == LobbyRoomStatus.Running) ? SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_InGame") : $"{UOSRoomUtility.GetOccupiedSeats(roomItemData)}/{UOSRoomUtility.GetPlayerLimit(roomItemData)}");
		NetManager netManager = (MonoSingletonT<NetManager>.IsSingletonActive() ? MonoSingletonT<NetManager>.Instance : null);
		switch (UOSRoomUtility.GetNetworkType(roomItemData))
		{
		case ENetworkType.Local:
			mAreaTxt.SetText("局域网");
			mPingTxt.SetText("LAN");
			break;
		case ENetworkType.Edgegap:
		{
			mAreaTxt.SetText((netManager != null) ? netManager.GetEdgegapRoomRegionDisplayName(roomItemData) : "--");
			int num = ((netManager != null) ? netManager.GetEdgegapRoomLatencyMs(roomItemData) : (-1));
			mPingTxt.SetText((num >= 0) ? $"{num} ms" : "--");
			break;
		}
		case ENetworkType.Steam:
			mAreaTxt.SetText(UOSRoomUtility.GetSteamCountryDisplayName(roomItemData));
			mPingTxt.SetText(LobbyRoomLatencyUtility.GetSteamPingText(roomItemData));
			break;
		default:
		{
			string regionId = UOSRoomUtility.GetRegionId(roomItemData);
			mAreaTxt.SetText((netManager != null) ? netManager.GetRegionDisplayName(regionId) : "--");
			mPingTxt.SetText((netManager != null) ? netManager.GetRegionLatencyText(regionId) : "--");
			break;
		}
		}
	}
}
