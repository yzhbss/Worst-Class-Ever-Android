using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using FMOD.Studio;
using Mirror;
using Unity.Profiling;
using UnityEngine;

public class HotPotComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private struct SoupMotion
	{
		public float networkTime;

		public float driftSpeed;

		public float height;

		public float radius;

		public float driftDistance;

		public float bobHeight;
	}

	private static readonly ProfilerMarker UpdateVolumeMarker = new ProfilerMarker("HotPot.UpdateVolume");

	private static readonly List<HotPotComponent> activePots = new List<HotPotComponent>();

	private readonly Dictionary<ulong, (HotPotIngredientComponent Ingredient, bool Cooked)> ingredients = new Dictionary<ulong, (HotPotIngredientComponent, bool)>();

	private int cookedIngredientCount;

	private bool canPickUpCookedFood;

	private ulong audioUID;

	private EventInstance? hotPotAudio;

	private float defaultAudioVolume = 1f;

	private bool? audioHasCookedFood;

	private SoupMotion floatingMotion;

	private int floatingFrame = -1;

	private float nextHintRefresh;

	internal static IReadOnlyList<HotPotComponent> ActivePots => activePots;

	public HotPotConfig Config { get; private set; }

	public ulong UID => base.owner.UID;

	public Transform PotTransform => base.owner?.transform;

	public Transform PotHeightTransform { get; private set; }

	internal bool CanTargetWithThrow
	{
		get
		{
			if (base.IsActive && base.owner.isActived && !base.owner.IsDead && Config != null && PotTransform != null)
			{
				return PotHeightTransform != null;
			}
			return false;
		}
	}

	internal Vector3 GetThrowDestination(float offset)
	{
		Vector3 position = PotTransform.position;
		position.y = PotHeightTransform.position.y + offset;
		return position;
	}

	private HotPotIngredientComponent FindCookedFood(Unit user, bool random)
	{
		if (cookedIngredientCount == 0 || !ConfigManager.PlayerSetting.HotPotInterecct || !CanUse(user))
		{
			return null;
		}
		StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
		if (component == null || (component.currentHoldUnit != null && component.currentHoldUnit.UnitSubType != EUnitSubType.Book))
		{
			return null;
		}
		HotPotIngredientComponent result = null;
		int num = 0;
		foreach (var value in ingredients.Values)
		{
			if (!value.Cooked)
			{
				continue;
			}
			HotPotIngredientComponent item = value.Ingredient;
			Unit unit = item.owner;
			if (unit != null && unit.isActived && !unit.IsDead && !(unit.transform == null) && item.CanPickUp(user) && !(Vector3.Distance(user.Position, unit.Position) > ConfigManager.GameSetting.InteractionHotPotIngredientPickupDistance))
			{
				if (!random)
				{
					return item;
				}
				num++;
				if (UnityEngine.Random.Range(0, num) == 0)
				{
					result = item;
				}
			}
		}
		return result;
	}

	public string GetPickupBlockedTip(Unit user)
	{
		if (!CanUse(user))
		{
			return null;
		}
		Unit unit = user.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (unit != null && unit.UnitSubType != EUnitSubType.Book)
		{
			return "Tips_PutItemDown";
		}
		if (FindCookedFood(user, random: false) != null)
		{
			return null;
		}
		return "Unit_HotPot_NotCooked";
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		canPickUpCookedFood = FindCookedFood(localPlayer, random: false) != null;
		if (canPickUpCookedFood)
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_PickUp")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (cmdType != eCmdType.Interect1 || eClickType != eClickType.Down)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		HotPotIngredientComponent hotPotIngredientComponent = FindCookedFood(localPlayer, random: true);
		if (hotPotIngredientComponent == null)
		{
			string pickupBlockedTip = GetPickupBlockedTip(localPlayer);
			if (pickupBlockedTip != null)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(pickupBlockedTip);
			}
			return;
		}
		StudentItemUseComponent component = localPlayer.GetComponent<StudentItemUseComponent>();
		component.TryReturnBook();
		if (component.currentHoldUnit == null)
		{
			component.BlockHeldUseInputs();
			hotPotIngredientComponent.Request(localPlayer, HotPotOperation.PickUp, 0uL);
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (Time.unscaledTime < nextHintRefresh)
		{
			return;
		}
		nextHintRefresh = Time.unscaledTime + 0.1f;
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer?.GetComponent<TargetComponent>()?.curSelectTarget == base.owner)
		{
			bool flag = FindCookedFood(localPlayer, random: false) != null;
			if (flag != canPickUpCookedFood)
			{
				canPickUpCookedFood = flag;
				(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
			}
		}
	}

	private void RegisterActivePot()
	{
		if (base.IsActive && Config != null && !activePots.Contains(this))
		{
			activePots.Add(this);
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		nextHintRefresh = 0f;
		RegisterActivePot();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Config = obj.GetComponentInParent<HotPotConfig>();
		PotHeightTransform = obj.GetPart(EUnitPartType.Part1);
		floatingFrame = -1;
		RegisterActivePot();
		StopHotPotAudio();
		audioUID = base.owner.UID;
		hotPotAudio = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_hotPot_sfx, obj.transform.position, new PlaySoundRequest
		{
			UserUID = audioUID
		}, isCache: true);
		defaultAudioVolume = 1f;
		if (hotPotAudio.HasValue && hotPotAudio.Value.isValid())
		{
			hotPotAudio.Value.getVolume(out defaultAudioVolume);
		}
		RefreshHotPotAudioVolume();
	}

	private void RefreshHotPotAudioVolume()
	{
		bool flag = cookedIngredientCount != 0;
		if (audioHasCookedFood == flag || !hotPotAudio.HasValue || !hotPotAudio.Value.isValid())
		{
			return;
		}
		using (UpdateVolumeMarker.Auto())
		{
			hotPotAudio.Value.setVolume(defaultAudioVolume * (flag ? Mathf.Pow(10f, 0.5f) : 1f));
			audioHasCookedFood = flag;
		}
	}

	internal void SetIngredient(ulong uid, HotPotIngredientComponent ingredient, bool cooked)
	{
		bool flag = cookedIngredientCount != 0;
		if (ingredients.TryGetValue(uid, out (HotPotIngredientComponent, bool) value))
		{
			if (value.Item2 == cooked && value.Item1 == ingredient)
			{
				return;
			}
			if (value.Item2)
			{
				cookedIngredientCount--;
			}
		}
		ingredients[uid] = (ingredient, cooked);
		if (cooked)
		{
			cookedIngredientCount++;
		}
		if (flag != (cookedIngredientCount != 0))
		{
			RefreshHotPotAudioVolume();
		}
	}

	internal void RemoveIngredient(ulong uid)
	{
		if (ingredients.Remove(uid, out (HotPotIngredientComponent, bool) value) && value.Item2 && --cookedIngredientCount == 0)
		{
			RefreshHotPotAudioVolume();
		}
	}

	private void StopHotPotAudio()
	{
		if (audioUID != 0L && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_hotPot_sfx, audioUID);
		}
		audioUID = 0uL;
		hotPotAudio = null;
		audioHasCookedFood = null;
		defaultAudioVolume = 1f;
	}

	public override void OnPassive()
	{
		activePots.Remove(this);
		StopHotPotAudio();
		base.OnPassive();
	}

	public bool CanUse(Unit user)
	{
		TableConfig tableConfig = user?.currentSitUnit?.GetComponent<ChairComponent>()?.config;
		if (Config != null && PotTransform != null && PotHeightTransform != null && user != null && user.isActived && user.isPlayer && user.IsStudent && !user.IsDead && !user.IsStun && !user.IsControllingRemoteDevice && user.IsSitting && tableConfig != null && Config.seats.Contains(tableConfig))
		{
			return Vector3.Distance(user.Position, PotTransform.position) <= ConfigManager.LevelInteractionSetting.hotPotDistance;
		}
		return false;
	}

	public bool Contains(Vector3 position, float margin = 0f)
	{
		if (Config == null || PotTransform == null)
		{
			return false;
		}
		Vector3 vector5 = PotTransform.InverseTransformPoint(position);
		if (Mathf.Abs(vector5.y) < 0.2f)
		{
			return new Vector2(vector5.x, vector5.z).magnitude <= Mathf.Max(0f, Config.radius - margin);
		}
		return false;
	}

	public bool TryGetPlacement(Unit user, out Vector3 position)
	{
		position = default;
		if (!CanUse(user))
		{
			return false;
		}
		position = PotTransform.position;
		return true;
	}

	public Vector3 GetPosition(HotPotIngredientNet state, float offset, float margin, ulong itemUID)
	{
		return GetPosition(in state, offset, margin, itemUID, ReadSoupMotion());
	}

	internal Vector3 GetFloatingPosition(in HotPotIngredientNet state, float offset, float margin, ulong itemUID)
	{
		int frameCount = Time.frameCount;
		if (floatingFrame != frameCount)
		{
			floatingMotion = ReadSoupMotion();
			floatingFrame = frameCount;
		}
		return GetPosition(in state, offset, margin, itemUID, in floatingMotion);
	}

	private SoupMotion ReadSoupMotion()
	{
		LevelSceneSetting levelSceneSetting = ConfigManager.LevelSceneSetting;
		return new SoupMotion
		{
			networkTime = (float)NetworkTime.time,
			driftSpeed = levelSceneSetting.hotPotDriftSpeed,
			height = PotHeightTransform.position.y,
			radius = Config.radius,
			driftDistance = levelSceneSetting.hotPotDriftDistance,
			bobHeight = levelSceneSetting.hotPotBobHeight
		};
	}

	private Vector3 GetPosition(in HotPotIngredientNet state, float offset, float margin, ulong itemUID, in SoupMotion motion)
	{
		Vector3 potPosition = state.PotPosition;
		float num = motion.networkTime * motion.driftSpeed + state.MotionTimeOffset;
		float num2 = (float)(itemUID % 997) * 0.37f;
		potPosition.x += Mathf.Sin(num + num2) * motion.driftDistance;
		potPosition.z += Mathf.Cos(num * 0.73f + num2) * motion.driftDistance;
		Vector2 vector5 = Vector2.ClampMagnitude(new Vector2(potPosition.x, potPosition.z), Mathf.Max(0f, motion.radius - margin));
		Vector3 result = PotTransform.TransformPoint(new Vector3(vector5.x, 0f, vector5.y));
		result.y = motion.height + offset + (Mathf.Sin(num * 2f + num2) + 1f) * motion.bobHeight;
		return result;
	}

	public void PlayCooked(Vector3 position)
	{
		if (!(Config == null))
		{
			if (Config.cookedFxID > 0)
			{
				SingletonT<FxManager>.Instance.SpawnFx(Config.cookedFxID, position, Vector3.zero, 0uL);
			}
			if (Config.playCookedSound)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(Config.cookedSound, position);
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		activePots.Remove(this);
		StopHotPotAudio();
		Config = null;
		PotHeightTransform = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		activePots.Remove(this);
		StopHotPotAudio();
		foreach (var value in ingredients.Values)
		{
			value.Ingredient.OnPotRecycled(this);
		}
		ingredients.Clear();
		cookedIngredientCount = 0;
		canPickUpCookedFood = false;
		Config = null;
		PotHeightTransform = null;
		base.owner = null;
		base.OnRecycle();
	}
}
