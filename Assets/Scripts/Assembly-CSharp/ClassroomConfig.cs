using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using cfg;

public class ClassroomConfig : MonoBehaviour
{
	private struct CampusEnvironment
	{
		private Material skybox;

		private AmbientMode ambientMode;

		private Color ambientSky;

		private Color ambientEquator;

		private Color ambientGround;

		private float ambientIntensity;

		private DefaultReflectionMode reflectionMode;

		private int reflectionResolution;

		private int reflectionBounces;

		private float reflectionIntensity;

		private Texture customReflection;

		private bool fog;

		private FogMode fogMode;

		private Color fogColor;

		private float fogDensity;

		private float fogStartDistance;

		private float fogEndDistance;

		internal static CampusEnvironment Capture()
		{
			return new CampusEnvironment
			{
				skybox = RenderSettings.skybox,
				ambientMode = RenderSettings.ambientMode,
				ambientSky = RenderSettings.ambientSkyColor,
				ambientEquator = RenderSettings.ambientEquatorColor,
				ambientGround = RenderSettings.ambientGroundColor,
				ambientIntensity = RenderSettings.ambientIntensity,
				reflectionMode = RenderSettings.defaultReflectionMode,
				reflectionResolution = RenderSettings.defaultReflectionResolution,
				reflectionBounces = RenderSettings.reflectionBounces,
				reflectionIntensity = RenderSettings.reflectionIntensity,
				customReflection = RenderSettings.customReflectionTexture,
				fog = RenderSettings.fog,
				fogMode = RenderSettings.fogMode,
				fogColor = RenderSettings.fogColor,
				fogDensity = RenderSettings.fogDensity,
				fogStartDistance = RenderSettings.fogStartDistance,
				fogEndDistance = RenderSettings.fogEndDistance
			};
		}

		internal static bool TryRead(UnityEngine.SceneManagement.Scene scene, out CampusEnvironment environment)
		{
			environment = default;
			if (!scene.IsValid() || !scene.isLoaded)
			{
				return false;
			}
			UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
			bool flag = activeScene != scene;
			if (flag && !UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene))
			{
				return false;
			}
			try
			{
				environment = Capture();
				if (environment.reflectionMode == DefaultReflectionMode.Skybox && ReflectionProbe.defaultTexture is Cubemap { width: >1 } cubemap)
				{
					environment.reflectionMode = DefaultReflectionMode.Custom;
					environment.customReflection = cubemap;
				}
				return true;
			}
			finally
			{
				if (flag)
				{
					UnityEngine.SceneManagement.SceneManager.SetActiveScene(activeScene);
				}
			}
		}

		internal void Apply()
		{
			RenderSettings.skybox = skybox;
			RenderSettings.ambientMode = ambientMode;
			RenderSettings.ambientSkyColor = ambientSky;
			RenderSettings.ambientEquatorColor = ambientEquator;
			RenderSettings.ambientGroundColor = ambientGround;
			RenderSettings.ambientIntensity = ambientIntensity;
			RenderSettings.defaultReflectionResolution = reflectionResolution;
			RenderSettings.reflectionBounces = reflectionBounces;
			RenderSettings.reflectionIntensity = reflectionIntensity;
			RenderSettings.customReflectionTexture = customReflection;
			RenderSettings.defaultReflectionMode = reflectionMode;
			RenderSettings.fogMode = fogMode;
			RenderSettings.fogColor = fogColor;
			RenderSettings.fogDensity = fogDensity;
			RenderSettings.fogStartDistance = fogStartDistance;
			RenderSettings.fogEndDistance = fogEndDistance;
			RenderSettings.fog = fog;
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && (reflectionMode == DefaultReflectionMode.Skybox || ambientMode == AmbientMode.Skybox))
			{
				DynamicGI.UpdateEnvironment();
			}
		}
	}

	internal sealed class RoundLayoutLoad : IDisposable
	{
		private readonly ClassroomConfig room;

		private UnityEngine.SceneManagement.Scene scene;

		private bool finished;

		internal RoundLayoutLoad(ClassroomConfig room)
		{
			this.room = room;
			room.pendingLayoutLoads++;
		}

		internal async UniTask<UnityEngine.SceneManagement.Scene> LoadAsync(string path, Func<bool> isCurrent)
		{
			scene = await room.campusPreview.TryTakeAsync(path, Current);
			if (!scene.IsValid())
			{
				scene = await ClassroomLayoutScene.LoadAsync(path, Current, OnLoaded);
			}
			return Current() ? scene : default(UnityEngine.SceneManagement.Scene);
			bool Current()
			{
				if (!room.IsLeavingRoom)
				{
					return isCurrent();
				}
				return false;
			}
			void OnLoaded(UnityEngine.SceneManagement.Scene loaded)
			{
				if (!Current())
				{
					GameObject[] rootGameObjects = loaded.GetRootGameObjects();
					foreach (GameObject gameObject in rootGameObjects)
					{
						if (gameObject.activeSelf)
						{
							gameObject.SetActive(value: false);
						}
					}
				}
			}
		}

		internal void Commit()
		{
			scene = default;
			Dispose();
		}

		public void Dispose()
		{
			if (!finished)
			{
				finished = true;
				if (scene.IsValid())
				{
					UnloadAsync().Forget();
				}
				else
				{
					room.pendingLayoutLoads--;
				}
			}
		}

		private async UniTaskVoid UnloadAsync()
		{
			try
			{
				AsyncOperation asyncOperation = ClassroomLayoutScene.BeginUnload(scene);
				if (asyncOperation != null)
				{
					await asyncOperation;
				}
			}
			catch (Exception arg)
			{
				Debug.LogWarning($"取消加载时卸载查岗布局失败：{arg}");
			}
			finally
			{
				room.pendingLayoutLoads--;
			}
		}
	}

	private sealed class LayoutPreview
	{
		private UnityEngine.SceneManagement.Scene scene;

		private bool loading;

		private int pendingUnloads;

		private bool wanted;

		private List<GameObject> suspendedRoots;

		private bool sceneSubmitted;

		private CampusShaderWarmup shaders;

		private bool loadFailed;

		internal bool HasPendingOperations
		{
			get
			{
				if (!loading)
				{
					return pendingUnloads != 0;
				}
				return true;
			}
		}

		internal bool SceneSubmitted
		{
			get
			{
				if (wanted)
				{
					if (!sceneSubmitted)
					{
						return Ready;
					}
					return true;
				}
				return false;
			}
		}

		internal bool Ready
		{
			get
			{
				if (scene.IsValid())
				{
					return scene.isLoaded;
				}
				return false;
			}
		}

		internal bool Failed => loadFailed;

		internal void BeginRide()
		{
			if (wanted && shaders == null && !loadFailed && !Application.isBatchMode)
			{
				shaders = new CampusShaderWarmup();
				shaders.RunCampusAsync().Forget();
			}
		}

		internal void Arrive()
		{
			if (shaders != null)
			{
				shaders.CampusRiding = false;
			}
		}

		internal void Preload(int unitId)
		{
			wanted = true;
			bool suspend = unitId == 7057;
			if (!loading && !Ready)
			{
				string text = Tables.TbUnit.GetOrDefault(unitId)?.ModelPath;
				loadFailed = string.IsNullOrWhiteSpace(text);
				if (!loadFailed)
				{
					LoadAsync(text, suspend).Forget();
				}
				else
				{
					StopWarmup();
				}
			}
		}

		private async UniTaskVoid LoadAsync(string path, bool suspend)
		{
			loading = true;
			try
			{
				if (suspend)
				{
					await UniTask.NextFrame();
				}
				if (!wanted || !wanted)
				{
					return;
				}
				sceneSubmitted = true;
				UnityEngine.SceneManagement.Scene loaded = await ClassroomLayoutScene.LoadAsync(path, () => wanted, suspend ? new Action<UnityEngine.SceneManagement.Scene>(SuspendRoots) : null);
				if (!wanted)
				{
					UnloadPreview(loaded).Forget();
					return;
				}
				scene = loaded;
				loadFailed = !Ready;
				if (loadFailed)
				{
					StopWarmup();
				}
			}
			finally
			{
				sceneSubmitted = false;
				loading = false;
			}
		}

		private void SuspendRoots(UnityEngine.SceneManagement.Scene loaded)
		{
			if (suspendedRoots == null)
			{
				suspendedRoots = new List<GameObject>();
			}
			GameObject[] rootGameObjects = loaded.GetRootGameObjects();
			foreach (GameObject gameObject in rootGameObjects)
			{
				if (gameObject.activeSelf)
				{
					if (wanted)
					{
						suspendedRoots.Add(gameObject);
					}
					gameObject.SetActive(value: false);
				}
			}
		}

		internal void StopWarmup()
		{
			shaders?.Cancel();
			shaders = null;
		}

		private async UniTaskVoid UnloadPreview(UnityEngine.SceneManagement.Scene loaded)
		{
			pendingUnloads++;
			try
			{
				AsyncOperation asyncOperation = ClassroomLayoutScene.BeginUnload(loaded);
				if (asyncOperation != null)
				{
					await asyncOperation;
				}
			}
			catch (Exception arg)
			{
				Debug.LogWarning($"查岗预载卸载失败：{arg}");
			}
			finally
			{
				pendingUnloads--;
			}
		}

		internal void Release()
		{
			StopWarmup();
			wanted = (loadFailed = false);
			suspendedRoots?.Clear();
			UnityEngine.SceneManagement.Scene loaded = scene;
			scene = default;
			if (loaded.IsValid())
			{
				UnloadPreview(loaded).Forget();
			}
		}

		internal async UniTask<UnityEngine.SceneManagement.Scene> TryTakeAsync(string path, Func<bool> isCurrent)
		{
			while (loading && isCurrent())
			{
				await UniTask.NextFrame();
			}
			if (!isCurrent())
			{
				return default;
			}
			if (!Ready || !string.Equals(scene.path, path, StringComparison.OrdinalIgnoreCase))
			{
				Release();
				return default;
			}
			UnityEngine.SceneManagement.Scene result = scene;
			Arrive();
			scene = default;
			wanted = false;
			if (suspendedRoots != null)
			{
				foreach (GameObject suspendedRoot in suspendedRoots)
				{
					if (suspendedRoot != null)
					{
						suspendedRoot.SetActive(value: true);
					}
				}
				suspendedRoots.Clear();
			}
			return result;
		}
	}

	public List<ClassroomItem> classroomTransList = new List<ClassroomItem>();

	[SerializeField]
	private CleaningFloorSunset cleaningSunset;

	[Tooltip("查岗走廊大门。正式上课且本机室外布局就绪后，移开门和碰撞。")]
	[SerializeField]
	private GameObject campusEntranceGate;

	[SerializeField]
	private GameObject campusSkyline;

	private bool campusLayoutReady;

	private bool campusClassStarted;

	[Header("主场景光照")]
	[SerializeField]
	private Light classroomSun;

	[SerializeField]
	private Volume classroomVolume;

	private CampusGateLayoutConfig campusLighting;

	private readonly List<MeshRenderer> backgroundPlanes = new List<MeshRenderer>();

	private readonly List<MeshRenderer> campusAmbientPlanes = new List<MeshRenderer>();

	private bool campusLightingActive;

	private bool classroomSunWasEnabled;

	private bool classroomVolumeWasEnabled;

	private Light sunBeforeCampus;

	private UnityEngine.SceneManagement.Scene sceneBeforeCampus;

	private CampusEnvironment? environmentBeforeCampus;

	private readonly Dictionary<int, GameObject> mFloorRoots = new Dictionary<int, GameObject>();

	private bool mInitializationAttempted;

	private bool mVisibilityInitialized;

	private int mCurrentFloor;

	private int mPreparedFloor;

	private readonly List<GameObject> mOutsideRoots = new List<GameObject>();

	private readonly Dictionary<GameObject, bool> mClassHiddenRoots = new Dictionary<GameObject, bool>();

	private readonly List<(int floor, AutoSyncObject marker)> mFloorFixtures = new List<(int, AutoSyncObject)>();

	private readonly List<Unit> mSleepingFixtures = new List<Unit>();

	private bool mClassSessionActive;

	private int mClassSessionFloor;

	private bool rebuildingLightProbes;

	private bool lightProbesChanged;

	[SerializeField]
	private Transform outsideEnvironment;

	private readonly LayoutPreview campusPreview = new LayoutPreview();

	private UniTaskCompletionSource<bool> campusArrival;

	private int pendingLayoutLoads;

	public static ClassroomConfig Active { get; private set; }

	internal int VisibleFloor
	{
		get
		{
			if (!mClassSessionActive)
			{
				return mCurrentFloor;
			}
			return mClassSessionFloor;
		}
	}

	internal double CleaningElevatorArrivalTime { get; private set; } = double.NegativeInfinity;

	internal bool IsLeavingRoom { get; private set; }

	private void Awake()
	{
		Active = this;
		CacheOutsideRoots();
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
		{
			LightProbes.needsRetetrahedralization += RebuildLightProbes;
		}
	}

	private void RebuildLightProbes()
	{
		if (!(Active != this))
		{
			if (rebuildingLightProbes)
			{
				lightProbesChanged = true;
				return;
			}
			rebuildingLightProbes = true;
			LightProbes.tetrahedralizationCompleted += OnLightProbesRebuilt;
			LightProbes.TetrahedralizeAsync();
		}
	}

	private void OnLightProbesRebuilt()
	{
		LightProbes.tetrahedralizationCompleted -= OnLightProbesRebuilt;
		rebuildingLightProbes = false;
		if (lightProbesChanged)
		{
			lightProbesChanged = false;
			RebuildLightProbes();
		}
	}

	private void OnEnable()
	{
		if (mVisibilityInitialized)
		{
			UpdateFloorLighting();
		}
	}

	private void OnDisable()
	{
		campusPreview.StopWarmup();
		SetCampusLayout(null);
		cleaningSunset?.SetActive(value: false);
	}

	private void UpdateFloorLighting()
	{
		cleaningSunset?.SetActive(base.isActiveAndEnabled && !campusLightingActive && mCurrentFloor == 12);
	}

	private void RefreshCampusEntrance()
	{
		if (campusEntranceGate != null)
		{
			campusEntranceGate.SetActive(!campusLayoutReady || !campusClassStarted);
		}
	}

	internal void SetCampusLayout(CampusGateLayoutConfig campus)
	{
		bool flag = (campusLayoutReady = campus != null && base.isActiveAndEnabled);
		RefreshCampusEntrance();
		if (campusSkyline != null)
		{
			campusSkyline.SetActive(flag);
		}
		if (flag && campusLighting == campus)
		{
			return;
		}
		ExitCampusLighting();
		if (!flag || !campus.HasRoundLighting)
		{
			return;
		}
		cleaningSunset?.SetActive(value: false);
		campusLighting = campus;
		campusLightingActive = true;
		foreach (MeshRenderer backgroundPlane in backgroundPlanes)
		{
			if (!(backgroundPlane == null) && backgroundPlane.lightProbeUsage == LightProbeUsage.BlendProbes)
			{
				backgroundPlane.lightProbeUsage = LightProbeUsage.Off;
				campusAmbientPlanes.Add(backgroundPlane);
			}
		}
		sceneBeforeCampus = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
		sunBeforeCampus = RenderSettings.sun;
		classroomSunWasEnabled = classroomSun != null && classroomSun.enabled;
		classroomVolumeWasEnabled = classroomVolume != null && classroomVolume.enabled;
		if (classroomSun != null)
		{
			classroomSun.enabled = false;
		}
		if (classroomVolume != null)
		{
			classroomVolume.enabled = false;
		}
		campus.SetRoundLightingActive(active: true);
		CampusEnvironment value = CampusEnvironment.Capture();
		bool num = CampusEnvironment.TryRead(campus.gameObject.scene, out var environment);
		RenderSettings.sun = campus.RoundSun;
		if (num)
		{
			environmentBeforeCampus = value;
			environment.Apply();
		}
	}

	private void ExitCampusLighting()
	{
		if (!campusLightingActive)
		{
			return;
		}
		foreach (MeshRenderer campusAmbientPlane in campusAmbientPlanes)
		{
			if (campusAmbientPlane != null && campusAmbientPlane.lightProbeUsage == LightProbeUsage.Off)
			{
				campusAmbientPlane.lightProbeUsage = LightProbeUsage.BlendProbes;
			}
		}
		campusAmbientPlanes.Clear();
		if (campusLighting != null)
		{
			campusLighting.SetRoundLightingActive(active: false);
		}
		if (classroomSun != null)
		{
			classroomSun.enabled = classroomSunWasEnabled;
		}
		if (classroomVolume != null)
		{
			classroomVolume.enabled = classroomVolumeWasEnabled;
		}
		if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() == sceneBeforeCampus)
		{
			RenderSettings.sun = sunBeforeCampus;
			environmentBeforeCampus?.Apply();
		}
		environmentBeforeCampus = null;
		campusLighting = null;
		campusLightingActive = false;
		sunBeforeCampus = null;
		sceneBeforeCampus = default;
		UpdateFloorLighting();
	}

	private void OnDestroy()
	{
		WakeFloorFixtures();
		BeginRoomExit();
		LightProbes.needsRetetrahedralization -= RebuildLightProbes;
		LightProbes.tetrahedralizationCompleted -= OnLightProbesRebuilt;
		if (Active == this)
		{
			Active = null;
		}
	}

	public void InitializeFloorVisibility()
	{
		if (mInitializationAttempted)
		{
			return;
		}
		mInitializationAttempted = true;
		CacheFloorRoots();
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		int num = ((!(instance != null) || instance.localPlayer == null) ? 2 : (instance.localPlayer.LastArrivedFloor ?? 2));
		if (!mFloorRoots.ContainsKey(num))
		{
			Debug.LogWarning($"本地玩家所在的 {num} 楼缺少 ClassroomItem，保留场景原有显示状态。", this);
			return;
		}
		mCurrentFloor = num;
		mPreparedFloor = 0;
		mVisibilityInitialized = true;
		UpdateFloorLighting();
		if (instance != null && instance.unitsDict != null)
		{
			foreach (Unit value in instance.unitsDict.Values)
			{
				ElevatorComponent elevatorComponent = value?.GetComponent<ElevatorComponent>();
				if (elevatorComponent != null && !(elevatorComponent.Config == null) && elevatorComponent.Config.floorNumber == num)
				{
					int valueOrDefault = elevatorComponent.LocalPreparedFloor.GetValueOrDefault();
					if (valueOrDefault != num && mFloorRoots.ContainsKey(valueOrDefault))
					{
						mPreparedFloor = valueOrDefault;
					}
					break;
				}
			}
		}
		ApplyFloorVisibility();
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			ApplyClassSessionVisibility(MonoSingletonT<ClassroomManager>.Instance.curState, MonoSingletonT<ClassroomManager>.Instance.currentFloor);
		}
	}

	private void CacheOutsideRoots()
	{
		mOutsideRoots.Clear();
		backgroundPlanes.Clear();
		int backgroundLayer = LayerMask.NameToLayer("BlackGround");
		if (outsideEnvironment != null)
		{
			CacheOutsideChildren(outsideEnvironment, backgroundLayer);
			return;
		}
		GameObject[] rootGameObjects = base.gameObject.scene.GetRootGameObjects();
		for (int i = 0; i < rootGameObjects.Length; i++)
		{
			Transform[] componentsInChildren = rootGameObjects[i].GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "environment" || transform.name == "enviroment")
				{
					CacheOutsideChildren(transform, backgroundLayer);
				}
			}
		}
	}

	private void CacheOutsideChildren(Transform node, int backgroundLayer)
	{
		foreach (Transform item in node)
		{
			MeshRenderer component;
			if (item.name == "outside" || item.name.StartsWith("outside ("))
			{
				mOutsideRoots.Add(item.gameObject);
			}
			else if (item.gameObject.layer == backgroundLayer && item.TryGetComponent<MeshRenderer>(out component))
			{
				backgroundPlanes.Add(component);
			}
		}
	}

	public void ApplyClassSessionVisibility(EClassroomState state, int floor)
	{
		if (!mVisibilityInitialized)
		{
			return;
		}
		WakeFloorFixtures();
		int num = floor;
		bool flag = state == EClassroomState.Prepare || state == EClassroomState.Classing;
		if (flag && mClassSessionActive)
		{
			floor = mClassSessionFloor;
		}
		ClassroomItem classroomByFloor = GetClassroomByFloor(floor);
		Transform transform = ((classroomByFloor != null) ? classroomByFloor.transform : null);
		while (transform != null && transform.parent != base.transform)
		{
			transform = transform.parent;
		}
		bool flag2 = flag && transform != null;
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		if (flag2)
		{
			foreach (GameObject mOutsideRoot in mOutsideRoots)
			{
				if (mOutsideRoot != null && !transform.IsChildOf(mOutsideRoot.transform))
				{
					hashSet.Add(mOutsideRoot);
				}
			}
			foreach (Transform item in base.transform)
			{
				if (item != transform)
				{
					hashSet.Add(item.gameObject);
				}
			}
		}
		List<GameObject> list = new List<GameObject>();
		foreach (KeyValuePair<GameObject, bool> mClassHiddenRoot in mClassHiddenRoots)
		{
			if (!(mClassHiddenRoot.Key == null) && !hashSet.Contains(mClassHiddenRoot.Key))
			{
				if (mClassHiddenRoot.Key.activeSelf != mClassHiddenRoot.Value)
				{
					mClassHiddenRoot.Key.SetActive(mClassHiddenRoot.Value);
				}
				list.Add(mClassHiddenRoot.Key);
			}
		}
		foreach (GameObject item2 in list)
		{
			mClassHiddenRoots.Remove(item2);
		}
		foreach (GameObject item3 in hashSet)
		{
			if (!mClassHiddenRoots.ContainsKey(item3))
			{
				mClassHiddenRoots.Add(item3, item3.activeSelf);
			}
			if (item3.activeSelf)
			{
				item3.SetActive(value: false);
			}
		}
		mClassSessionActive = flag2;
		mClassSessionFloor = (flag2 ? floor : 0);
		campusClassStarted = state == EClassroomState.Classing && mClassSessionFloor == 15;
		RefreshCampusEntrance();
		ApplyFloorVisibility();
		if (flag2 && state == EClassroomState.Classing && num == mClassSessionFloor && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			SleepOtherFloorFixtures(mClassSessionFloor, MonoSingletonT<UnitManager>.Instance.unitsDict);
		}
	}

	private void WakeFloorFixtures()
	{
		foreach (Unit mSleepingFixture in mSleepingFixtures)
		{
			mSleepingFixture.SleepingOnOtherFloor = false;
		}
		mSleepingFixtures.Clear();
	}

	private static bool IsFloorFixture(Unit unit)
	{
		EUnitSubType unitSubType = unit.UnitSubType;
		return unitSubType == EUnitSubType.Window || unitSubType == EUnitSubType.Chair || unitSubType == EUnitSubType.Drawer || unitSubType == EUnitSubType.Cabinet_Student || unitSubType == EUnitSubType.Cabinet_Teacher || unitSubType == EUnitSubType.Cabinet_Teacher2 || unitSubType == EUnitSubType.ClassroomDoor || unitSubType == EUnitSubType.TeacherRoomDoor || unitSubType == EUnitSubType.ClassroomBackDoor || unitSubType == EUnitSubType.CoinOperatedTelephone || unitSubType == EUnitSubType.StartClassRing || unitSubType == EUnitSubType.TeacherComputer || unitSubType == EUnitSubType.SurveillanceCamera || unitSubType == EUnitSubType.RadioBroadcast || unitSubType == EUnitSubType.LightGroup || unitSubType == EUnitSubType.LightSwitch;
	}

	private void SleepOtherFloorFixtures(int lessonFloor, IReadOnlyDictionary<ulong, Unit> units)
	{
		if (units == null)
		{
			return;
		}
		foreach (var (num, autoSyncObject) in mFloorFixtures)
		{
			if (num == lessonFloor || autoSyncObject == null || autoSyncObject.UID == 0L)
			{
				continue;
			}
			GameObject gameObject = mFloorRoots[num];
			if (gameObject == null || gameObject.activeSelf || autoSyncObject.gameObject.activeInHierarchy || !autoSyncObject.transform.IsChildOf(gameObject.transform) || !units.TryGetValue(autoSyncObject.UID, out var value) || value == null || value.model != autoSyncObject || !value.isActived || value.backNextFrame || value.isPlayer || value.Parent != null)
			{
				continue;
			}
			if (autoSyncObject.markUnitID == 0)
			{
				SurveillanceCameraConfig componentInParent = autoSyncObject.GetComponentInParent<SurveillanceCameraConfig>(includeInactive: true);
				if (componentInParent == null || componentInParent.yawPivot != autoSyncObject.transform || !componentInParent.transform.IsChildOf(gameObject.transform))
				{
					continue;
				}
			}
			else if (value.ID != autoSyncObject.markUnitID || !IsFloorFixture(value))
			{
				continue;
			}
			value.SleepingOnOtherFloor = true;
			mSleepingFixtures.Add(value);
		}
	}

	public void UpdatePreparedFloor(int sourceFloor, int targetFloor)
	{
		if (mVisibilityInitialized && sourceFloor == mCurrentFloor && (targetFloor == 0 || mFloorRoots.ContainsKey(targetFloor)))
		{
			int num = ((targetFloor != mCurrentFloor) ? targetFloor : 0);
			if (mPreparedFloor != num)
			{
				mPreparedFloor = num;
				ApplyFloorVisibility();
			}
		}
	}

	public void PrepareFloorForTransfer(int floor)
	{
		if (mVisibilityInitialized && mFloorRoots.ContainsKey(floor))
		{
			int num = ((floor != mCurrentFloor) ? floor : 0);
			if (mPreparedFloor != num)
			{
				mPreparedFloor = num;
				ApplyFloorVisibility();
			}
		}
	}

	public void CompleteFloorTransfer(int floor, bool byElevator = false)
	{
		if (mVisibilityInitialized && mFloorRoots.ContainsKey(floor) && (mCurrentFloor != floor || mPreparedFloor != 0))
		{
			if (mCurrentFloor != floor)
			{
				CleaningElevatorArrivalTime = ((byElevator && floor == 12) ? Time.realtimeSinceStartupAsDouble : double.NegativeInfinity);
			}
			mCurrentFloor = floor;
			mPreparedFloor = 0;
			UpdateFloorLighting();
			ApplyFloorVisibility();
		}
	}

	private void CacheFloorRoots()
	{
		mFloorRoots.Clear();
		mFloorFixtures.Clear();
		List<AutoSyncObject> list = new List<AutoSyncObject>();
		mFloorRoots.Add(10000, null);
		if (classroomTransList == null)
		{
			return;
		}
		for (int i = 0; i < classroomTransList.Count; i++)
		{
			ClassroomItem classroomItem = classroomTransList[i];
			if (classroomItem == null)
			{
				continue;
			}
			if (classroomItem.floorIndex <= 0 || mFloorRoots.ContainsKey(classroomItem.floorIndex))
			{
				Debug.LogWarning($"楼层编号 {classroomItem.floorIndex} 无效或重复，跳过该 ClassroomItem 的显示控制。", classroomItem);
				continue;
			}
			GameObject gameObject = classroomItem.HideRoot;
			if (gameObject == null)
			{
				if (classroomItem.floorIndex != 1)
				{
					Debug.LogWarning($"{classroomItem.floorIndex} 楼未配置 HideRoot，保留该房间原有显示状态。", classroomItem);
				}
			}
			else if (!IsSafeHideRoot(classroomItem, gameObject.transform))
			{
				Debug.LogWarning($"{classroomItem.floorIndex} 楼的 HideRoot 包含控制节点、电梯或与其他楼层重叠，跳过该显示根。", classroomItem);
				gameObject = null;
			}
			mFloorRoots.Add(classroomItem.floorIndex, gameObject);
			if (gameObject == null)
			{
				continue;
			}
			gameObject.GetComponentsInChildren(includeInactive: true, list);
			foreach (AutoSyncObject item in list)
			{
				if (item.randomID == 0 && item.gameObject.scene == base.gameObject.scene)
				{
					mFloorFixtures.Add((classroomItem.floorIndex, item));
				}
			}
		}
	}

	private bool IsSafeHideRoot(ClassroomItem classroom, Transform hideRoot)
	{
		if (base.transform.IsChildOf(hideRoot) || classroom.transform.IsChildOf(hideRoot) || hideRoot.GetComponentInChildren<ElevatorConfig>(includeInactive: true) != null || hideRoot.GetComponentInChildren<ElevatorButtonConfig>(includeInactive: true) != null)
		{
			return false;
		}
		for (int i = 0; i < classroomTransList.Count; i++)
		{
			ClassroomItem classroomItem = classroomTransList[i];
			if (classroomItem == null || classroomItem == classroom)
			{
				continue;
			}
			if (classroomItem.transform.IsChildOf(hideRoot))
			{
				return false;
			}
			if (!(classroomItem.HideRoot == null))
			{
				Transform transform = classroomItem.HideRoot.transform;
				if (hideRoot.IsChildOf(transform) || transform.IsChildOf(hideRoot))
				{
					return false;
				}
			}
		}
		return true;
	}

	private void ApplyFloorVisibility()
	{
		UpdateLayoutPreviews();
		if (mPreparedFloor == 13 || mCurrentFloor == 13)
		{
			ConfigManager.PreloadDoodleBrushAsync().Forget();
		}
		foreach (KeyValuePair<int, GameObject> mFloorRoot in mFloorRoots)
		{
			GameObject value = mFloorRoot.Value;
			if (!(value == null))
			{
				bool flag = (mClassSessionActive ? (mFloorRoot.Key == mClassSessionFloor) : (mFloorRoot.Key == 1 || mFloorRoot.Key == mCurrentFloor || mFloorRoot.Key == mPreparedFloor));
				if (value.activeSelf != flag)
				{
					value.SetActive(flag);
				}
			}
		}
	}

	internal void BeginRoomExit()
	{
		if (!IsLeavingRoom)
		{
			IsLeavingRoom = true;
			campusPreview.Release();
			UniTaskCompletionSource<bool> uniTaskCompletionSource = campusArrival;
			campusArrival = null;
			uniTaskCompletionSource?.TrySetResult(result: false);
		}
	}

	internal async UniTask WaitForPreviewExitAsync(CancellationToken token)
	{
		BeginRoomExit();
		double deadline = Time.realtimeSinceStartupAsDouble + 10.0;
		while (campusPreview.HasPendingOperations || pendingLayoutLoads != 0)
		{
			token.ThrowIfCancellationRequested();
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				Debug.LogWarning($"离房等待场景清理超时（查岗预载={campusPreview.HasPendingOperations}，开课布局={pendingLayoutLoads}），继续返回主菜单，迟到的场景仍由原请求回收。");
				break;
			}
			await UniTask.NextFrame(token);
		}
	}

	internal bool TryWaitForCampusArrival(out UniTask<bool> arrival)
	{
		arrival = default;
		if (IsLeavingRoom || mPreparedFloor != 15 || !campusPreview.SceneSubmitted)
		{
			return false;
		}
		if (campusArrival == null)
		{
			campusArrival = new UniTaskCompletionSource<bool>();
		}
		arrival = campusArrival.Task;
		return true;
	}

	internal bool PreviewReady(int floor)
	{
		if (floor == 15 && campusPreview.Ready)
		{
			return !rebuildingLightProbes;
		}
		return false;
	}

	internal bool PreviewFailed(int floor)
	{
		if (floor == 15)
		{
			return campusPreview.Failed;
		}
		return false;
	}

	internal void BeginCampusRide(int sourceFloor)
	{
		if (!IsLeavingRoom && base.isActiveAndEnabled && mVisibilityInitialized && !mClassSessionActive && mCurrentFloor == sourceFloor && sourceFloor != 15 && MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass)
		{
			UpdatePreparedFloor(sourceFloor, 15);
			if (mPreparedFloor == 15)
			{
				campusPreview.BeginRide();
			}
		}
	}

	private void UpdateLayoutPreviews()
	{
		if (!IsLeavingRoom)
		{
			if (VisibleFloor == 15)
			{
				campusPreview.Arrive();
			}
			UpdatePreview(campusPreview, 15, 7057);
			if (campusArrival != null && mPreparedFloor != 15)
			{
				UniTaskCompletionSource<bool> uniTaskCompletionSource = campusArrival;
				campusArrival = null;
				uniTaskCompletionSource.TrySetResult(result: true);
			}
		}
	}

	private void UpdatePreview(LayoutPreview preview, int floor, int unitId)
	{
		if (!mClassSessionActive || mClassSessionFloor != floor)
		{
			if ((mPreparedFloor == floor || mCurrentFloor == floor) && MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass && GetClassroomByFloor(floor) != null)
			{
				preview.Preload(unitId);
			}
			else
			{
				preview.Release();
			}
		}
	}

	internal ClassroomItem FindInterior(Vector3 position)
	{
		if (classroomTransList != null)
		{
			foreach (ClassroomItem classroomTrans in classroomTransList)
			{
				if (classroomTrans != null && classroomTrans.Contains(position))
				{
					return classroomTrans;
				}
			}
		}
		return null;
	}

	public ClassroomItem GetClassroomByFloor(int floor)
	{
		if (floor <= 0 || classroomTransList == null)
		{
			return null;
		}
		for (int i = 0; i < classroomTransList.Count; i++)
		{
			ClassroomItem classroomItem = classroomTransList[i];
			if (classroomItem != null && classroomItem.floorIndex == floor)
			{
				return classroomItem;
			}
		}
		return null;
	}
}
