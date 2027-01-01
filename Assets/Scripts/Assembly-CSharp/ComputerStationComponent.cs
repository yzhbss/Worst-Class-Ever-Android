using System;
using UnityEngine;
using UnityEngine.UI;

public class ComputerStationComponent : UnitComponent
{
	public const int SnakeGameAppID = 1;

	public const int StudyAppID = 2;

	public const int TetrisGameAppID = 3;

	public const int BreakoutGameAppID = 4;

	public const int GoldMinerGameAppID = 5;

	public ComputerStationData data;

	public ComputerStationConfig config;

	private ChairComponent resolvedChair;

	public ClassroomComputerManager computerManager;

	public SnakeComponent snake;

	public TetrisComponent tetris;

	public BreakoutComponent breakout;

	public GoldMinerComponent goldMiner;

	private readonly System.Random _studyRandom = new System.Random(Guid.NewGuid().GetHashCode());

	private int _staticStudyAppID = -1;

	private int _staticStudyPageIndex = -1;

	private float _staticStudyRemainingTime;

	private Sprite _staticStudySprite;

	private EClassroomState? _screenClassState;

	private int _bootFrameIndex = -1;

	private float nextChairLookup;

	public ChairComponent chair
	{
		get
		{
			if (resolvedChair == null && config != null)
			{
				ResolveChair();
			}
			return resolvedChair;
		}
	}

	public bool IsClassScreenLocked
	{
		get
		{
			if (MonoSingletonT<ClassroomManager>.Instance != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Prepare;
			}
			return false;
		}
	}

	public bool IsTetrisForeground
	{
		get
		{
			if (data != null)
			{
				return data.ForegroundAppID == 3;
			}
			return false;
		}
	}

	public bool IsBreakoutForeground
	{
		get
		{
			if (data != null)
			{
				return data.ForegroundAppID == 4;
			}
			return false;
		}
	}

	public bool IsGoldMinerForeground
	{
		get
		{
			if (data != null)
			{
				return data.ForegroundAppID == 5;
			}
			return false;
		}
	}

	public bool IsGameForeground
	{
		get
		{
			if (!IsSnakeForeground && !IsTetrisForeground && !IsBreakoutForeground)
			{
				return IsGoldMinerForeground;
			}
			return true;
		}
	}

	public bool IsSnakeForeground
	{
		get
		{
			if (data != null)
			{
				return data.ForegroundAppID == 1;
			}
			return false;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (resolvedChair != null || !(config?.chairObject != null) || !(Time.unscaledTime >= nextChairLookup))
			{
				ComputerStationData computerStationData = data;
				if (((computerStationData != null && computerStationData.ForegroundAppID == 2) || _staticStudyAppID >= 0) && _screenClassState != EClassroomState.Prepare && config?.screenRenderer != null)
				{
					return computerManager?.activeComputer != this;
				}
				return false;
			}
			return true;
		}
	}

	public void PlayGameSound(AudioEvents audioEvent, int appID)
	{
		if (base.owner?.transform == null)
		{
			return;
		}
		ulong uID = base.owner.GetData<ComputerStationData>()?.SeatedPlayerUID ?? 0;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
		bool flag = audioEvent == AudioEvents.sfx_GameAddScore_sfx || audioEvent == AudioEvents.sfx_GameAddItem_sfx;
		PlaySoundRequest playSoundRequest = new PlaySoundRequest
		{
			AudioName = audioEvent,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = base.owner.Position,
			UserUID = (unitByUID?.UID ?? base.owner.UID)
		};
		int isTrickVoice;
		if (unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent)
		{
			if (!flag)
			{
				ComputerStationData computerStationData = data;
				isTrickVoice = ((computerStationData != null && computerStationData.ForegroundAppID == appID) ? 1 : 0);
			}
			else
			{
				isTrickVoice = 1;
			}
		}
		else
		{
			isTrickVoice = 0;
		}
		playSoundRequest.IsTrickVoice = (byte)isTrickVoice != 0;
		PlaySoundRequest request = playSoundRequest;
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(audioEvent, request.Position, request);
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		data = owner.GetData<ComputerStationData>();
		snake = owner.GetComponent<SnakeComponent>();
		tetris = owner.GetComponent<TetrisComponent>();
		breakout = owner.GetComponent<BreakoutComponent>();
		goldMiner = owner.GetComponent<GoldMinerComponent>();
	}

	public override void OnActive()
	{
		base.OnActive();
		computerManager = MonoSingletonT<ClassroomComputerManager>.Instance;
		computerManager?.Register(this);
		if (config != null)
		{
			SyncClassScreen();
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		tetris = base.owner.GetComponent<TetrisComponent>();
		breakout = base.owner.GetComponent<BreakoutComponent>();
		goldMiner = base.owner.GetComponent<GoldMinerComponent>();
		config = obj?.GetComponentInChildren<ComputerStationConfig>(includeInactive: true);
		if (!(config == null))
		{
			if (config.screenRenderer == null)
			{
				config.screenRenderer = obj.GetComponentInChildren<Renderer>(includeInactive: true);
			}
			ResolveChair();
			SyncClassScreen();
			ApplyScreen();
		}
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (resolvedChair == null && Time.unscaledTime >= nextChairLookup)
		{
			ResolveChair();
		}
		if (!base.IsActive || IsClassScreenLocked || config?.screenRenderer == null || computerManager?.activeComputer == this)
		{
			return;
		}
		ComputerStationData computerStationData = data;
		if (computerStationData == null || computerStationData.ForegroundAppID != 2)
		{
			ResetStaticStudyPage();
			return;
		}
		_staticStudyRemainingTime -= iDt;
		if (_staticStudyAppID != data.PageID || _staticStudyRemainingTime <= 0f)
		{
			ApplyStaticScreen();
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		_screenClassState = null;
		_bootFrameIndex = -1;
		ResetStaticStudyPage();
		config = null;
		resolvedChair = null;
		computerManager?.InvalidateChairIndex();
		snake = null;
		tetris = null;
		breakout = null;
		goldMiner = null;
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		computerManager?.Unregister(this);
		ResetStaticStudyPage();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		computerManager?.DeactivateComputer(this);
		if (config?.screenTexture != null)
		{
			config.screenTexture.Release();
			UnityEngine.Object.Destroy(config.screenTexture);
			config.screenTexture = null;
		}
		data = null;
		_screenClassState = null;
		_bootFrameIndex = -1;
		ResetStaticStudyPage();
		config = null;
		resolvedChair = null;
		snake = null;
		tetris = null;
		breakout = null;
		goldMiner = null;
		computerManager = null;
		base.owner = null;
		base.OnRecycle();
	}

	public void SetSeatedPlayer(ulong playerUID)
	{
		if (data != null)
		{
			if (data.SeatedPlayerUID != playerUID)
			{
				breakout?.ClearInput();
			}
			data.SeatedPlayerUID = playerUID;
		}
	}

	public void MoveDesktopSelection(int rowDelta, int columnDelta)
	{
		if (data != null && data.ForegroundAppID == 0)
		{
			SetLocalRealtime(enabled: true);
			int num = ((data.SelectedIconIndex >= 5) ? 1 : 0);
			int num2 = ((num == 0) ? data.SelectedIconIndex : (data.SelectedIconIndex - 5));
			if (columnDelta > 0 && num == 0 && num2 < 2)
			{
				num = 1;
			}
			else if (columnDelta < 0 && num == 1)
			{
				num = 0;
			}
			else if (columnDelta == 0)
			{
				num2 = Mathf.Clamp(num2 + rowDelta, 0, (num != 0) ? 1 : 4);
			}
			data.SelectedIconIndex = ((num == 0) ? num2 : (5 + num2));
			computerManager?.RefreshDesktopIcons(this);
		}
	}

	public void OpenSelectedApp()
	{
		if (data != null)
		{
			bool flag = data.SelectedIconIndex == 6;
			bool flag2 = data.SelectedIconIndex == 5;
			bool flag3 = data.SelectedIconIndex == 3;
			bool flag4 = data.SelectedIconIndex == 4;
			data.ForegroundAppID = (flag ? 5 : (flag2 ? 4 : (flag4 ? 3 : (flag3 ? 1 : 2))));
			data.PageID = (flag ? 3 : (flag2 ? 2 : (flag4 ? 1 : ((!flag3) ? data.SelectedIconIndex : 0))));
			if (flag)
			{
				goldMiner?.Open();
			}
			if (flag2)
			{
				breakout?.StartOrResume();
			}
			if (flag4)
			{
				tetris?.StartOrResume();
			}
			if (flag3)
			{
				snake?.StartOrResume();
			}
			computerManager?.SetComputerForeground(base.owner.UID, data.ForegroundAppID);
			SetLocalRealtime(enabled: true);
			ApplyScreen();
			SyncScreenState();
		}
	}

	public void ShowDesktop()
	{
		if (data != null)
		{
			data.ForegroundAppID = 0;
			data.PageID = 0;
			computerManager?.RefreshDesktopIcons(this);
			computerManager?.SetComputerForeground(base.owner.UID, data.ForegroundAppID);
			SetLocalRealtime(enabled: true);
			ApplyScreen();
			SyncScreenState();
		}
	}

	public void RandomizeNPCScreen(Unit npc)
	{
		if (!NetRuntime.IsServer || base.owner == null || data == null || config == null || MonoSingletonT<RoomManager>.Instance == null || npc == null || npc.UnitSubType != EUnitSubType.Student_NPC || npc.CurState() != 100 || chair == null || npc.currentSitUnit != chair.owner)
		{
			return;
		}
		int num = -1;
		int num2 = ((data.ForegroundAppID != 0) ? 1 : 0);
		Texture[] studyAppTextures = config.studyAppTextures;
		if (studyAppTextures != null)
		{
			for (int i = 0; i < studyAppTextures.Length; i++)
			{
				if (!(studyAppTextures[i] == null) && (data.ForegroundAppID != 2 || data.PageID != i))
				{
					num2++;
					if (UnityEngine.Random.Range(0, num2) == 0)
					{
						num = i;
					}
				}
			}
		}
		data.ForegroundAppID = ((num >= 0) ? 2 : 0);
		data.PageID = ((num >= 0) ? num : 0);
		data.SelectedIconIndex = ((num >= 0) ? num : 0);
		computerManager?.SetComputerForeground(base.owner.UID, data.ForegroundAppID);
		SetLocalRealtime(enabled: false);
		ApplyStaticScreen();
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ComputerScreenStateResponse_S2C
		{
			computerUID = base.owner.UID,
			foregroundAppID = data.ForegroundAppID,
			pageID = data.PageID
		});
	}

	public void SetLocalRealtime(bool enabled)
	{
		if (!(config == null) && !(computerManager == null))
		{
			if (enabled && !IsClassScreenLocked && data != null && data.SeatedPlayerUID != 0L && MonoSingletonT<UnitManager>.Instance.localPlayerUID == data.SeatedPlayerUID)
			{
				computerManager.ActivateComputer(this);
			}
			else
			{
				computerManager.DeactivateComputer(this);
			}
		}
	}

	private void ApplyScreen()
	{
		if (config == null)
		{
			return;
		}
		if (computerManager?.activeComputer == this)
		{
			computerManager.RefreshDesktopIcons(this);
			computerManager.RefreshSnakeView(this, snake);
			computerManager.RefreshTetrisView(this);
			computerManager.RefreshBreakoutView(this);
			computerManager.RefreshGoldMinerView(this);
		}
		else
		{
			ApplyStaticScreen();
			if (data.ForegroundAppID == 0)
			{
				computerManager?.RefreshDesktopIcons(this);
			}
		}
	}

	public void ApplyStaticScreen()
	{
		if (!(config?.screenRenderer == null))
		{
			Texture bootTexture = GetBootTexture();
			Sprite sprite = ((bootTexture == null) ? GetStaticStudySprite() : null);
			Texture texture = ((bootTexture != null) ? bootTexture : ((sprite != null) ? sprite.texture : GetStaticScreenTexture()));
			SetScreenTexture(texture);
			if (sprite != null)
			{
				Rect textureRect = sprite.textureRect;
				SetScreenTextureUV(new Vector2(textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), new Vector2(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height));
			}
			config.screenRenderer.material.color = ((!(texture == null)) ? Color.white : ((data != null && data.ForegroundAppID > 0) ? Color.cyan : Color.gray));
		}
	}

	private void SyncClassScreen()
	{
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance != null)
		{
			RefreshClassScreen(instance.curState, ClassroomComputerManager.GetBootFrame(instance));
		}
	}

	internal void RefreshClassScreen(EClassroomState state, int bootFrame)
	{
		if (config == null)
		{
			return;
		}
		bool flag = _screenClassState != state;
		bool flag2 = _bootFrameIndex != bootFrame;
		_screenClassState = state;
		_bootFrameIndex = bootFrame;
		if (flag && (state == EClassroomState.Prepare || state == EClassroomState.Classing))
		{
			if (data != null)
			{
				data.ForegroundAppID = 0;
				data.PageID = 0;
				data.SelectedIconIndex = 0;
			}
			ResetStaticStudyPage();
			computerManager?.SetComputerForeground(base.owner.UID, 0);
			computerManager?.DeactivateComputer(this);
		}
		if (state == EClassroomState.Prepare)
		{
			if (flag | flag2)
			{
				ApplyStaticScreen();
			}
		}
		else if (flag && computerManager?.activeComputer != this)
		{
			ApplyStaticScreen();
		}
	}

	private Texture GetBootTexture()
	{
		if (MonoSingletonT<ClassroomManager>.Instance == null || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Prepare || config.bootTextures == null || config.bootTextures.Length != 4)
		{
			return null;
		}
		int num = ((_bootFrameIndex >= 0) ? _bootFrameIndex : ClassroomComputerManager.GetBootFrame(MonoSingletonT<ClassroomManager>.Instance));
		return config.bootTextures[num];
	}

	private Sprite GetStaticStudySprite()
	{
		if (IsClassScreenLocked || data == null || data.ForegroundAppID != 2)
		{
			ResetStaticStudyPage();
			return null;
		}
		if (_staticStudyAppID == data.PageID && _staticStudyRemainingTime > 0f)
		{
			return _staticStudySprite;
		}
		ComputerStudyAppConfig computerStudyAppConfig = computerManager?.GetStudyAppConfig(data.PageID);
		Image[] array = ((computerStudyAppConfig != null) ? computerStudyAppConfig.pages : null);
		int num = ((_staticStudyAppID == data.PageID) ? _staticStudyPageIndex : (-1));
		int num2 = -1;
		int num3 = 0;
		if (array != null)
		{
			for (int i = 0; i < array.Length; i++)
			{
				if (!(array[i] == null) && !(array[i].sprite == null) && i != num)
				{
					num3++;
					if (_studyRandom.Next(num3) == 0)
					{
						num2 = i;
					}
				}
			}
		}
		if (num2 < 0 && array != null && num >= 0 && num < array.Length && array[num] != null && array[num].sprite != null)
		{
			num2 = num;
		}
		_staticStudyAppID = data.PageID;
		_staticStudyPageIndex = num2;
		_staticStudySprite = ((num2 >= 0) ? array[num2].sprite : null);
		_staticStudyRemainingTime = 3f + (float)_studyRandom.NextDouble() * 3f;
		return _staticStudySprite;
	}

	private void ResetStaticStudyPage()
	{
		_staticStudyAppID = -1;
		_staticStudyPageIndex = -1;
		_staticStudyRemainingTime = 0f;
		_staticStudySprite = null;
	}

	public void ApplyNetworkScreenState(ComputerScreenStateResponse_S2C response)
	{
		if (data != null)
		{
			data.ForegroundAppID = response.foregroundAppID;
			data.PageID = response.pageID;
			computerManager?.SetComputerForeground(response.computerUID, response.foregroundAppID);
			if (computerManager?.activeComputer != this || data.SeatedPlayerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
			{
				ApplyStaticScreen();
			}
		}
	}

	private Texture GetStaticScreenTexture()
	{
		if (IsClassScreenLocked || data == null || data.ForegroundAppID == 0)
		{
			return config.desktopTexture;
		}
		if (IsGoldMinerForeground)
		{
			return computerManager?.GetGoldMinerStaticTexture();
		}
		if (IsBreakoutForeground)
		{
			return computerManager?.GetBreakoutStaticTexture();
		}
		if (IsTetrisForeground)
		{
			return computerManager?.GetTetrisStaticTexture();
		}
		Texture[] array = (IsGameForeground ? config.gameAppTextures : config.studyAppTextures);
		if (array == null || array.Length == 0)
		{
			return config.desktopTexture;
		}
		int num = data.PageID;
		if (IsGameForeground)
		{
			num = Mathf.Clamp(num, 0, array.Length - 1);
		}
		else if (num < 0 || num >= array.Length)
		{
			return config.desktopTexture;
		}
		if (!(array[num] != null))
		{
			return config.desktopTexture;
		}
		return array[num];
	}

	private void SyncScreenState()
	{
		if (base.owner != null && data != null && !(MonoSingletonT<RoomManager>.Instance == null))
		{
			ComputerScreenStateRequest_C2S computerScreenStateRequest_C2S = new ComputerScreenStateRequest_C2S
			{
				computerUID = base.owner.UID,
				playerUID = data.SeatedPlayerUID,
				foregroundAppID = data.ForegroundAppID,
				pageID = data.PageID
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnComputerScreenStateRequest(null, computerScreenStateRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(computerScreenStateRequest_C2S);
			}
		}
	}

	public void SetRealtimeScreenTexture(RenderTexture texture)
	{
		if (!(config?.screenRenderer == null) && !(texture == null))
		{
			SetScreenTexture(texture);
			config.screenRenderer.material.color = Color.white;
		}
	}

	private void SetScreenTexture(Texture texture)
	{
		if (!(config?.screenRenderer == null))
		{
			Material material = config.screenRenderer.material;
			material.mainTexture = texture;
			if (material.HasProperty("_BaseMap"))
			{
				material.SetTexture("_BaseMap", texture);
			}
			if (material.HasProperty("_MainTex"))
			{
				material.SetTexture("_MainTex", texture);
			}
			SetScreenTextureUV(Vector2.one, Vector2.zero);
		}
	}

	private void SetScreenTextureUV(Vector2 scale, Vector2 offset)
	{
		Material material = config.screenRenderer.material;
		material.mainTextureScale = scale;
		material.mainTextureOffset = offset;
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTextureScale("_BaseMap", scale);
			material.SetTextureOffset("_BaseMap", offset);
		}
		if (material.HasProperty("_MainTex"))
		{
			material.SetTextureScale("_MainTex", scale);
			material.SetTextureOffset("_MainTex", offset);
		}
	}

	public RenderTexture GetOrCreateScreenTexture()
	{
		if (config == null)
		{
			return null;
		}
		if (config.screenTexture == null)
		{
			config.screenTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
			{
				name = "ComputerScreen_" + base.owner.UID,
				filterMode = FilterMode.Point,
				wrapMode = TextureWrapMode.Clamp,
				useMipMap = false,
				autoGenerateMips = false
			};
			config.screenTexture.Create();
		}
		return config.screenTexture;
	}

	private void ResolveChair()
	{
		nextChairLookup = Time.unscaledTime + 0.1f;
		if (config?.chairObject == null || MonoSingletonT<UnitManager>.Instance?.unitsDict == null)
		{
			return;
		}
		if (config.chairObject.UID != 0L)
		{
			resolvedChair = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(config.chairObject.UID)?.GetComponent<ChairComponent>();
		}
		if (resolvedChair == null && data != null && data.LinkedChairUID != 0L)
		{
			resolvedChair = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(data.LinkedChairUID)?.GetComponent<ChairComponent>();
		}
		if (resolvedChair == null)
		{
			foreach (Unit npcSeat in MonoSingletonT<UnitManager>.Instance.NpcSeats)
			{
				if (npcSeat?.model == config.chairObject)
				{
					resolvedChair = npcSeat.GetComponent<ChairComponent>();
					break;
				}
			}
		}
		if (resolvedChair != null)
		{
			computerManager?.InvalidateChairIndex();
		}
		if (resolvedChair != null && data != null)
		{
			data.LinkedChairUID = resolvedChair.owner.UID;
		}
	}
}
