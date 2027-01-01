using System;
using System.Collections.Generic;
using Cinemachine;
using FMOD;
using FMOD.Studio;
using UnityEngine;

namespace WorstClassEver.Music
{
	[AddComponentMenu("")]
	public sealed class Dance : MonoBehaviour
	{
		private struct AppliedScale
		{
			public Vector3 Base;

			public Vector3 Result;

			public Vector3 Multiplier;

			public Transform PositionParent;

			public Vector3 BasePosition;

			public Vector3 ResultPosition;
		}

		private struct CharacterBeat
		{
			public Transform Grip;

			public Vector3 Multiplier;
		}

		private struct CharacterStrength
		{
			public Transform Root;

			public float Current;

			public float Target;
		}

		private static readonly GameplayProbe BeatSample = new GameplayProbe("Dance.SampleBeat");

		private static readonly GameplayProbe CameraSample = new GameplayProbe("Dance.AttachCamera");

		private static readonly GameplayProbe CharactersSample = new GameplayProbe("Dance.ApplyToCharacters");

		private static readonly GameplayProbe SpeakerSample = new GameplayProbe("Dance.ApplyToSpeaker");

		private const float HeldStudentStrength = 1.45f;

		private const float FadeSeconds = 1f;

		private const float CabinFadeSeconds = 0.7f;

		private static readonly Vector4 NeutralBeat = new Vector4(1f, 1f, 1f, 0f);

		private static Dance active;

		private readonly Dictionary<Transform, CharacterBeat> characterRoots = new Dictionary<Transform, CharacterBeat>();

		private readonly Dictionary<ulong, CharacterStrength> characterStrengths = new Dictionary<ulong, CharacterStrength>();

		private readonly Dictionary<Transform, AppliedScale> scaledRoots = new Dictionary<Transform, AppliedScale>();

		private readonly List<Transform> rootsToRelease = new List<Transform>();

		private GameObject source;

		private PlaygroundBroadcastComponent broadcast;

		private Transform speakerVisual;

		private Vector3 speakerBaseScale;

		private EventInstance music;

		private CinemachineVirtualCamera virtualCamera;

		private int sampledFrame = -1;

		private bool hasSample;

		private Vector4 sampledBeat = NeutralBeat;

		private BusBoardingArea musicCabin;

		private float outsideBeatStrength = 1f;

		private float cameraNodStrength = 1f;

		private Vector4 transitionFrom = NeutralBeat;

		private double transitionStartedAt;

		private bool awaitingPlayback;

		private bool fadingOut;

		private Func<int, Vector4> sampleTimeline;

		private Func<int, Vector4> previewSample;

		private Action releasePreviewMusic;

		private Action cleanupPreview;

		internal static bool IsBusTrickMusicPlaying
		{
			get
			{
				if (active != null && !active.awaitingPlayback && !active.fadingOut)
				{
					PlaygroundBroadcastComponent playgroundBroadcastComponent = active.broadcast;
					if (playgroundBroadcastComponent == null)
					{
						return false;
					}
					return playgroundBroadcastComponent.CurrentMusic == AudioEvents.bgm_FriendsWine;
				}
				return false;
			}
		}

		internal static void Start(PlaygroundBroadcastComponent speaker, EventInstance instance, Func<int, Vector4> sample, BusBoardingArea cabin = null, float outsideStrength = 1f, Transform speakerVisual = null)
		{
			GameObject gameObject = speaker.owner?.gameObject;
			if (!(gameObject == null) && gameObject.activeInHierarchy)
			{
				StartOn(gameObject, speaker, instance, sample, null, null, cabin, outsideStrength, speakerVisual);
			}
		}

		internal static void StartPreview(GameObject model, EventInstance instance, Func<int, Vector4> sample, Action releaseMusic, Action cleanup)
		{
			StartOn(model, null, instance, sample, releaseMusic, cleanup, null, 1f, null);
		}

		private static void StartOn(GameObject model, PlaygroundBroadcastComponent speaker, EventInstance instance, Func<int, Vector4> sample, Action releaseMusic, Action cleanup, BusBoardingArea cabin, float outsideStrength, Transform speakerVisual)
		{
			if (!(active != null) || active.fadingOut || !(active.music.handle == instance.handle))
			{
				Dance dance = active;
				if (dance == null)
				{
					GameObject obj = new GameObject("FriendsWine Beat");
					UnityEngine.Object.DontDestroyOnLoad(obj);
					dance = obj.AddComponent<Dance>();
				}
				dance.ReleasePreview();
				dance.RestoreSpeakerScale();
				dance.speakerVisual = speakerVisual;
				if (speakerVisual != null)
				{
					dance.speakerBaseScale = speakerVisual.localScale;
				}
				dance.source = model;
				dance.broadcast = speaker;
				dance.music = instance;
				dance.sampleTimeline = sample;
				dance.previewSample = null;
				dance.releasePreviewMusic = releaseMusic;
				dance.cleanupPreview = cleanup;
				dance.outsideBeatStrength = Mathf.Clamp01(outsideStrength);
				dance.cameraNodStrength = 1f;
				dance.SetMusicCabin(cabin);
				dance.transitionFrom = dance.sampledBeat;
				dance.transitionStartedAt = Time.unscaledTimeAsDouble;
				dance.awaitingPlayback = true;
				dance.fadingOut = false;
				dance.sampledFrame = -1;
				active = dance;
				dance.AttachCamera();
			}
		}

		internal static void Stop(PlaygroundBroadcastComponent speaker)
		{
			if (active != null && active.broadcast == speaker)
			{
				active.BeginFadeOut(Time.unscaledTimeAsDouble);
			}
		}

		internal static void UpdateMusicCabin(PlaygroundBroadcastComponent speaker, BusBoardingArea cabin)
		{
			if (active != null && active.broadcast == speaker && !active.fadingOut)
			{
				active.SetMusicCabin(cabin);
			}
		}

		private void SetMusicCabin(BusBoardingArea cabin)
		{
			if (!(musicCabin == cabin))
			{
				if (musicCabin != null)
				{
					musicCabin.MusicCabinChanged -= OnMusicCabinChanged;
				}
				musicCabin = cabin;
				characterStrengths.Clear();
				if (musicCabin != null)
				{
					musicCabin.MusicCabinChanged += OnMusicCabinChanged;
				}
			}
		}

		private void OnMusicCabinChanged(ulong uid, bool inside)
		{
			if (!fadingOut && characterStrengths.TryGetValue(uid, out var value))
			{
				value.Target = (inside ? 1f : outsideBeatStrength);
				characterStrengths[uid] = value;
			}
		}

		internal static bool PreviewCurrentBroadcast(Func<int, Vector4> sample)
		{
			if (active == null || active.broadcast == null || active.fadingOut)
			{
				return false;
			}
			active.previewSample = sample;
			active.sampledFrame = -1;
			return true;
		}

		internal static void StopPreview()
		{
			if (!(active == null))
			{
				if (active.broadcast == null)
				{
					active.BeginFadeOut(Time.unscaledTimeAsDouble);
					return;
				}
				active.previewSample = null;
				active.sampledFrame = -1;
			}
		}

		internal static bool TryGetCameraNod(out float nod)
		{
			nod = 0f;
			Dance dance = active;
			if (dance == null || !dance.TrySample(out var beat))
			{
				return false;
			}
			nod = beat.w * dance.cameraNodStrength;
			return true;
		}

		internal static void RestoreBeforeMount(Transform root)
		{
			if (active == null)
			{
				return;
			}
			Transform transform = root;
			while (transform != null)
			{
				if (active.scaledRoots.TryGetValue(transform, out var value))
				{
					Restore(transform, value);
					active.scaledRoots.Remove(transform);
				}
				transform = transform.parent;
			}
		}

		private void LateUpdate()
		{
			UnitManager unitManager = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance : null);
			if (unitManager?.unitsDict == null || !TrySample(out var beat))
			{
				base.enabled = false;
				UnityEngine.Object.Destroy(base.gameObject);
			}
			else
			{
				AttachCamera();
				ApplyToCharacters(unitManager, beat);
				ApplyToSpeaker(beat.y);
			}
		}

		private void ApplyToSpeaker(float heightMultiplier)
		{
			using (SpeakerSample.Auto())
			{
				if (!(speakerVisual == null))
				{
					speakerVisual.localScale = speakerBaseScale * heightMultiplier;
				}
			}
		}

		private bool TrySample(out Vector4 beat)
		{
			using (BeatSample.Auto())
			{
				if (sampledFrame != Time.frameCount)
				{
					hasSample = AdvanceSample(Time.unscaledTimeAsDouble);
					sampledFrame = Time.frameCount;
				}
				beat = sampledBeat;
				return hasSample;
			}
		}

		private bool AdvanceSample(double now)
		{
			if (!fadingOut)
			{
				if (!(source == null) && source.activeInHierarchy && music.isValid() && music.getPlaybackState(out var state) == RESULT.OK && state != PLAYBACK_STATE.STOPPED && state != PLAYBACK_STATE.STOPPING)
				{
					if (broadcast != null && music.getParameterByName("BusRoofBlend", out var _, out var finalvalue) == RESULT.OK)
					{
						cameraNodStrength = Mathf.Lerp(1f, outsideBeatStrength, finalvalue);
					}
					if (state != PLAYBACK_STATE.STARTING && music.getTimelinePosition(out var position) == RESULT.OK)
					{
						if (awaitingPlayback)
						{
							awaitingPlayback = false;
							transitionStartedAt = now;
						}
						Vector4 to = (previewSample ?? sampleTimeline)(position);
						sampledBeat = BlendBeat(transitionFrom, to, now - transitionStartedAt);
					}
					return true;
				}
				BeginFadeOut(now);
			}
			double num = now - transitionStartedAt;
			sampledBeat = BlendBeat(transitionFrom, NeutralBeat, num);
			return num < 1.0;
		}

		private void BeginFadeOut(double now)
		{
			if (!fadingOut)
			{
				transitionFrom = sampledBeat;
				transitionStartedAt = now;
				fadingOut = true;
				sampledFrame = -1;
				music = default;
				RestoreSpeakerScale();
				StopPreviewMusic();
			}
		}

		private void RestoreSpeakerScale()
		{
			if (speakerVisual != null)
			{
				speakerVisual.localScale = speakerBaseScale;
			}
			speakerVisual = null;
		}

		private static Vector4 BlendBeat(Vector4 from, Vector4 to, double elapsed)
		{
			if (elapsed <= 0.0)
			{
				return from;
			}
			if (elapsed >= 1.0)
			{
				return to;
			}
			float num = Mathf.SmoothStep(0f, 1f, (float)elapsed / 1f);
			return new Vector4(from.x * Mathf.Pow(to.x / from.x, num), from.y * Mathf.Pow(to.y / from.y, num), from.z * Mathf.Pow(to.z / from.z, num), Mathf.Lerp(from.w, to.w, num));
		}

		internal static Vector4 Sample(int milliseconds, float bpm, float beatsPerCycle, float phaseOffsetSeconds, Vector2 heightRange, Vector2 widthRange, AnimationCurve heightCurve, AnimationCurve widthCurve, float cameraNodDegrees, bool preserveVolume)
		{
			float num = Mathf.Repeat(((float)milliseconds * 0.001f - phaseOffsetSeconds) * Mathf.Max(1f, bpm) / 60f / Mathf.Max(0.25f, beatsPerCycle), 1f);
			float num2 = EvaluateAxis(heightRange, heightCurve, num);
			float num3 = (preserveVolume ? (1f / Mathf.Sqrt(num2)) : EvaluateAxis(widthRange, widthCurve, num));
			float w = Mathf.Cos(MathF.PI * 2f * num) * Mathf.Max(0f, cameraNodDegrees);
			return new Vector4(num3, num2, num3, w);
		}

		private static float EvaluateAxis(Vector2 range, AnimationCurve curve, float phase)
		{
			if (curve == null || curve.length == 0)
			{
				return 1f;
			}
			float a = Mathf.Max(0.01f, Mathf.Min(range.x, range.y));
			float b = Mathf.Max(a, Mathf.Max(range.x, range.y));
			return Mathf.Lerp(a, b, curve.Evaluate(phase));
		}

		private void AttachCamera()
		{
			using (CameraSample.Auto())
			{
				if (!MonoSingletonT<UnitManager>.IsSingletonActive())
				{
					return;
				}
				CinemachineVirtualCamera cinemachineVirtualCamera = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<CameraComponent>()?.VirtualCamera;
				if (!(virtualCamera == cinemachineVirtualCamera))
				{
					virtualCamera = cinemachineVirtualCamera;
					if (virtualCamera != null && !virtualCamera.TryGetComponent<BeatCameraEffect>(out var _))
					{
						virtualCamera.gameObject.AddComponent<BeatCameraEffect>();
					}
				}
			}
		}

		private void ApplyToCharacters(UnitManager units, Vector3 beatMultiplier)
		{
			Unit local;
			Vector3 heldBeat;
			Vector3 outsideBeat;
			Vector3 outsideHeldBeat;
			float strengthStep;
			using (CharactersSample.Auto())
			{
				local = units.localPlayer;
				Unit unit = local;
				Transform transform = ((unit != null && unit.isActived) ? local.transform : null);
				if (transform != null && !transform.gameObject.activeInHierarchy)
				{
					transform = null;
				}
				characterRoots.Clear();
				heldBeat = GetHeldMultiplier(beatMultiplier);
				outsideBeat = ScaleBeatAmplitude(beatMultiplier, outsideBeatStrength);
				outsideHeldBeat = ScaleBeatAmplitude(heldBeat, outsideBeatStrength);
				strengthStep = (1f - outsideBeatStrength) * Time.unscaledDeltaTime / 0.7f;
				CollectRoster(units.NpcCharacters);
				bool flag = false;
				rootsToRelease.Clear();
				foreach (KeyValuePair<Transform, AppliedScale> scaledRoot in scaledRoots)
				{
					if ((!(transform != null) || !(scaledRoot.Key == transform)) && (scaledRoot.Key == null || !characterRoots.ContainsKey(scaledRoot.Key)))
					{
						flag |= Restore(scaledRoot.Key, scaledRoot.Value);
						rootsToRelease.Add(scaledRoot.Key);
					}
				}
				foreach (Transform item in rootsToRelease)
				{
					scaledRoots.Remove(item);
				}
				foreach (KeyValuePair<Transform, CharacterBeat> characterRoot in characterRoots)
				{
					Transform key = characterRoot.Key;
					CharacterBeat value = characterRoot.Value;
					Vector3 inheritedBeat = GetInheritedBeat(key);
					flag |= ApplyScale(multiplier: new Vector3(value.Multiplier.x / inheritedBeat.x, value.Multiplier.y / inheritedBeat.y, value.Multiplier.z / inheritedBeat.z), root: key, pivot: value.Grip);
				}
				if (transform != null)
				{
					flag |= RestoreLocalSize(local, transform, units);
				}
				if (flag)
				{
					Physics.SyncTransforms();
				}
			}
			void CollectCharacter(Unit unit2)
			{
				if (unit2 != local && unit2.isActived)
				{
					Transform transform2 = unit2.transform;
					if (transform2 != null && transform2.gameObject.activeInHierarchy)
					{
						Transform teacherGrip = GetTeacherGrip(unit2, transform2, units);
						float characterStrength = GetCharacterStrength(unit2, transform2, strengthStep);
						Vector3 multiplier = ((characterStrength != outsideBeatStrength) ? ScaleBeatAmplitude((teacherGrip != null) ? heldBeat : beatMultiplier, characterStrength) : ((teacherGrip != null) ? outsideHeldBeat : outsideBeat));
						characterRoots[transform2] = new CharacterBeat
						{
							Grip = teacherGrip,
							Multiplier = multiplier
						};
					}
				}
			}
			void CollectRoster(List<Unit> roster)
			{
				foreach (Unit item2 in roster)
				{
					CollectCharacter(item2);
				}
				foreach (Unit player in units.playerList)
				{
					if (!player.IsStudent && !player.IsTeacher)
					{
						CollectCharacter(player);
					}
				}
			}
		}

		private float GetCharacterStrength(Unit unit, Transform root, float strengthStep)
		{
			if (musicCabin == null)
			{
				return 1f;
			}
			if (!characterStrengths.TryGetValue(unit.UID, out var value) || value.Root != root)
			{
				float num = (musicCabin.IsUnitOutsideMusicCabin(unit) ? outsideBeatStrength : 1f);
				characterStrengths[unit.UID] = new CharacterStrength
				{
					Root = root,
					Current = num,
					Target = num
				};
				return num;
			}
			if (value.Current != value.Target)
			{
				value.Current = Mathf.MoveTowards(value.Current, value.Target, strengthStep);
				characterStrengths[unit.UID] = value;
			}
			return value.Current;
		}

		private bool RestoreLocalSize(Unit local, Transform root, UnitManager units)
		{
			Vector3 a = Vector3.one;
			bool flag = false;
			Transform parent = root.parent;
			while (parent != null)
			{
				if (scaledRoots.TryGetValue(parent, out var value))
				{
					a = Vector3.Scale(a, value.Multiplier);
					flag = true;
				}
				parent = parent.parent;
			}
			if (!flag)
			{
				if (scaledRoots.Remove(root, out var value2))
				{
					return Restore(root, value2);
				}
				return false;
			}
			return ApplyScale(multiplier: new Vector3(1f / a.x, 1f / a.y, 1f / a.z), root: root, pivot: GetTeacherGrip(local, root, units) ?? root.parent);
		}

		private bool ApplyScale(Transform root, Transform pivot, Vector3 multiplier)
		{
			Vector3 localScale = root.localScale;
			Vector3 vector = ((scaledRoots.TryGetValue(root, out var value) && localScale.Equals(value.Result)) ? value.Base : localScale);
			Vector3 vector2 = Vector3.Scale(vector, multiplier);
			bool num = !localScale.Equals(vector2);
			if (num)
			{
				root.localScale = vector2;
			}
			AppliedScale applied = new AppliedScale
			{
				Base = vector,
				Result = vector2,
				Multiplier = multiplier
			};
			bool result = num | ((pivot != null) ? ApplyGripOffset(root, pivot, multiplier, value, ref applied) : RestorePosition(root, value));
			scaledRoots[root] = applied;
			return result;
		}

		private static Vector3 ScaleBeatAmplitude(Vector3 multiplier, float strength)
		{
			if (strength == 1f)
			{
				return multiplier;
			}
			Vector3 vector = Vector3.Lerp(Vector3.one, multiplier, strength);
			float num = Mathf.Sqrt(Mathf.Lerp(1f, multiplier.x * multiplier.y * multiplier.z, strength) / (vector.x * vector.y * vector.z));
			return new Vector3(vector.x * num, vector.y, vector.z * num);
		}

		private static Vector3 GetHeldMultiplier(Vector3 multiplier)
		{
			return new Vector3(Mathf.Pow(multiplier.x, 1.45f), Mathf.Pow(multiplier.y, 1.45f), Mathf.Pow(multiplier.z, 1.45f));
		}

		private static Transform GetTeacherGrip(Unit student, Transform root, UnitManager units)
		{
			if (!student.IsStudent || root.parent == null)
			{
				return null;
			}
			MountingPointDataNet mountingPointDataNet = student.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
			if (!mountingPointDataNet.HaveValue || mountingPointDataNet.MountingUID == 0L || mountingPointDataNet.MountingPoint != EUnitPartType.Part1 || !mountingPointDataNet.IsKinematic || !mountingPointDataNet.IsTrigger)
			{
				return null;
			}
			Unit unitByUID = units.GetUnitByUID(mountingPointDataNet.MountingUID);
			if (unitByUID == null || !unitByUID.IsTeacher)
			{
				return null;
			}
			Transform partRoot = unitByUID.GetPartRoot(EUnitPartType.Part1);
			if (root.parent != partRoot)
			{
				return null;
			}
			return unitByUID.GetPartRoot(EUnitPartType.HandPosition_L) ?? partRoot;
		}

		private static bool ApplyGripOffset(Transform root, Transform grip, Vector3 multiplier, AppliedScale previous, ref AppliedScale applied)
		{
			Transform parent = root.parent;
			Vector3 localPosition = root.localPosition;
			Vector3 vector = ((parent == previous.PositionParent && localPosition.Equals(previous.ResultPosition)) ? previous.BasePosition : localPosition);
			Vector3 vector2 = parent.InverseTransformPoint(grip.position);
			Quaternion localRotation = root.localRotation;
			Vector3 a = Quaternion.Inverse(localRotation) * (vector - vector2);
			Vector3 vector3 = vector2 + localRotation * Vector3.Scale(a, multiplier);
			applied.PositionParent = parent;
			applied.BasePosition = vector;
			applied.ResultPosition = vector3;
			if (localPosition.Equals(vector3))
			{
				return false;
			}
			root.localPosition = vector3;
			return true;
		}

		private Vector3 GetInheritedBeat(Transform root)
		{
			Transform parent = root.parent;
			while (parent != null)
			{
				if (characterRoots.TryGetValue(parent, out var value))
				{
					return value.Multiplier;
				}
				parent = parent.parent;
			}
			return Vector3.one;
		}

		private void OnDisable()
		{
			RestoreSpeakerScale();
			bool flag = false;
			foreach (KeyValuePair<Transform, AppliedScale> scaledRoot in scaledRoots)
			{
				flag |= Restore(scaledRoot.Key, scaledRoot.Value);
			}
			scaledRoots.Clear();
			characterRoots.Clear();
			SetMusicCabin(null);
			rootsToRelease.Clear();
			if (flag)
			{
				Physics.SyncTransforms();
			}
			if (active == this)
			{
				active = null;
			}
			ReleasePreview();
			sampleTimeline = null;
			previewSample = null;
			source = null;
			broadcast = null;
			music = default;
			virtualCamera = null;
		}

		private void StopPreviewMusic()
		{
			Action action = releasePreviewMusic;
			releasePreviewMusic = null;
			action?.Invoke();
		}

		private void ReleasePreview()
		{
			Action action = cleanupPreview;
			cleanupPreview = null;
			try
			{
				StopPreviewMusic();
			}
			finally
			{
				action?.Invoke();
			}
		}

		private static bool Restore(Transform root, AppliedScale scale)
		{
			if (root == null)
			{
				return false;
			}
			bool result = RestorePosition(root, scale);
			if (root.localScale.Equals(scale.Result) && !scale.Base.Equals(scale.Result))
			{
				root.localScale = scale.Base;
				result = true;
			}
			return result;
		}

		private static bool RestorePosition(Transform root, AppliedScale applied)
		{
			if (applied.PositionParent == null || root.parent != applied.PositionParent || !root.localPosition.Equals(applied.ResultPosition) || applied.BasePosition.Equals(applied.ResultPosition))
			{
				return false;
			}
			root.localPosition = applied.BasePosition;
			return true;
		}
	}
}
