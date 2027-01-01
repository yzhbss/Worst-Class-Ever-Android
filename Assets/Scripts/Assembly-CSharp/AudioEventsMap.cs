using System.Collections.Generic;
using System.Collections.ObjectModel;
using FMOD;

public static class AudioEventsMap
{
	public sealed class EventResource
	{
		public string Path { get; }

		public GUID Guid { get; }

		public EventResource(string path, string guid)
		{
			Path = path;
			Guid = GUID.Parse(guid);
		}
	}

	private static readonly Dictionary<AudioEvents, EventResource> resources = new Dictionary<AudioEvents, EventResource>
	{
		{
			AudioEvents.abient_busOutside,
			new EventResource("event:/abient/busOutside", "6994a6cb-6424-4dde-bca4-9b4934dd36d5")
		},
		{
			AudioEvents.abient_school,
			new EventResource("event:/abient/school", "32c2b217-b30b-41d5-983b-105bb6fad2fe")
		},
		{
			AudioEvents.bgm_520,
			new EventResource("event:/bgm/520", "f202131e-bf2f-47e5-82aa-02a4744a2003")
		},
		{
			AudioEvents.bgm_CampusSpeaker,
			new EventResource("event:/bgm/CampusSpeaker", "37408026-b00d-4f10-9bad-9dd1a2036ca2")
		},
		{
			AudioEvents.bgm_CampusSpeaker2,
			new EventResource("event:/bgm/CampusSpeaker2", "3e2bb6fa-983f-4ddd-992c-736d709bdad5")
		},
		{
			AudioEvents.bgm_FriendsWine,
			new EventResource("event:/bgm/FriendsWine", "ecb30c7d-154c-48fb-b0f3-dc1496837e9d")
		},
		{
			AudioEvents.bgm_Guanbocao,
			new EventResource("event:/bgm/Guanbocao", "6bf4c1f2-66fe-48a0-a45f-20834665eca4")
		},
		{
			AudioEvents.bgm_Guanbocaogezi,
			new EventResource("event:/bgm/Guanbocaogezi", "d859a05d-cfe9-4561-99dd-849b0a376c2d")
		},
		{
			AudioEvents.bgm_Guanbocaohajimi,
			new EventResource("event:/bgm/Guanbocaohajimi", "ed1c7f57-d83d-4ce9-ba7b-8ca5bfd5d94e")
		},
		{
			AudioEvents.bgm_Guanbocaostart,
			new EventResource("event:/bgm/Guanbocaostart", "1ca31aa5-6e81-4aae-bbb5-e233b0f22879")
		},
		{
			AudioEvents.bgm_Hajimi1,
			new EventResource("event:/bgm/Hajimi1", "fbb7b348-de15-403a-baed-270a856fce5f")
		},
		{
			AudioEvents.bgm_Hajimi2,
			new EventResource("event:/bgm/Hajimi2", "641ad64a-8295-4831-80f3-7fb3d7ba6f78")
		},
		{
			AudioEvents.bgm_RunBell,
			new EventResource("event:/bgm/RunBell", "f3b576a5-9a97-4c4c-ab90-b9ffdc34bb3a")
		},
		{
			AudioEvents.bgm_YuAi,
			new EventResource("event:/bgm/YuAi", "100f00d2-e5b3-4ae0-989d-b3ffb9750edf")
		},
		{
			AudioEvents.bgm_YuAids,
			new EventResource("event:/bgm/YuAids", "54cdd963-193c-484f-885b-6777620c0dbf")
		},
		{
			AudioEvents.bgm_bgm,
			new EventResource("event:/bgm/bgm", "c0a5b347-2313-4785-a9aa-000a492fea3a")
		},
		{
			AudioEvents.bgm_child,
			new EventResource("event:/bgm/child", "3d902ad0-0af5-4ff8-8fd7-a504dfaf42e5")
		},
		{
			AudioEvents.bgm_into12,
			new EventResource("event:/bgm/into12", "a4a0682c-3d95-4e50-86d0-349ce0ffb453")
		},
		{
			AudioEvents.bgm_menghe,
			new EventResource("event:/bgm/menghe", "b4c771fb-763c-49fc-bb2e-88ac0774ff04")
		},
		{
			AudioEvents.sfx_BananaSlipp_sfx,
			new EventResource("event:/sfx/BananaSlipp_sfx", "1ed8dad5-ab01-468b-8f61-82439497e93f")
		},
		{
			AudioEvents.sfx_BlackboardWrite_sfx,
			new EventResource("event:/sfx/BlackboardWrite_sfx", "777787ef-d97f-4713-9b4b-6e07fe253d2e")
		},
		{
			AudioEvents.sfx_BookPickup_sfx,
			new EventResource("event:/sfx/BookPickup_sfx", "47f6ffff-4534-42ca-a056-05f87038cd5f")
		},
		{
			AudioEvents.sfx_BusMove_sfx,
			new EventResource("event:/sfx/new2/BusMove_sfx", "502fe3ac-d22b-467a-925d-20b291f39b0e")
		},
		{
			AudioEvents.sfx_CatchPlayer_sfx,
			new EventResource("event:/sfx/CatchPlayer_sfx", "5f1b06ed-3d4d-44d6-a748-e0e17a124ba7")
		},
		{
			AudioEvents.sfx_ChagangAmbience_sfx,
			new EventResource("event:/sfx/chagang/ChagangAmbience_sfx", "104f860f-e15b-4182-b659-8f4da8bd7499")
		},
		{
			AudioEvents.sfx_ChagangBackpackDrop_sfx,
			new EventResource("event:/sfx/chagang/ChagangBackpackDrop_sfx", "a9ef8318-7091-46da-ac35-5508ebaa84ab")
		},
		{
			AudioEvents.sfx_ChagangBackpackPickup_sfx,
			new EventResource("event:/sfx/chagang/ChagangBackpackPickup_sfx", "c033448c-3efa-4956-970c-01af12f152ca")
		},
		{
			AudioEvents.sfx_ChagangCarBrake_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarBrake_sfx", "61283859-63b2-4840-a3bb-27634ea76363")
		},
		{
			AudioEvents.sfx_ChagangCarEngine_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarEngine_sfx", "e4228c47-9289-4b9d-b790-b0ed2f4f7bbf")
		},
		{
			AudioEvents.sfx_ChagangCarHit_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarHit_sfx", "20c98462-1ce2-46c6-a018-007634635f30")
		},
		{
			AudioEvents.sfx_ChagangCarHornLong1_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarHornLong1_sfx", "94897ab4-a149-4732-97ba-542a5e6e43d5")
		},
		{
			AudioEvents.sfx_ChagangCarHornShort1_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarHornShort1_sfx", "705dbafc-3d1e-49ae-b0e3-c9d162eb908f")
		},
		{
			AudioEvents.sfx_ChagangCarHornShort2_sfx,
			new EventResource("event:/sfx/chagang/ChagangCarHornShort2_sfx", "d8dd0654-ad13-4b93-a863-12301fb5e0da")
		},
		{
			AudioEvents.sfx_ChagangContrabandNotice_sfx,
			new EventResource("event:/sfx/chagang/ChagangContrabandNotice_sfx", "c0f95678-ae96-45b7-9b0e-d96849efa7d9")
		},
		{
			AudioEvents.sfx_ChagangCrosswalk_sfx,
			new EventResource("event:/sfx/chagang/ChagangCrosswalk_sfx", "f1b5143e-1faf-4414-90a6-99de161b7199")
		},
		{
			AudioEvents.sfx_ChagangDeliveryConfirm_sfx,
			new EventResource("event:/sfx/chagang/ChagangDeliveryConfirm_sfx", "a6501360-a3b8-4d59-97c6-eb820845df38")
		},
		{
			AudioEvents.sfx_ChagangDeliveryIris_sfx,
			new EventResource("event:/sfx/chagang/ChagangDeliveryIris_sfx", "688e9926-91ef-4cb5-94d5-0adccef45204")
		},
		{
			AudioEvents.sfx_ChagangDeliveryTyping_sfx,
			new EventResource("event:/sfx/chagang/ChagangDeliveryTyping_sfx", "1fe4e1b0-1efc-4837-bd63-6e19a0666d10")
		},
		{
			AudioEvents.sfx_ChagangGateMove_sfx,
			new EventResource("event:/sfx/chagang/ChagangGateMove_sfx", "227997e6-29d2-4c04-a679-376cee3159ec")
		},
		{
			AudioEvents.sfx_ChalkHit_sfx,
			new EventResource("event:/sfx/ChalkHit_sfx", "dd281ff8-5fe9-450f-943b-65f69a126d77")
		},
		{
			AudioEvents.sfx_ChalkThrow_sfx,
			new EventResource("event:/sfx/ChalkThrow_sfx", "3e0adb31-f703-4cff-ac20-be57f527e986")
		},
		{
			AudioEvents.sfx_ClassBellFake_sfx,
			new EventResource("event:/sfx/ClassBellFake_sfx", "e31ae064-f712-4e50-81e0-986c486ef015")
		},
		{
			AudioEvents.sfx_ClassBell_sfx,
			new EventResource("event:/sfx/ClassBell_sfx", "08e028bc-a345-4862-9136-70e5c3c1e5f1")
		},
		{
			AudioEvents.sfx_DoorClose_sfx,
			new EventResource("event:/sfx/DoorClose_sfx", "c96f9726-b923-4915-88b1-114f07ad058e")
		},
		{
			AudioEvents.sfx_DoorOpen_sfx,
			new EventResource("event:/sfx/DoorOpen_sfx", "3e371937-600c-4bbb-8a0f-f62105688e15")
		},
		{
			AudioEvents.sfx_DoubaoSwordHit_sfx,
			new EventResource("event:/sfx/new2/DoubaoSwordHit_sfx", "01dcd40a-4460-419e-b938-28c3eb818eaa")
		},
		{
			AudioEvents.sfx_DoubaoSwordSwing_sfx,
			new EventResource("event:/sfx/new2/DoubaoSwordSwing_sfx", "74a117cb-049b-4d13-9048-29333baca635")
		},
		{
			AudioEvents.sfx_DroneDestroy_sfx,
			new EventResource("event:/sfx/new2/DroneDestroy_sfx", "4c924a01-1f01-4ea7-818d-afe012a9add1")
		},
		{
			AudioEvents.sfx_DroneFlyLoop_sfx,
			new EventResource("event:/sfx/new2/DroneFlyLoop_sfx", "fca96e28-8f85-4cc9-b363-7a24cadfeff2")
		},
		{
			AudioEvents.sfx_DroneStart_sfx,
			new EventResource("event:/sfx/new2/DroneStart_sfx", "ec1b76b0-17a6-4e97-aca9-e1789e659614")
		},
		{
			AudioEvents.sfx_EraserHitWall_sfx,
			new EventResource("event:/sfx/new2/EraserHitWall_sfx", "b74103ef-54a7-4045-a699-40e6849780a0")
		},
		{
			AudioEvents.sfx_EraserHit_sfx,
			new EventResource("event:/sfx/new2/EraserHit_sfx", "e162045a-81e2-47d6-8ad6-eeda05f5c613")
		},
		{
			AudioEvents.sfx_Failure_sfx,
			new EventResource("event:/sfx/Failure_sfx", "8e0930d9-8a2d-453d-b039-0703ee9f549a")
		},
		{
			AudioEvents.sfx_FlashHear_sfx,
			new EventResource("event:/sfx/FlashHear_sfx", "8c87c779-19c0-493c-a0b3-2d2638e20bb2")
		},
		{
			AudioEvents.sfx_Flash_sfx,
			new EventResource("event:/sfx/Flash_sfx", "fdc6eed3-aa27-45b8-9520-9711d164452b")
		},
		{
			AudioEvents.sfx_FoldPaper_sfx,
			new EventResource("event:/sfx/new/FoldPaper_sfx", "23189a46-c57e-4a3e-b7de-ed8f0ad1fdf0")
		},
		{
			AudioEvents.sfx_GamOver_sfx,
			new EventResource("event:/sfx/GamOver_sfx", "5abef093-d85b-4446-a72c-7a6a0d4e3cce")
		},
		{
			AudioEvents.sfx_GameAddItem_sfx,
			new EventResource("event:/sfx/GameAddItem_sfx", "a6effe7a-7478-45ea-9390-bc159daa2d1a")
		},
		{
			AudioEvents.sfx_GameAddScore_sfx,
			new EventResource("event:/sfx/GameAddScore_sfx", "ccfefb2c-1a45-4db4-a653-60f574370eee")
		},
		{
			AudioEvents.sfx_GrenadeHit_sfx,
			new EventResource("event:/sfx/new2/GrenadeHit_sfx", "5a452e42-082d-4357-be61-b91f95a3d9b4")
		},
		{
			AudioEvents.sfx_HandheldDetectorLoop_sfx,
			new EventResource("event:/sfx/chagang/HandheldDetectorLoop_sfx", "2ecfdfd3-dfaf-45c7-a7c5-6f18aa2c17cf")
		},
		{
			AudioEvents.sfx_InkBottleHit_sfx,
			new EventResource("event:/sfx/new2/InkBottleHit_sfx", "c958c168-ce25-4357-8a14-b6f27390140e")
		},
		{
			AudioEvents.sfx_InvisibilityPotion_sfx,
			new EventResource("event:/sfx/new2/InvisibilityPotion_sfx", "df552542-b404-4060-8e1d-2440c39d850c")
		},
		{
			AudioEvents.sfx_ItemDrop_sfx,
			new EventResource("event:/sfx/ItemDrop_sfx", "7017b08d-0520-40b1-862e-a0659edb0995")
		},
		{
			AudioEvents.sfx_ItemPickup_sfx,
			new EventResource("event:/sfx/ItemPickup_sfx", "fa7d2125-bf40-487a-aee9-f3a43a6d9b39")
		},
		{
			AudioEvents.sfx_MPNotEnough_sfx,
			new EventResource("event:/sfx/MPNotEnough_sfx", "16cec91d-1652-42fd-bf14-56b089e84bb4")
		},
		{
			AudioEvents.sfx_MechanismActive_sfx,
			new EventResource("event:/sfx/MechanismActive_sfx", "a631e748-8362-4f26-90fc-af5505ad07a0")
		},
		{
			AudioEvents.sfx_PhoneBell_sfx,
			new EventResource("event:/sfx/PhoneBell_sfx", "fec887d6-81a2-4ce9-944a-e43100574ece")
		},
		{
			AudioEvents.sfx_PliersGrab_sfx,
			new EventResource("event:/sfx/new2/PliersGrab_sfx", "0684989d-0588-4877-a7bf-0b6f2467d867")
		},
		{
			AudioEvents.sfx_SecurityCameraAlart_sfx,
			new EventResource("event:/sfx/SecurityCameraAlart_sfx", "8d41adfd-b810-4d48-88d8-3890bf72199c")
		},
		{
			AudioEvents.sfx_ShrinkPotion_sfx,
			new EventResource("event:/sfx/new2/ShrinkPotion_sfx", "efee7753-2d7e-4b2f-a07c-06dfec93266d")
		},
		{
			AudioEvents.sfx_SmokeGrenade_sfx,
			new EventResource("event:/sfx/SmokeGrenade_sfx", "f9f349a1-dfab-428a-8c81-7055ef47c091")
		},
		{
			AudioEvents.sfx_SpeedPotion_sfx,
			new EventResource("event:/sfx/new2/SpeedPotion_sfx", "d1f9ae34-df4f-44af-8b3f-1d5d4c6351da")
		},
		{
			AudioEvents.sfx_StudentDrunking_sfx,
			new EventResource("event:/sfx/StudentDrunking_sfx", "e0d5e96e-bac8-4511-a597-b358f3ff9630")
		},
		{
			AudioEvents.sfx_StudentEat_sfx,
			new EventResource("event:/sfx/StudentEat_sfx", "098806c6-b08e-405e-8584-3d5ffcae8ce6")
		},
		{
			AudioEvents.sfx_StudentEating_sfx,
			new EventResource("event:/sfx/StudentEating_sfx", "51c96456-540f-4f65-a3c9-5bcce616f1a6")
		},
		{
			AudioEvents.sfx_StudentPhone_sfx,
			new EventResource("event:/sfx/StudentPhone_sfx", "79f96047-f9d3-4da7-9f8e-3c0e18aeee86")
		},
		{
			AudioEvents.sfx_Success_sfx,
			new EventResource("event:/sfx/Success_sfx", "5358ab1d-6ce8-4a08-a560-329efd717cdf")
		},
		{
			AudioEvents.sfx_TaserFire_sfx,
			new EventResource("event:/sfx/new2/TaserFire_sfx", "0fd48d04-84bd-4502-a2a4-65e07cce2fb2")
		},
		{
			AudioEvents.sfx_TaserHit_sfx,
			new EventResource("event:/sfx/new2/TaserHit_sfx", "c31994a7-4ef5-4117-8c93-f17b0038c8fd")
		},
		{
			AudioEvents.sfx_TestComplete_sfx,
			new EventResource("event:/sfx/new/TestComplete_sfx", "82594e2c-0aa5-4ad9-b1e8-f67bc989bc29")
		},
		{
			AudioEvents.sfx_UIButtonClick_sfx,
			new EventResource("event:/sfx/UIButtonClick_sfx", "b033c5d5-dfca-4f2e-98ff-809e1117e1b7")
		},
		{
			AudioEvents.sfx_UIButtonHover_sfx,
			new EventResource("event:/sfx/UIButtonHover_sfx", "035da16d-66d5-45e1-bcc5-23bce6456049")
		},
		{
			AudioEvents.sfx_UnFoldPaper_sfx,
			new EventResource("event:/sfx/new/UnFoldPaper_sfx", "715a325f-c59d-42dc-bd29-cb49dc79ef68")
		},
		{
			AudioEvents.sfx_WindowsOSOpen_sfx,
			new EventResource("event:/sfx/WindowsOSOpen_sfx", "4fe871d7-b12a-4e38-8dd9-71333e40aa3a")
		},
		{
			AudioEvents.sfx_WriteTest_sfx,
			new EventResource("event:/sfx/new/WriteTest_sfx", "16d49877-08b2-4cf7-b74b-61689d71aa2b")
		},
		{
			AudioEvents.sfx_balloonBlow_sfx,
			new EventResource("event:/sfx/balloonBlow_sfx", "de4439c1-4d7a-43cc-87ad-20818f69a2f9")
		},
		{
			AudioEvents.sfx_balloonLeak_sfx,
			new EventResource("event:/sfx/balloonLeak_sfx", "e2165bb0-2d43-4992-a0f7-38d69e9861ed")
		},
		{
			AudioEvents.sfx_bubbleBlow_sfx,
			new EventResource("event:/sfx/bubbleBlow_sfx", "0c9a6e10-3c9e-4c7c-9c28-2cfbdb60796a")
		},
		{
			AudioEvents.sfx_bubbleExplode_sfx,
			new EventResource("event:/sfx/bubbleExplode_sfx", "448a45f4-a1e0-4b67-bce0-88cdc61f242f")
		},
		{
			AudioEvents.sfx_elevatorArrive_sfx,
			new EventResource("event:/sfx/elevatorArrive_sfx", "3ad4c19a-5111-4275-b4a3-613f07719470")
		},
		{
			AudioEvents.sfx_findinTrash,
			new EventResource("event:/sfx/new3/findinTrash", "e0593b3e-7b55-4648-819e-c692864bdfd7")
		},
		{
			AudioEvents.sfx_flashlightOff_sfx,
			new EventResource("event:/sfx/new/flashlightOff_sfx", "385ea78f-7e77-4828-a36f-d87e8093ffb4")
		},
		{
			AudioEvents.sfx_flashlightOn_sfx,
			new EventResource("event:/sfx/new/flashlightOn_sfx", "fda573e7-394a-4826-a1f1-0c541ef8e4db")
		},
		{
			AudioEvents.sfx_flip_sfx,
			new EventResource("event:/sfx/new3/flip_sfx", "b5de8969-b45b-461d-9c6d-80681706a8c5")
		},
		{
			AudioEvents.sfx_foodIntoHotpot_sfx,
			new EventResource("event:/sfx/new/foodIntoHotpot_sfx", "0ea6c13f-32b6-4408-931d-cbe55f36c707")
		},
		{
			AudioEvents.sfx_guangbocaoFailure_sfx,
			new EventResource("event:/sfx/new3/guangbocaoFailure_sfx", "a7a3b4b1-cb9e-499e-9b63-8a4d91f00758")
		},
		{
			AudioEvents.sfx_guangbocaoPressFailure_sfx,
			new EventResource("event:/sfx/new3/guangbocaoPressFailure_sfx", "ebb5e351-abd5-40ec-80e9-28549dea515b")
		},
		{
			AudioEvents.sfx_guangbocaoPresskey_sfx,
			new EventResource("event:/sfx/new3/guangbocaoPresskey_sfx", "a0fbf817-7fb5-41a0-aaef-e301f556a433")
		},
		{
			AudioEvents.sfx_guangbocaoSwitch_sfx,
			new EventResource("event:/sfx/new3/guangbocaoSwitch_sfx", "68583336-9288-4cbb-abe8-5ca7d7f8e784")
		},
		{
			AudioEvents.sfx_guangbocaoX1_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX1_sfx", "c929ad77-d86b-4c44-845b-200a7c67a818")
		},
		{
			AudioEvents.sfx_guangbocaoX1new_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX1new_sfx", "3ba991ab-c627-4f62-b461-19d3ceb81b17")
		},
		{
			AudioEvents.sfx_guangbocaoX2_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX2_sfx", "057f3d27-d184-4456-9bcf-8c2a3d7ca0c5")
		},
		{
			AudioEvents.sfx_guangbocaoX2new_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX2new_sfx", "451e568a-8002-4e02-b64f-69a97ed30d4a")
		},
		{
			AudioEvents.sfx_guangbocaoX3_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX3_sfx", "ffe64a71-2163-409a-922a-517e0ec9a1f4")
		},
		{
			AudioEvents.sfx_guangbocaoX3new_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX3new_sfx", "7cfbd809-1f78-42c4-9fb7-d1db4ad558b0")
		},
		{
			AudioEvents.sfx_guangbocaoX4_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX4_sfx", "99d047e0-5bb8-4e16-b6ee-c3cd2dc2b4ca")
		},
		{
			AudioEvents.sfx_guangbocaoX4new_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX4new_sfx", "7f02c661-8b13-487b-a318-4549474066bb")
		},
		{
			AudioEvents.sfx_guangbocaoX5_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX5_sfx", "d358beb3-707c-4c67-9f76-d2d26d5c07b3")
		},
		{
			AudioEvents.sfx_guangbocaoX5new_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX5new_sfx", "ada18045-5fbc-46c0-90c2-df638b0a4367")
		},
		{
			AudioEvents.sfx_guangbocaoX6_sfx,
			new EventResource("event:/sfx/new3/guangbocaoX6_sfx", "9b18400f-b9e4-4b82-bfdc-0fc21372104f")
		},
		{
			AudioEvents.sfx_hotPot_sfx,
			new EventResource("event:/sfx/new/hotPot_sfx", "64f958a8-1c90-40c4-b513-c9c95138ce85")
		},
		{
			AudioEvents.sfx_keyUnlockDoor_sfx,
			new EventResource("event:/sfx/new/keyUnlockDoor_sfx", "492f4c21-03dc-45ec-be48-230e912e9b5b")
		},
		{
			AudioEvents.sfx_lightSwitch_sfx,
			new EventResource("event:/sfx/new/lightSwitch_sfx", "aa1e10a6-9c73-4168-9bcf-d738e9494d88")
		},
		{
			AudioEvents.sfx_painGetItem_sfx,
			new EventResource("event:/sfx/new3/painGetItem_sfx", "b36cbe71-523c-4645-8aa3-c7ffb4852e3b")
		},
		{
			AudioEvents.sfx_pain_sfx,
			new EventResource("event:/sfx/new3/pain_sfx", "cf821148-7907-471e-88ba-171606c36b12")
		},
		{
			AudioEvents.sfx_shadowFollowerEvaporate_sfx,
			new EventResource("event:/sfx/houshi/shadowFollowerEvaporate_sfx", "2862d079-bdc0-4584-9f46-6cd85b0b2702")
		},
		{
			AudioEvents.sfx_sweep,
			new EventResource("event:/sfx/new3/sweep", "06173424-985b-4f1b-ab27-731ac5d27d95")
		},
		{
			AudioEvents.sfx_teacherFootStep_sfx,
			new EventResource("event:/sfx/teacherFootStep_sfx", "abf1c646-c286-424c-b874-1ba56fbb3bce")
		},
		{
			AudioEvents.sfx_toiletClogged_sfx,
			new EventResource("event:/sfx/new/toiletClogged_sfx", "250972de-de6f-46c6-8013-8c7b5a39b86a")
		},
		{
			AudioEvents.sfx_toiletFlushing_sfx,
			new EventResource("event:/sfx/new/toiletFlushing_sfx", "c07e94f1-9728-460d-a931-ee429b328376")
		},
		{
			AudioEvents.sfx_toiletUnClogging_sfx,
			new EventResource("event:/sfx/new/toiletUnClogging_sfx", "ad987b51-8597-4182-9b4c-de2a060928b1")
		}
	};

	public static IReadOnlyDictionary<AudioEvents, EventResource> AllEvents { get; } = new ReadOnlyDictionary<AudioEvents, EventResource>(resources);

	public static bool TryGetResource(AudioEvents id, out EventResource resource)
	{
		return resources.TryGetValue(id, out resource);
	}

	public static string GetEventPath(AudioEvents id)
	{
		if (!resources.TryGetValue(id, out var value))
		{
			return null;
		}
		return value.Path;
	}

	public static bool TryGetEvent(string path, out AudioEvents id)
	{
		foreach (KeyValuePair<AudioEvents, EventResource> resource in resources)
		{
			if (resource.Value.Path == path)
			{
				id = resource.Key;
				return true;
			}
		}
		id = AudioEvents.None;
		return false;
	}
}
