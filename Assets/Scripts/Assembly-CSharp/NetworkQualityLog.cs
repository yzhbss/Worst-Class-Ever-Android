using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using FMOD;
using FMODUnity;
using Mirror;
using Unity.Profiling;
using Unity.Sync.Relay.Transport;
using Unity.Sync.Relay.Transport.Mirror;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using cfg;

public sealed class NetworkQualityLog : MonoBehaviour
{
	internal enum UpdatePhase
	{
		Update = 0,
		Fixed = 1,
		Late = 2,
		Traffic = 3
	}

	internal readonly struct HostUpdateTimer : IDisposable
	{
		private readonly long start;

		private readonly UpdatePhase phase;

		internal HostUpdateTimer(UpdatePhase phase)
		{
			this.phase = phase;
			start = ((sHostRecorder == null) ? 0 : Stopwatch.GetTimestamp());
		}

		public void Dispose()
		{
			if (start != 0L)
			{
				sHostRecorder?.AddTime(phase, Stopwatch.GetTimestamp() - start);
			}
		}
	}

	[Serializable]
	private struct CampusPathFrame
	{
		public int frame;

		public int requests;

		public int failures;

		public int deferred;

		public int blocked;

		public int queryUs;
	}

	[Serializable]
	private sealed class CampusSample
	{
		public float commitFreeMB;

		public CampusHitch[] hitches;

		public int firstFrame;

		public int[] intervalUs;

		public int[] avoidanceUs;

		public CampusPathFrame[] pathFrames;

		public int frames;

		public int fixedSteps;

		public int remotePlayers;

		public float elapsedSeconds;

		public float updateMs;

		public float fixedMs;

		public float lateMs;

		public Timing gameplayMs;

		public float mainThreadMs;

		public float renderThreadMs;

		public float physicsMs;

		public float gpuMs;

		public float presentWaitMs;

		public float navMeshMs;

		public float crowdPathfindingMs;

		public float crowdAvoidanceMs;

		public float trafficMs;

		public float cameraMs;

		public float networkLoopMs;

		public float gameObjects;

		public float drawCalls;

		public float triangles;

		public float gcAllocBytes;

		public float managedMB;

		public float allocatedMB;

		public int collections;

		public int units;

		public int students;

		public int cars;

		public int shelfGoods;

		public int liveGoods;

		public int bags;

		public int looseBags;

		public int dynamicBodies;

		public int awakeBodies;

		public int effects;

		public int audioChannels;

		public bool focused;
	}

	[Serializable]
	private struct CampusHitch
	{
		public CampusPathFrame npc;

		public float gpuMs;

		public float renderMs;

		public float networkLogMs;

		public string utc;

		public string window;

		public bool focused;

		public float intervalMs;

		public float commitFreeMB;

		public float mainMs;

		public float playerLoopMs;

		public float editorLoopMs;

		public float refreshMs;

		public float gcMs;

		public float shaderCompileMs;

		public float shaderCreateMs;

		public float renderWaitMs;

		public float presentWaitMs;

		public float physicsMs;

		public float navigationMs;

		public float networkMs;

		public float mainCpuMs;

		public float sampleSpanMs;

		public float gameplayMs;

		public float cameraMs;

		public float trafficMs;

		public float pathfindingMs;

		public float avoidanceMs;

		public float sceneLoadMs;
	}

	private struct Counter : IDisposable
	{
		private ProfilerRecorder recorder;

		private double sum;

		private int samples;

		internal float LastMs
		{
			get
			{
				if (!recorder.Valid || recorder.Count <= 0)
				{
					return -1f;
				}
				return (float)recorder.LastValue * 1E-06f;
			}
		}

		internal Counter(ProfilerCategory category, string name)
		{
			recorder = ProfilerRecorder.StartNew(category, name);
			sum = 0.0;
			samples = 0;
		}

		internal void Read()
		{
			if (recorder.Valid && recorder.Count != 0)
			{
				sum += recorder.LastValue;
				samples++;
			}
		}

		internal float Take(double scale = 1.0, bool requirePositive = false)
		{
			float result = ((samples == 0 || (requirePositive && sum <= 0.0)) ? (-1f) : ((float)(scale * sum / (double)samples)));
			sum = 0.0;
			samples = 0;
			return result;
		}

		public void Dispose()
		{
			if (recorder.Valid)
			{
				recorder.Dispose();
			}
		}
	}

	private sealed class CampusRecorder : IDisposable
	{
		private const double NsToMs = 1E-06;

		private Counter main = new Counter(ProfilerCategory.Internal, "Main Thread");

		private Counter render = new Counter(ProfilerCategory.Internal, "Render Thread");

		private Counter renderFrame = new Counter(ProfilerCategory.Render, "CPU Render Thread Frame Time");

		private Counter network = new Counter(new ProfilerCategory("Other"), "NetworkLoop");

		private Counter objects = new Counter(ProfilerCategory.Memory, "Game Object Count");

		private Counter physics = new Counter(ProfilerCategory.Physics, "Physics.Simulate");

		private Counter navMesh = new Counter(ProfilerCategory.Ai, "NavMeshManager");

		private Counter paths = new Counter(ProfilerCategory.Ai, "Crowd.Pathfinding");

		private Counter avoidance = new Counter(ProfilerCategory.Ai, "Crowd.Avoidance");

		private Counter gpu = new Counter(ProfilerCategory.Render, "GPU Frame Time");

		private Counter wait = new Counter(ProfilerCategory.Render, "Gfx.WaitForPresentOnGfxThread");

		private Counter draws = new Counter(ProfilerCategory.Render, "Draw Calls Count");

		private Counter triangles = new Counter(ProfilerCategory.Render, "Triangles Count");

		private Counter allocations = new Counter(ProfilerCategory.Memory, "GC Allocated In Frame");

		private readonly List<float> gameplay = new List<float>(640);

		private long updateTicks;

		private long fixedTicks;

		private long lateTicks;

		private long frameTicks;

		private long trafficTicks;

		private int fixedSteps;

		private float lastElapsed;

		private int lastCollection = GC.CollectionCount(0);

		private long cameraStart;

		private long cameraTicks;

		private Counter playerLoop = new Counter(new ProfilerCategory("PlayerLoop"), "PlayerLoop");

		private Counter editorLoop = new Counter(ProfilerCategory.Internal, "EditorLoop");

		private Counter refresh = new Counter(new ProfilerCategory("Other"), "AssetDatabase.Refresh");

		private Counter gc = new Counter(new ProfilerCategory("GC"), "GC.Collect");

		private Counter compile = new Counter(ProfilerCategory.Render, "Shader.CompileGPUProgram");

		private Counter create = new Counter(ProfilerCategory.Render, "Shader.CreateGPUProgram");

		private Counter renderWait = new Counter(ProfilerCategory.Render, "Gfx.WaitForRenderThread");

		private Counter sceneLoad = new Counter(new ProfilerCategory("Loading"), "SceneManager.LoadSceneAsyncInto");

		private readonly List<CampusHitch> hitches = new List<CampusHitch>(16);

		private long previousGameplayTicks = -1L;

		private long previousCameraTicks;

		private long previousTrafficTicks;

		private long frameTrafficTicks;

		internal CampusPathFrame current;

		internal long pathTicks;

		internal float previousLogMs = -1f;

		private CampusPathFrame previous;

		private readonly List<CampusPathFrame> pathFrames = new List<CampusPathFrame>(64);

		private readonly List<int> intervals = new List<int>(640);

		private readonly List<int> avoidanceTimes = new List<int>(640);

		private int firstFrame;

		private int slowFrames;

		private bool captureRecoveryFrame;

		private CampusHitch firstSlow;

		private CampusHitch secondSlow;

		private long lastCpu = -1L;

		private long lastSample;

		private float mainCpuMs = -1f;

		private float sampleSpanMs = -1f;

		[DllImport("kernel32.dll")]
		private static extern bool GetThreadTimes(IntPtr thread, out long created, out long exited, out long kernel, out long user);

		private void SampleThreadTime()
		{
			long timestamp = Stopwatch.GetTimestamp();
			long num = (GetThreadTimes(new IntPtr(-2), out var _, out var _, out var kernel, out var user) ? (kernel + user) : (-1));
			mainCpuMs = ((lastCpu >= 0 && num >= lastCpu) ? ((float)(num - lastCpu) * 0.0001f) : (-1f));
			sampleSpanMs = ((lastSample > 0) ? ((float)((double)(timestamp - lastSample) * 1000.0 / (double)Stopwatch.Frequency)) : (-1f));
			lastCpu = num;
			lastSample = timestamp;
		}

		private void RecordFrame(float intervalMs)
		{
			if (intervals.Count == 0)
			{
				firstFrame = previous.frame;
			}
			intervals.Add(Mathf.RoundToInt(intervalMs * 1000f));
			float lastMs = avoidance.LastMs;
			avoidanceTimes.Add((lastMs < 0f) ? (-1) : Mathf.RoundToInt(lastMs * 1000f));
			if ((previous.requests | previous.failures | previous.deferred | previous.blocked) != 0)
			{
				pathFrames.Add(previous);
			}
			bool flag = captureRecoveryFrame;
			captureRecoveryFrame = intervalMs > 150f;
			if (intervalMs <= 33.333332f)
			{
				if (flag)
				{
					hitches.Add(CaptureHitch(intervalMs));
				}
				slowFrames = 0;
				return;
			}
			CampusHitch item = CaptureHitch(intervalMs);
			if (slowFrames < 2 && intervalMs < 66.666664f)
			{
				if (slowFrames++ == 0)
				{
					firstSlow = item;
				}
				else
				{
					secondSlow = item;
				}
				return;
			}
			int num = slowFrames;
			if (num == 1 || num == 2)
			{
				hitches.Add(firstSlow);
			}
			if (slowFrames == 2)
			{
				hitches.Add(secondSlow);
			}
			slowFrames = 3;
			hitches.Add(item);
		}

		private CampusHitch CaptureHitch(float intervalMs)
		{
			double num = 1000.0 / (double)Stopwatch.Frequency;
			CampusHitch result = new CampusHitch
			{
				npc = previous,
				networkLogMs = previousLogMs,
				mainCpuMs = mainCpuMs,
				sampleSpanMs = sampleSpanMs,
				renderMs = ((render.LastMs > 0f) ? render.LastMs : renderFrame.LastMs)
			};
			float lastMs = gpu.LastMs;
			result.gpuMs = ((lastMs > 0f && lastMs < 1000000f) ? gpu.LastMs : (-1f));
			result.utc = DateTime.UtcNow.ToString("O");
			result.window = FocusedWindowName();
			result.focused = Application.isFocused;
			result.intervalMs = intervalMs;
			result.commitFreeMB = CommitFreeMB();
			result.mainMs = main.LastMs;
			result.playerLoopMs = playerLoop.LastMs;
			result.editorLoopMs = editorLoop.LastMs;
			result.refreshMs = refresh.LastMs;
			result.gcMs = gc.LastMs;
			result.shaderCompileMs = compile.LastMs;
			result.shaderCreateMs = create.LastMs;
			result.renderWaitMs = renderWait.LastMs;
			result.presentWaitMs = wait.LastMs;
			result.physicsMs = physics.LastMs;
			result.navigationMs = navMesh.LastMs;
			result.networkMs = network.LastMs;
			result.pathfindingMs = paths.LastMs;
			result.avoidanceMs = avoidance.LastMs;
			result.sceneLoadMs = sceneLoad.LastMs;
			result.gameplayMs = ((previousGameplayTicks < 0) ? (-1f) : ((float)((double)previousGameplayTicks * num)));
			result.trafficMs = ((previousGameplayTicks < 0) ? (-1f) : ((float)((double)previousTrafficTicks * num)));
			result.cameraMs = ((previousGameplayTicks < 0) ? (-1f) : ((float)((double)previousCameraTicks * num)));
			return result;
		}

		internal CampusRecorder()
		{
			RenderPipelineManager.beginContextRendering += BeginRender;
			RenderPipelineManager.endContextRendering += EndRender;
		}

		private void BeginRender(ScriptableRenderContext context, List<Camera> cameras)
		{
			cameraStart = 0L;
			if (previousGameplayTicks < 0)
			{
				return;
			}
			foreach (Camera camera in cameras)
			{
				if (!(camera == null) && camera.cameraType == CameraType.Game)
				{
					cameraStart = Stopwatch.GetTimestamp();
					break;
				}
			}
		}

		private void EndRender(ScriptableRenderContext context, List<Camera> cameras)
		{
			if (cameraStart != 0L)
			{
				long num = Stopwatch.GetTimestamp() - cameraStart;
				cameraTicks += num;
				previousCameraTicks += num;
				cameraStart = 0L;
			}
		}

		internal void AddTime(UpdatePhase phase, long ticks)
		{
			if (phase == UpdatePhase.Traffic)
			{
				trafficTicks += ticks;
				frameTrafficTicks += ticks;
				return;
			}
			frameTicks += ticks;
			switch (phase)
			{
			case UpdatePhase.Update:
				updateTicks += ticks;
				break;
			case UpdatePhase.Fixed:
				fixedTicks += ticks;
				fixedSteps++;
				break;
			case UpdatePhase.Late:
				lateTicks += ticks;
				break;
			}
		}

		internal void Sample(bool preparing)
		{
			SampleThreadTime();
			if (preparing)
			{
				current = default;
				pathTicks = (frameTicks = (frameTrafficTicks = (trafficTicks = 0L)));
				updateTicks = (fixedTicks = (lateTicks = (fixedSteps = 0)));
				lastCollection = GC.CollectionCount(0);
				return;
			}
			if (previousGameplayTicks >= 0)
			{
				RecordFrame(Time.unscaledDeltaTime * 1000f);
			}
			previous = current;
			previous.frame = Time.frameCount;
			previous.queryUs = (int)((double)pathTicks * 1000000.0 / (double)Stopwatch.Frequency);
			current = default;
			pathTicks = 0L;
			previousGameplayTicks = frameTicks;
			previousCameraTicks = 0L;
			previousTrafficTicks = frameTrafficTicks;
			frameTrafficTicks = 0L;
			lastElapsed = (float)MonoSingletonT<ClassroomManager>.Instance.PhaseElapsedSeconds;
			main.Read();
			renderFrame.Read();
			network.Read();
			objects.Read();
			render.Read();
			physics.Read();
			navMesh.Read();
			paths.Read();
			avoidance.Read();
			gpu.Read();
			wait.Read();
			draws.Read();
			triangles.Read();
			allocations.Read();
			gameplay.Add((float)((double)frameTicks * 1000.0 / (double)Stopwatch.Frequency));
			frameTicks = 0L;
		}

		internal CampusSample Take()
		{
			int count = gameplay.Count;
			if (count == 0)
			{
				return null;
			}
			int num = GC.CollectionCount(0);
			double num2 = 1000.0 / (double)Stopwatch.Frequency / (double)count;
			float num3 = render.Take(1E-06, requirePositive: true);
			float num4 = renderFrame.Take(1E-06, requirePositive: true);
			CampusSample campusSample = new CampusSample
			{
				commitFreeMB = CommitFreeMB(),
				hitches = ((hitches.Count > 0) ? hitches.ToArray() : null),
				firstFrame = firstFrame,
				intervalUs = intervals.ToArray(),
				avoidanceUs = avoidanceTimes.ToArray(),
				pathFrames = pathFrames.ToArray(),
				frames = count,
				elapsedSeconds = lastElapsed,
				focused = Application.isFocused,
				gameplayMs = Timing.Measure(gameplay),
				fixedSteps = fixedSteps,
				updateMs = (float)((double)updateTicks * num2),
				fixedMs = (float)((double)fixedTicks * num2),
				lateMs = (float)((double)lateTicks * num2),
				mainThreadMs = main.Take(1E-06, requirePositive: true),
				renderThreadMs = ((num3 >= 0f) ? num3 : num4),
				cameraMs = ((cameraTicks > 0) ? ((float)((double)cameraTicks * num2)) : (-1f)),
				networkLoopMs = network.Take(1E-06, requirePositive: true),
				gameObjects = objects.Take(1.0, requirePositive: true),
				physicsMs = physics.Take(1E-06),
				navMeshMs = navMesh.Take(1E-06),
				crowdPathfindingMs = paths.Take(1E-06),
				crowdAvoidanceMs = avoidance.Take(1E-06),
				trafficMs = (float)((double)trafficTicks * num2),
				gpuMs = gpu.Take(1E-06, requirePositive: true),
				presentWaitMs = wait.Take(1E-06),
				drawCalls = draws.Take(),
				triangles = triangles.Take(),
				gcAllocBytes = allocations.Take(),
				collections = num - lastCollection,
				managedMB = (float)GC.GetTotalMemory(forceFullCollection: false) / 1048576f,
				allocatedMB = (float)Profiler.GetTotalAllocatedMemoryLong() / 1048576f,
				effects = SingletonT<FxManager>.Instance.spawnedFxList.Count,
				audioChannels = -1
			};
			foreach (NetworkConnectionToClient value in NetworkServer.connections.Values)
			{
				if (value != NetworkServer.localConnection && value.isReady)
				{
					campusSample.remotePlayers++;
				}
			}
			if (RuntimeManager.IsInitialized && RuntimeManager.CoreSystem.getChannelsPlaying(out var channels) == RESULT.OK)
			{
				campusSample.audioChannels = channels;
			}
			hitches.Clear();
			intervals.Clear();
			avoidanceTimes.Clear();
			pathFrames.Clear();
			lastCollection = num;
			cameraTicks = (trafficTicks = (updateTicks = (fixedTicks = (lateTicks = (fixedSteps = 0)))));
			if (MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				CountUnits(campusSample);
			}
			return campusSample;
		}

		private static void CountUnits(CampusSample sample)
		{
			UnitManager instance = MonoSingletonT<UnitManager>.Instance;
			sample.units = instance.unitsDict.Count;
			foreach (Unit value in instance.unitsDict.Values)
			{
				if (!value.isActived || value.backNextFrame)
				{
					continue;
				}
				if (value.UnitSubType == EUnitSubType.Student_NPC)
				{
					sample.students++;
				}
				if (value.GetComponent<CampusCarComponent>() != null)
				{
					sample.cars++;
				}
				CampusShelfComponent component = value.GetComponent<CampusShelfComponent>();
				if (component != null)
				{
					sample.shelfGoods += component.DisplayedGoods;
					sample.liveGoods += component.LiveGoods;
				}
				if (value.UnitSubType == EUnitSubType.Backpack)
				{
					sample.bags++;
					RoleData data = value.GetData<RoleData>();
					if (data != null && data.NetData.MountingPointNet.MountingUID == 0)
					{
						sample.looseBags++;
					}
				}
				Rigidbody rigidbody = value.GetComponent<ForceComponent>()?.rigidBody;
				if (!(rigidbody == null) && !rigidbody.isKinematic)
				{
					sample.dynamicBodies++;
					if (!rigidbody.IsSleeping())
					{
						sample.awakeBodies++;
					}
				}
			}
		}

		public void Dispose()
		{
			playerLoop.Dispose();
			editorLoop.Dispose();
			refresh.Dispose();
			gc.Dispose();
			compile.Dispose();
			create.Dispose();
			renderWait.Dispose();
			sceneLoad.Dispose();
			main.Dispose();
			renderFrame.Dispose();
			RenderPipelineManager.beginContextRendering -= BeginRender;
			RenderPipelineManager.endContextRendering -= EndRender;
			network.Dispose();
			objects.Dispose();
			render.Dispose();
			physics.Dispose();
			navMesh.Dispose();
			paths.Dispose();
			avoidance.Dispose();
			gpu.Dispose();
			wait.Dispose();
			draws.Dispose();
			triangles.Dispose();
			allocations.Dispose();
		}
	}

	public enum Level
	{
		[InspectorName("关")]
		Off = 0,
		[InspectorName("基础")]
		Basic = 1,
		[InspectorName("详细")]
		Detailed = 2
	}

	[Serializable]
	private struct CleaningComparisonEvent
	{
		public string utc;

		public string source;

		public string focusedWindow;

		public bool gameFocused;

		public int cancelled;
	}

	[Serializable]
	private sealed class HudSample
	{
		public string utc;

		public string role;

		public string route;

		public string classroomState;

		public int floor = -1;

		public int hostTickRate;

		public string focusedWindow;

		public bool gameFocused;

		public double fps;

		public double fpsLow1Percent5s;

		public double fpsLow1Percent60s;

		public double framePeakSinceLastSampleMs;

		public double framePeak60sMs;

		public double rttMs;

		public double latestRttMs;

		public double rttP50_30sMs;

		public double rttP95_30sMs;

		public double rttP99_30sMs;

		public double rttP95_60sMs;

		public double rttP99_60sMs;

		public double rttPeak60sMs;

		public double rttJitter30sMs;

		public double lastReplyAgeMs;

		public double snapshotBufferMs;

		public double remotePlayerRenderBufferMs;

		public double relayRttMs = -1.0;

		public double relayOldestPendingMs = -1.0;

		public int relayReliableResends = -1;

		public int relayPendingSegments = -1;

		public int relayPeakPendingSegments = -1;
	}

	[Serializable]
	private struct NpcPoseTierCounts
	{
		public int bodyNear;

		public int bodyFar;

		public int headNear;

		public int headFar;
	}

	[Serializable]
	private struct NpcPoseRates
	{
		public float nearDistanceMeters;

		public int bodyNearHz;

		public int bodyFarHz;

		public int headNearHz;

		public int headFarHz;
	}

	[Serializable]
	private struct NpcHeadSyncCounts
	{
		public int unreliable;

		public int reliableSettled;

		public int reliableInitialOrForced;

		public int deferred;
	}

	[Serializable]
	private sealed class Summary
	{
		public string utc;

		public string role;

		public string route;

		public int schemaVersion = 5;

		public uint protocolVersion;

		public int playerPoseRateHz = 15;

		public int flightPoseRateHz = 30;

		public float playerPositionThreshold = 0.1f;

		public float playerRotationThreshold = 2f;

		public float npcPositionThreshold = 0.15f;

		public float npcRotationThreshold = 6f;

		public NpcHeadSyncCounts npcHeadSync;

		public NpcPoseTierCounts npcPoseTiers;

		public NpcPoseRates npcPoseRates;

		public int hostTickRate;

		public int configuredTickRate;

		public int clientSendRate;

		public bool final;

		public bool detailed;

		public float windowSeconds;

		public float fps;

		public float latestRttMs;

		public float hudRttMs;

		public float lastPongAgeMs;

		public float rttJitterMs;

		public float snapshotBufferMs;

		public float remotePlayerRenderBufferMs;

		public float probeTimeoutPct;

		public float txKiBPerSecond;

		public float rxKiBPerSecond;

		public long txMessages;

		public long rxMessages;

		public long txBytes;

		public long rxBytes;

		public long txUnreliableMessages;

		public long rxUnreliableMessages;

		public int probesSent;

		public int probesAnswered;

		public int probesTimedOut;

		public int probesPending;

		public int lateOrUnmatchedPongs;

		public Timing frameMs;

		public Timing rawRttMs;

		public CampusSample[] campusHost;

		public string maxFrameAtUtc;

		public string maxRttAtUtc;

		public string maxRttProbeSentAtUtc;

		public bool hasUtpReliableQueue;

		public RelayReliableQueueDiagnostics utpReliableQueue;

		public List<ClassroomLayoutSample> classroomLayout = new List<ClassroomLayoutSample>();

		public List<ClassroomDrawerSpawnSample> classroomDrawerSpawns = new List<ClassroomDrawerSpawnSample>();

		public List<CleaningComparisonEvent> cleaningTaskCancels;

		public List<CleaningComparisonEvent> cleaningControlClicks;

		public List<StudentNpcSpawnSample> studentNpcSpawns = new List<StudentNpcSpawnSample>();

		public List<GenericUnitSpawnSample> genericUnitSpawns = new List<GenericUnitSpawnSample>();

		public List<ConveyorItemSpawnSample> conveyorItemSpawns = new List<ConveyorItemSpawnSample>();

		public PoseSample[] pose;

		public string scene;

		public string classroomState;

		public int floor;

		public long unattributedTxBytes;

		public long unattributedRxBytes;

		public MessageTraffic[] messageTraffic;

		public BatchTraffic[] mirrorBatches;

		public ItemPoseSendSample[] itemPoseSends;
	}

	[Serializable]
	private struct Timing
	{
		public int count;

		public float p50;

		public float p95;

		public float max;

		public static Timing Measure(List<float> values)
		{
			int num = values.Count;
			if (num == 0)
			{
				return new Timing
				{
					p50 = -1f,
					p95 = -1f,
					max = -1f
				};
			}
			values.Sort();
			Timing result = new Timing
			{
				count = num,
				p50 = values[(num - 1) / 2],
				p95 = values[(int)Math.Ceiling((double)num * 0.95) - 1],
				max = values[num - 1]
			};
			values.Clear();
			return result;
		}
	}

	[Serializable]
	private sealed class PoseSample
	{
		public int player;

		public int entity;

		public string stream;

		public string direction;

		public long messages;

		public long unreliable;

		public long unique;

		public long bytes;

		public long finalized;

		public long missing;

		public long reordered;

		public long duplicates;

		public long tooOld;

		public float hz;

		public float lossEstimatePct;

		public Timing spacingMs;
	}

	private sealed class PoseStream
	{
		private const int ReorderWindow = 64;

		private readonly int mEntity;

		private readonly string mKind;

		private readonly bool mOutgoing;

		private readonly List<float> mSpacingMs = new List<float>();

		private PoseSample mSample = new PoseSample();

		private uint mEpoch;

		private uint mNewest;

		private int mWidth;

		private ulong mSeen;

		private double mLastArrival = -1.0;

		public PoseStream(int entity, string kind, bool outgoing)
		{
			bool flag = outgoing;
			mEntity = entity;
			mKind = kind;
			mOutgoing = flag;
		}

		public void Observe(uint epoch, uint sequence, NetworkDiagnostics.MessageInfo info, int bytes, double now)
		{
			mSample.messages += info.count;
			mSample.bytes += (long)bytes * (long)info.count;
			if (info.channel == 1)
			{
				mSample.unreliable += info.count;
			}
			if (mWidth == 0 || epoch != mEpoch)
			{
				if (epoch != mEpoch && mEpoch != 0 && (int)(epoch - mEpoch) <= 0)
				{
					mSample.tooOld++;
					return;
				}
				Finish();
				mEpoch = epoch;
				mNewest = sequence;
				mSeen = 1uL;
				mWidth = 1;
				mLastArrival = -1.0;
				ObserveNew(now);
				return;
			}
			int num = (int)(sequence - mNewest);
			if (num > 0)
			{
				long num2 = (long)mWidth + (long)num;
				long num3 = Math.Max(0L, num2 - 64);
				int num4 = (int)Math.Min(num3, mWidth);
				if (!mOutgoing && num4 > 0)
				{
					CountFinalized(num3, mSeen >> mWidth - num4);
				}
				mSeen = ((num >= 64) ? 1 : ((mSeen << num) | 1));
				mWidth = (int)Math.Min(64L, num2);
				mNewest = sequence;
				ObserveNew(now);
			}
			else
			{
				if (mOutgoing)
				{
					return;
				}
				long num5 = -num;
				if (num5 >= mWidth)
				{
					mSample.tooOld++;
					return;
				}
				ulong num6 = (ulong)(1L << (int)num5);
				if ((mSeen & num6) != 0L)
				{
					mSample.duplicates++;
					return;
				}
				mSeen |= num6;
				mSample.reordered++;
				mSample.unique++;
			}
		}

		private void ObserveNew(double now)
		{
			mSample.unique++;
			if (mLastArrival >= 0.0)
			{
				mSpacingMs.Add((float)((now - mLastArrival) * 1000.0));
			}
			mLastArrival = now;
		}

		public void Finish()
		{
			if (!mOutgoing)
			{
				CountFinalized(mWidth, mSeen);
			}
			mWidth = 0;
			mSeen = 0uL;
		}

		public void FinishIfInactive(double now)
		{
			if (mWidth > 0 && now - mLastArrival >= 5.0)
			{
				Finish();
			}
		}

		private void CountFinalized(long count, ulong bits)
		{
			mSample.finalized += count;
			long num = 0L;
			while (bits != 0L)
			{
				bits &= bits - 1;
				num++;
			}
			mSample.missing += count - num;
		}

		public PoseSample TakeSample(double seconds)
		{
			PoseSample poseSample = mSample;
			poseSample.entity = mEntity;
			string text = mKind;
			poseSample.player = ((text == "body" || text == "head") ? mEntity : 0);
			poseSample.stream = mKind;
			poseSample.direction = (mOutgoing ? "tx" : "rx");
			poseSample.hz = (float)((double)poseSample.unique / seconds);
			poseSample.lossEstimatePct = Percent(poseSample.missing, poseSample.finalized);
			poseSample.spacingMs = Timing.Measure(mSpacingMs);
			mSample = new PoseSample();
			return poseSample;
		}
	}

	private enum UnitKind
	{
		None = 0,
		Player = 1,
		Npc = 2,
		SceneAuto = 3,
		SceneMarked = 4,
		ConveyorOrigin = 5,
		Throw = 6,
		OtherUnit = 7,
		UnknownUnit = 8
	}

	private enum PoseActivity
	{
		First = 0,
		Unchanged = 1,
		PositionChanged = 2,
		RotationOnly = 3,
		Older = 4
	}

	[Serializable]
	private struct GenericUnitSpawnSample
	{
		public string utc;

		public string direction;

		public string unitName;

		public ulong unitUID;

		public int unitId;

		public int count;

		public int packedBytes;

		public int legacyBytes;
	}

	[Serializable]
	private struct ClassroomLayoutSample
	{
		public string utc;

		public string stage;

		public ulong settingUID;

		public int entries;

		public int offset;

		public int total;

		public int bytes;

		public double elapsedMs;

		public double maxWorkMs;
	}

	[Serializable]
	private struct ClassroomDrawerSpawnSample
	{
		public string utc;

		public string itemName;

		public ulong drawerUID;

		public ulong unitUID;

		public int itemID;

		public int slot;

		public int gridID;

		public int packedBytes;

		public int legacyBytes;

		public bool isGrid;
	}

	[Serializable]
	private struct StudentNpcSpawnSample
	{
		public ulong unitUID;

		public int bodyMeshIndex;

		public int packedBytes;

		public int legacyBytes;
	}

	[Serializable]
	private struct ConveyorItemSpawnSample
	{
		public string utc;

		public string itemName;

		public ulong beltUID;

		public ulong unitUID;

		public int itemID;

		public int packedBytes;

		public int legacyBytes;

		public float pathDistance;

		public bool initialStock;

		public bool received;
	}

	[Serializable]
	private sealed class ItemPoseSendSample
	{
		public int itemId;

		public int channel;

		public int units;

		public int uniqueSamples;

		public string itemName;

		public string prefabPath;

		public bool flight;

		public bool leftovers;

		public bool fastFlightSync;

		public long copies;

		public long framedBytes;

		public Timing positionDeltaCm;

		public Timing rotationDeltaDeg;
	}

	private sealed class ItemPoseWindow
	{
		private readonly ItemPoseSendSample sample;

		private readonly HashSet<ulong> units = new HashSet<ulong>();

		private readonly List<float> distances = new List<float>();

		private readonly List<float> angles = new List<float>();

		public ItemPoseWindow(ItemPoseSendSample sample)
		{
			this.sample = sample;
		}

		public void Observe(TransformObservation current, int copies, long bytes, bool newSample, TransformObservation? previous)
		{
			sample.copies += copies;
			sample.framedBytes += bytes;
			units.Add(current.UID);
			if (newSample)
			{
				sample.uniqueSamples++;
				if (previous.HasValue)
				{
					TransformObservation valueOrDefault = previous.GetValueOrDefault();
					double num = (double)current.Position.x - (double)valueOrDefault.Position.x;
					double num2 = (double)current.Position.y - (double)valueOrDefault.Position.y;
					double num3 = (double)current.Position.z - (double)valueOrDefault.Position.z;
					distances.Add((float)Math.Sqrt(num * num + num2 * num2 + num3 * num3));
					angles.Add(Quaternion.Angle(DecodeRotation(current.Rotation), DecodeRotation(valueOrDefault.Rotation)));
				}
			}
		}

		private static Quaternion DecodeRotation((ushort x, ushort y, ushort z) rotation)
		{
			return Quaternion.Euler(SyncTransformCompression.DequantizeRotation(rotation.x), SyncTransformCompression.DequantizeRotation(rotation.y), SyncTransformCompression.DequantizeRotation(rotation.z));
		}

		public ItemPoseSendSample Finish()
		{
			sample.units = units.Count;
			sample.positionDeltaCm = Timing.Measure(distances);
			sample.rotationDeltaDeg = Timing.Measure(angles);
			return sample;
		}
	}

	private struct TransformObservation
	{
		public ulong UID;

		public uint UnitId;

		public uint Sequence;

		public uint Epoch;

		public bool Flight;

		public bool Head;

		public bool Critical;

		public (int x, short y, int z) Position;

		public (ushort x, ushort y, ushort z) Rotation;

		public PoseActivity Activity;
	}

	[Serializable]
	private struct MessageVolume
	{
		public long messages;

		public long bytes;

		public void Add(int count, long size)
		{
			messages += count;
			bytes += size;
		}
	}

	[Serializable]
	private sealed class MessageTraffic
	{
		public string type;

		public string direction;

		public string unitKind;

		public int channel;

		public int maxMessageBytes;

		public int units;

		public uint unitId;

		public long framedBytes;

		public MessageVolume total;

		public MessageVolume critical;

		public MessageVolume first;

		public MessageVolume unchanged;

		public MessageVolume positionChanged;

		public MessageVolume rotationOnly;

		public MessageVolume older;

		[NonSerialized]
		private HashSet<ulong> mUnits;

		public void AddUnit(ulong uid)
		{
			if (uid != 0L)
			{
				if (mUnits == null)
				{
					mUnits = new HashSet<ulong>();
				}
				if (mUnits.Add(uid))
				{
					units++;
				}
			}
		}
	}

	[Serializable]
	private sealed class BatchTraffic
	{
		public string direction;

		public int channel;

		public long batches;

		public long bytes;
	}

	private CampusRecorder mCampus;

	private static CampusRecorder sHostRecorder;

	private const double SampleSeconds = 5.0;

	private const double HudSampleSeconds = 1.0;

	private const double ProbeTimeoutSeconds = 2.0;

	private static NetworkQualityLog sDetailedSession;

	private bool mDetailed;

	private readonly Dictionary<ulong, int> mEntities = new Dictionary<ulong, int>();

	private readonly Dictionary<(int entity, string stream, bool outgoing), PoseStream> mStreams = new Dictionary<(int, string, bool), PoseStream>();

	private readonly Queue<double> mProbeTimes = new Queue<double>();

	private readonly HashSet<double> mPendingProbes = new HashSet<double>();

	private readonly List<float> mRtt = new List<float>();

	private readonly List<float> mFrames = new List<float>();

	private Task mWrite = Task.CompletedTask;

	private string mPath;

	private string mHudPath;

	private FPSShower mHud;

	private double mNextHudSampleAt;

	private Transport mTransport;

	private NetworkConnection mConnection;

	private bool mHost;

	private string mRoute;

	private double mWindowStart;

	private double mLastPongAt;

	private float mLastRttMs;

	private float mPeakFrameMs;

	private float mPeakRttMs;

	private float mHudFramePeakMs;

	private Summary mWindow;

	private readonly Dictionary<(Type type, bool outgoing, int channel, UnitKind kind, uint unitId), MessageTraffic> mMessageTraffic = new Dictionary<(Type, bool, int, UnitKind, uint), MessageTraffic>();

	private readonly Dictionary<(ulong uid, bool outgoing, bool head), TransformObservation> mLastTransforms = new Dictionary<(ulong, bool, bool), TransformObservation>();

	private readonly Dictionary<(bool outgoing, int channel), BatchTraffic> mBatchTraffic = new Dictionary<(bool, int), BatchTraffic>();

	private readonly Dictionary<(uint id, int channel, bool flight, bool leftovers), ItemPoseWindow> mItemPoseWindows = new Dictionary<(uint, int, bool, bool), ItemPoseWindow>();

	private static double MonotonicTime => (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

	private void SampleCampus()
	{
		ClassroomManager classroomManager = (MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance : null);
		bool flag = (object)classroomManager != null && classroomManager.curState == EClassroomState.Prepare && classroomManager.prepareTimeCount <= 2f;
		if (!mHost || NetworkServer.localConnection == null || CampusGateLayoutComponent.ActiveLayout == null || (!flag && ((object)classroomManager == null || classroomManager.curState != EClassroomState.Classing)))
		{
			if (mCampus != null)
			{
				CollectCampus();
			}
			StopCampus();
			return;
		}
		if (mCampus == null)
		{
			mCampus = new CampusRecorder();
			sHostRecorder = mCampus;
		}
		mCampus.Sample(flag);
	}

	private void CollectCampus()
	{
		CampusSample campusSample = mCampus.Take();
		if (campusSample != null)
		{
			mWindow.campusHost = new CampusSample[1] { campusSample };
		}
	}

	private void StopCampus()
	{
		if (mCampus != null)
		{
			if (sHostRecorder == mCampus)
			{
				sHostRecorder = null;
			}
			mCampus.Dispose();
			mCampus = null;
		}
	}

	internal static long BeginCampusPath()
	{
		if (sHostRecorder != null)
		{
			return Stopwatch.GetTimestamp();
		}
		return 0L;
	}

	internal static void EndCampusPath(long start, bool success)
	{
		if (start != 0L && sHostRecorder != null)
		{
			sHostRecorder.pathTicks += Stopwatch.GetTimestamp() - start;
			sHostRecorder.current.requests++;
			if (!success)
			{
				RecordCampusFailure();
			}
		}
	}

	internal static void RecordCampusFailure()
	{
		if (sHostRecorder != null)
		{
			sHostRecorder.current.failures++;
		}
	}

	internal static void RecordCampusDeferral()
	{
		if (sHostRecorder != null)
		{
			sHostRecorder.current.deferred++;
		}
	}

	internal static void RecordCampusBlocked()
	{
		if (sHostRecorder != null)
		{
			sHostRecorder.current.blocked++;
		}
	}

	private static float CommitFreeMB()
	{
		return -1f;
	}

	private static string FocusedWindowName()
	{
		return null;
	}

	internal void RecordCleaningComparison(DateTime utc, string source, int? cancelled)
	{
		if (base.isActiveAndEnabled && mHost && mPath != null && mWindow != null)
		{
			CleaningComparisonEvent item = new CleaningComparisonEvent
			{
				utc = utc.ToString("O"),
				source = source,
				cancelled = cancelled.GetValueOrDefault(),
				gameFocused = Application.isFocused,
				focusedWindow = FocusedWindowName()
			};
			if (cancelled.HasValue)
			{
				Summary summary = mWindow;
				(summary.cleaningTaskCancels ?? (summary.cleaningTaskCancels = new List<CleaningComparisonEvent>())).Add(item);
			}
			else
			{
				Summary summary = mWindow;
				(summary.cleaningControlClicks ?? (summary.cleaningControlClicks = new List<CleaningComparisonEvent>())).Add(item);
			}
		}
	}

	public static bool ShouldEnable()
	{
		if (GameRoot.Inst != null)
		{
			return GameRoot.Inst.NetworkLogLevel != Level.Off;
		}
		return false;
	}

	private void LateUpdate()
	{
		if (mWrite.IsFaulted)
		{
			UnityEngine.Debug.LogWarning("[NetworkQuality] 日志写入失败：" + mWrite.Exception.GetBaseException().Message);
			mWrite = Task.CompletedTask;
			mPath = null;
			base.enabled = false;
			return;
		}
		double monotonicTime = MonotonicTime;
		Transport active = Transport.active;
		bool active2 = NetworkServer.active;
		NetworkConnection networkConnection = (active2 ? ((NetworkConnection)NetworkServer.localConnection) : ((NetworkConnection)NetworkClient.connection));
		bool flag = active != null && (active2 || NetworkClient.isConnected);
		if (mPath != null && (!flag || mHost != active2 || mTransport != active || mConnection != networkConnection))
		{
			EndSession(monotonicTime);
		}
		if ((!flag || mPath != null || BeginSession(monotonicTime, active2, active, networkConnection)) && mPath != null)
		{
			long num = ((mCampus != null) ? Stopwatch.GetTimestamp() : 0);
			if (mHost)
			{
				SampleCampus();
			}
			float num2 = Time.unscaledDeltaTime * 1000f;
			mFrames.Add(num2);
			mHudFramePeakMs = Mathf.Max(mHudFramePeakMs, num2);
			if (num2 > mPeakFrameMs)
			{
				mPeakFrameMs = num2;
				mWindow.maxFrameAtUtc = DateTime.UtcNow.ToString("O");
			}
			ExpireProbes(NetworkTime.localTime);
			if (monotonicTime >= mNextHudSampleAt)
			{
				mNextHudSampleAt += (Math.Floor((monotonicTime - mNextHudSampleAt) / 1.0) + 1.0) * 1.0;
				WriteHudSample();
			}
			if (monotonicTime - mWindowStart >= 5.0)
			{
				Flush(monotonicTime, final: false);
			}
			if (num != 0L && mCampus != null)
			{
				mCampus.previousLogMs = (float)((double)(Stopwatch.GetTimestamp() - num) * (1000.0 / (double)Stopwatch.Frequency));
			}
		}
	}

	private bool BeginSession(double now, bool host, Transport transport, NetworkConnection connection)
	{
		try
		{
			string path = Path.Combine(Application.persistentDataPath, "NetworkQuality");
			string text = Path.Combine(path, "Hud");
			Directory.CreateDirectory(text);
			string text2 = (host ? "host" : "client");
			string path2 = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}_{text2}_{Guid.NewGuid():N}.jsonl";
			string path3 = Path.Combine(path, path2);
			string path4 = Path.Combine(text, path2);
			using (File.Create(path3))
			{
			}
			using (File.Create(path4))
			{
			}
			mPath = path3;
			mHudPath = path4;
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[NetworkQuality] " + text2 + " 日志：" + mPath);
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[NetworkQuality] 无法开启日志：" + ex.Message);
			base.enabled = false;
			return false;
		}
		mWindowStart = now;
		mNextHudSampleAt = now + 1.0;
		mHudFramePeakMs = 0f;
		mHud = GetComponent<FPSShower>();
		mHost = host;
		mTransport = transport;
		mConnection = connection;
		mRoute = ((transport is RelayTransportMirror relayTransportMirror) ? $"UOS/{relayTransportMirror.m_transportType}" : transport.GetType().Name);
		mLastPongAt = -1.0;
		mLastRttMs = -1f;
		mDetailed = GameRoot.Inst.NetworkLogLevel == Level.Detailed;
		mWindow = new Summary
		{
			detailed = mDetailed
		};
		if (mDetailed)
		{
			sDetailedSession = this;
		}
		if (transport is RelayTransportMirror relayTransportMirror2)
		{
			relayTransportMirror2.TryTakeReliableQueueDiagnostics(out var _);
		}
		NetworkDiagnostics.OutMessageEvent += OnSend;
		NetworkDiagnostics.InMessageEvent += OnReceive;
		if (mDetailed)
		{
			SubscribeBatches(transport, host);
		}
		WriteHudSample();
		return true;
	}

	private void EndSession(double now)
	{
		if ((object)sDetailedSession == this)
		{
			sDetailedSession = null;
		}
		NetworkDiagnostics.OutMessageEvent -= OnSend;
		NetworkDiagnostics.InMessageEvent -= OnReceive;
		UnsubscribeBatches();
		if (mPath != null)
		{
			ExpireProbes(NetworkTime.localTime);
			foreach (PoseStream value in mStreams.Values)
			{
				value.Finish();
			}
			Flush(now, final: true);
		}
		StopCampus();
		mPath = null;
		mHudPath = null;
		mStreams.Clear();
		mEntities.Clear();
		mProbeTimes.Clear();
		mPendingProbes.Clear();
		mLastTransforms.Clear();
		mMessageTraffic.Clear();
		mBatchTraffic.Clear();
		mItemPoseWindows.Clear();
	}

	private void OnDisable()
	{
		EndSession(MonotonicTime);
		try
		{
			mWrite.GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[NetworkQuality] 日志写入失败：" + ex.Message);
		}
		mWrite = Task.CompletedTask;
	}

	private void OnSend(NetworkDiagnostics.MessageInfo info)
	{
		mWindow.txMessages += info.count;
		mWindow.txBytes += (long)info.bytes * (long)info.count;
		if (info.channel == 1)
		{
			mWindow.txUnreliableMessages += info.count;
		}
		if (mDetailed)
		{
			ObserveMessage(info, outgoing: true);
			ObservePose(info, outgoing: true);
		}
		if (!mHost && info.message is NetworkPingMessage networkPingMessage && mPendingProbes.Add(networkPingMessage.localTime))
		{
			mProbeTimes.Enqueue(networkPingMessage.localTime);
			mWindow.probesSent++;
		}
	}

	private void OnReceive(NetworkDiagnostics.MessageInfo info)
	{
		mWindow.rxMessages += info.count;
		mWindow.rxBytes += (long)info.bytes * (long)info.count;
		if (info.channel == 1)
		{
			mWindow.rxUnreliableMessages += info.count;
		}
		if (mDetailed)
		{
			ObserveMessage(info, outgoing: false);
			ObservePose(info, outgoing: false);
		}
		if (mHost || !(info.message is NetworkPongMessage networkPongMessage))
		{
			return;
		}
		double localTime = NetworkTime.localTime;
		if (networkPongMessage.localTime <= localTime)
		{
			ExpireProbes(localTime);
			if (mPendingProbes.Remove(networkPongMessage.localTime))
			{
				mWindow.probesAnswered++;
			}
			else
			{
				mWindow.lateOrUnmatchedPongs++;
			}
			mLastPongAt = MonotonicTime;
			mLastRttMs = (float)((localTime - networkPongMessage.localTime) * 1000.0);
			mRtt.Add(mLastRttMs);
			if (mLastRttMs > mPeakRttMs)
			{
				mPeakRttMs = mLastRttMs;
				DateTime utcNow = DateTime.UtcNow;
				mWindow.maxRttAtUtc = utcNow.ToString("O");
				mWindow.maxRttProbeSentAtUtc = utcNow.AddMilliseconds(0f - mLastRttMs).ToString("O");
			}
		}
	}

	private void ExpireProbes(double now)
	{
		while (mProbeTimes.Count > 0 && now - mProbeTimes.Peek() >= 2.0)
		{
			if (mPendingProbes.Remove(mProbeTimes.Dequeue()))
			{
				mWindow.probesTimedOut++;
			}
		}
	}

	private void ObservePose(NetworkDiagnostics.MessageInfo info, bool outgoing)
	{
		NetworkMessage message = info.message;
		if (!(message is SyncPlayerPose_C2S syncPlayerPose_C2S))
		{
			if (!(message is SyncPlayerPose_S2C syncPlayerPose_S2C))
			{
				ulong uid;
				uint epoch;
				uint sequence2;
				string kind;
				if (!(message is SyncTransform_C2S syncTransform_C2S))
				{
					if (!(message is SyncTransform_S2C syncTransform_S2C))
					{
						if (!(message is SyncHeadTransform_C2S syncHeadTransform_C2S))
						{
							if (!(message is SyncHeadTransform_S2C syncHeadTransform_S2C))
							{
								if (!(message is DronePose_C2S dronePose_C2S))
								{
									if (!(message is DronePose_S2C dronePose_S2C))
									{
										if (!(message is BalloonFlightState_S2C balloonFlightState_S2C))
										{
											if (!(message is BlackboardWritingRequest_C2S blackboardWritingRequest_C2S))
											{
												if (!(message is BlackboardWritingState_S2C blackboardWritingState_S2C))
												{
													return;
												}
												BlackboardWritingState_S2C blackboardWritingState_S2C2 = blackboardWritingState_S2C;
												if (!blackboardWritingState_S2C2.progressOnly)
												{
													return;
												}
												ulong unitUID = blackboardWritingState_S2C2.unitUID;
												uint revision = blackboardWritingState_S2C2.revision;
												uint sequence = blackboardWritingState_S2C2.sequence;
												uid = unitUID;
												epoch = revision;
												sequence2 = sequence;
												kind = "blackboard";
											}
											else
											{
												BlackboardWritingRequest_C2S blackboardWritingRequest_C2S2 = blackboardWritingRequest_C2S;
												if (!blackboardWritingRequest_C2S2.progressOnly)
												{
													return;
												}
												ulong unitUID = blackboardWritingRequest_C2S2.unitUID;
												uint revision = blackboardWritingRequest_C2S2.session;
												uint sequence3 = blackboardWritingRequest_C2S2.sequence;
												uid = unitUID;
												epoch = revision;
												sequence2 = sequence3;
												kind = "blackboard";
											}
										}
										else
										{
											BalloonFlightState_S2C balloonFlightState_S2C2 = balloonFlightState_S2C;
											ulong unitUID = balloonFlightState_S2C2.balloonUID;
											uint sequence4 = balloonFlightState_S2C2.sequence;
											uid = unitUID;
											epoch = 1u;
											sequence2 = sequence4;
											kind = "balloon";
										}
									}
									else
									{
										DronePose_S2C dronePose_S2C2 = dronePose_S2C;
										ulong unitUID = dronePose_S2C2.airframeUID;
										uint sequence5 = dronePose_S2C2.sequence;
										uid = unitUID;
										epoch = 1u;
										sequence2 = sequence5;
										kind = "drone";
									}
								}
								else
								{
									DronePose_C2S dronePose_C2S2 = dronePose_C2S;
									ulong unitUID = dronePose_C2S2.airframeUID;
									uint sequence6 = dronePose_C2S2.sequence;
									uid = unitUID;
									epoch = 1u;
									sequence2 = sequence6;
									kind = "drone";
								}
							}
							else
							{
								SyncHeadTransform_S2C syncHeadTransform_S2C2 = syncHeadTransform_S2C;
								ulong unitUID = syncHeadTransform_S2C2.UnitUID;
								uint poseEpoch = syncHeadTransform_S2C2.PoseEpoch;
								uint revision = syncHeadTransform_S2C2.Sequence;
								string poseStreamKind = GetPoseStreamKind(syncHeadTransform_S2C2.UnitID, head: true);
								uid = unitUID;
								epoch = poseEpoch;
								sequence2 = revision;
								kind = poseStreamKind;
							}
						}
						else
						{
							SyncHeadTransform_C2S syncHeadTransform_C2S2 = syncHeadTransform_C2S;
							ulong unitUID = syncHeadTransform_C2S2.UnitUID;
							uint revision = syncHeadTransform_C2S2.PoseEpoch;
							uint poseEpoch = syncHeadTransform_C2S2.Sequence;
							string poseStreamKind2 = GetPoseStreamKind(syncHeadTransform_C2S2.UnitID, head: true);
							uid = unitUID;
							epoch = revision;
							sequence2 = poseEpoch;
							kind = poseStreamKind2;
						}
					}
					else
					{
						SyncTransform_S2C syncTransform_S2C2 = syncTransform_S2C;
						if (syncTransform_S2C2.IsFlightSnapshot)
						{
							ulong unitUID = syncTransform_S2C2.UnitUID;
							uint revision = syncTransform_S2C2.PoseEpoch;
							uint sequence7 = syncTransform_S2C2.Sequence;
							uid = unitUID;
							epoch = revision;
							sequence2 = sequence7;
							kind = "throw";
						}
						else
						{
							SyncTransform_S2C syncTransform_S2C3 = syncTransform_S2C;
							ulong unitUID = syncTransform_S2C3.UnitUID;
							uint poseEpoch = syncTransform_S2C3.PoseEpoch;
							uint revision = syncTransform_S2C3.Sequence;
							string poseStreamKind3 = GetPoseStreamKind(syncTransform_S2C3.UnitID, head: false);
							uid = unitUID;
							epoch = poseEpoch;
							sequence2 = revision;
							kind = poseStreamKind3;
						}
					}
				}
				else
				{
					SyncTransform_C2S syncTransform_C2S2 = syncTransform_C2S;
					if (syncTransform_C2S2.IsFlightSnapshot)
					{
						ulong unitUID = syncTransform_C2S2.UnitUID;
						uint revision = syncTransform_C2S2.PoseEpoch;
						uint sequence8 = syncTransform_C2S2.Sequence;
						uid = unitUID;
						epoch = revision;
						sequence2 = sequence8;
						kind = "throw";
					}
					else
					{
						SyncTransform_C2S syncTransform_C2S3 = syncTransform_C2S;
						ulong unitUID = syncTransform_C2S3.UnitUID;
						uint revision = syncTransform_C2S3.PoseEpoch;
						uint poseEpoch = syncTransform_C2S3.Sequence;
						string poseStreamKind4 = GetPoseStreamKind(syncTransform_C2S3.UnitID, head: false);
						uid = unitUID;
						epoch = revision;
						sequence2 = poseEpoch;
						kind = poseStreamKind4;
					}
				}
				ObservePoseStream(uid, epoch, sequence2, kind, info, outgoing, info.bytes);
			}
			else
			{
				SyncPlayerPose_S2C syncPlayerPose_S2C2 = syncPlayerPose_S2C;
				ObservePlayerPosePair(syncPlayerPose_S2C2.Pose, info, outgoing);
			}
		}
		else
		{
			SyncPlayerPose_C2S pair = syncPlayerPose_C2S;
			ObservePlayerPosePair(pair, info, outgoing);
		}
	}

	private void ObservePlayerPosePair(SyncPlayerPose_C2S pair, NetworkDiagnostics.MessageInfo info, bool outgoing)
	{
		int num = Compression.VarUIntSize(pair.HeadSequence) + 6;
		ObservePoseStream(pair.UnitUID, pair.PoseEpoch, pair.BodySequence, "body", info, outgoing, info.bytes - num);
		ObservePoseStream(pair.UnitUID, pair.PoseEpoch, pair.HeadSequence, "head", info, outgoing, num);
	}

	private void ObservePoseStream(ulong uid, uint epoch, uint sequence, string kind, NetworkDiagnostics.MessageInfo info, bool outgoing, int bytes)
	{
		if (epoch != 0)
		{
			if (!mEntities.TryGetValue(uid, out var value))
			{
				value = mEntities.Count + 1;
				mEntities.Add(uid, value);
			}
			(int, string, bool) key = (value, kind, outgoing);
			if (!mStreams.TryGetValue(key, out var value2))
			{
				value2 = new PoseStream(value, kind, outgoing);
				mStreams.Add(key, value2);
			}
			value2.Observe(epoch, sequence, info, bytes, MonotonicTime);
		}
	}

	private void Flush(double now, bool final)
	{
		double num = Math.Max(0.001, now - mWindowStart);
		mWindow.utc = DateTime.UtcNow.ToString("O");
		mWindow.role = (mHost ? "host" : "client");
		mWindow.route = mRoute;
		mWindow.protocolVersion = 3149u;
		mWindow.final = final;
		mWindow.windowSeconds = (float)num;
		mWindow.fps = (float)((double)mFrames.Count / num);
		mWindow.frameMs = Timing.Measure(mFrames);
		mWindow.rawRttMs = Timing.Measure(mRtt);
		mWindow.latestRttMs = mLastRttMs;
		mWindow.lastPongAgeMs = ((mLastPongAt < 0.0) ? (-1f) : ((float)((now - mLastPongAt) * 1000.0)));
		double rttMs = NetworkTime.GetClientProbeStats().RttMs;
		mWindow.hudRttMs = (double.IsNaN(rttMs) ? (-1f) : ((float)rttMs));
		mWindow.rttJitterMs = ((mLastPongAt < 0.0) ? (-1f) : ((float)(Math.Sqrt(Math.Max(0.0, NetworkTime.rttVariance)) * 1000.0)));
		mWindow.snapshotBufferMs = (mHost ? (-1f) : ((float)(NetworkClient.bufferTime * 1000.0)));
		mWindow.remotePlayerRenderBufferMs = (float)GetRemotePlayerRenderBufferMs();
		mWindow.hostTickRate = (mHost ? NetworkServer.actualTickRate : (-1));
		mWindow.configuredTickRate = NetworkServer.tickRate;
		mWindow.clientSendRate = NetworkClient.sendRate;
		mWindow.probesPending = mPendingProbes.Count;
		mWindow.probeTimeoutPct = Percent(mWindow.probesTimedOut, mWindow.probesAnswered + mWindow.probesTimedOut);
		mWindow.txKiBPerSecond = (float)((double)mWindow.txBytes / (1024.0 * num));
		mWindow.rxKiBPerSecond = (float)((double)mWindow.rxBytes / (1024.0 * num));
		if (mDetailed)
		{
			List<PoseSample> list = new List<PoseSample>(mStreams.Count);
			foreach (PoseStream value in mStreams.Values)
			{
				value.FinishIfInactive(now);
				PoseSample poseSample = value.TakeSample(num);
				if (poseSample.messages > 0 || poseSample.finalized > 0)
				{
					list.Add(poseSample);
				}
			}
			mWindow.pose = list.ToArray();
		}
		CollectTraffic(mWindow);
		if (mTransport is RelayTransportMirror relayTransportMirror)
		{
			mWindow.hasUtpReliableQueue = relayTransportMirror.TryTakeReliableQueueDiagnostics(out mWindow.utpReliableQueue);
		}
		if (mCampus != null)
		{
			CollectCampus();
		}
		AppendLogLine(mPath, JsonUtility.ToJson(mWindow));
		mWindow = new Summary
		{
			detailed = mDetailed
		};
		mPeakFrameMs = (mPeakRttMs = 0f);
		mWindowStart = now;
	}

	private void WriteHudSample()
	{
		NetworkTime.ClientProbeStats clientProbeStats = NetworkTime.GetClientProbeStats();
		HudSample hudSample = new HudSample
		{
			utc = DateTime.UtcNow.ToString("O"),
			role = (mHost ? "host" : "client"),
			route = mRoute,
			fps = ((mHud != null) ? mHud.FramesPerSecond : (-1.0)),
			gameFocused = Application.isFocused,
			focusedWindow = FocusedWindowName(),
			fpsLow1Percent5s = ((mHud != null) ? mHud.DisplayedShortFrameLow : (-1.0)),
			fpsLow1Percent60s = ((mHud != null) ? mHud.FrameLow1Percent60s : (-1.0)),
			framePeakSinceLastSampleMs = mHudFramePeakMs,
			framePeak60sMs = ((mHud != null) ? LogValue(mHud.GetFramePeakMs()) : (-1.0)),
			rttMs = LogValue(clientProbeStats.RttMs),
			latestRttMs = LogValue(clientProbeStats.LatestMs),
			rttP50_30sMs = LogValue(clientProbeStats.P50Ms),
			rttP95_30sMs = LogValue(clientProbeStats.P95Ms),
			rttP99_30sMs = LogValue(clientProbeStats.P99Ms),
			rttP95_60sMs = LogValue(clientProbeStats.P95_60sMs),
			rttP99_60sMs = LogValue(clientProbeStats.P99_60sMs),
			rttPeak60sMs = LogValue(clientProbeStats.PeakRttMs),
			rttJitter30sMs = LogValue(clientProbeStats.JitterMs),
			lastReplyAgeMs = LogValue(clientProbeStats.ReplyAgeSeconds * 1000.0),
			snapshotBufferMs = ((mHost || NetworkClient.bufferTime <= 0.0) ? (-1.0) : (NetworkClient.bufferTime * 1000.0)),
			remotePlayerRenderBufferMs = GetRemotePlayerRenderBufferMs(),
			hostTickRate = ((mHost && NetworkServer.actualTickRate > 0) ? NetworkServer.actualTickRate : (-1))
		};
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			hudSample.floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
			hudSample.classroomState = MonoSingletonT<ClassroomManager>.Instance.curState.ToString();
		}
		if (mTransport is RelayTransportMirror relayTransportMirror && relayTransportMirror.TryGetLinkDiagnostics(out var sample))
		{
			hudSample.relayRttMs = LogValue(sample.rttMs);
			hudSample.relayReliableResends = sample.reliableResends;
			hudSample.relayPendingSegments = sample.pendingSegments;
			hudSample.relayPeakPendingSegments = sample.peakPendingSegments;
			hudSample.relayOldestPendingMs = ((sample.pendingSegments > 0) ? sample.oldestPendingMs : (-1.0));
		}
		AppendLogLine(mHudPath, JsonUtility.ToJson(hudSample));
		mHudFramePeakMs = 0f;
	}

	private static double LogValue(double value)
	{
		if (!double.IsNaN(value))
		{
			return value;
		}
		return -1.0;
	}

	private double GetRemotePlayerRenderBufferMs()
	{
		if (!mHost)
		{
			if (!(NetworkClient.bufferTime > 0.0))
			{
				return -1.0;
			}
			return NetworkClient.bufferTime * 1000.0;
		}
		double num = -1.0;
		foreach (NetworkConnectionToClient value in NetworkServer.connections.Values)
		{
			if (value != null && !(value is LocalConnectionToClient) && value.isAuthenticated && value.isReady)
			{
				num = Math.Max(num, value.remoteBufferTime * 1000.0);
			}
		}
		return num;
	}

	private void AppendLogLine(string path, string line)
	{
		mWrite = mWrite.ContinueWith((Task previous) =>
		{
			previous.GetAwaiter().GetResult();
			File.AppendAllText(path, line + "\n");
		}, TaskScheduler.Default);
	}

	private static float Percent(long count, long total)
	{
		if (total != 0L)
		{
			return 100f * (float)count / (float)total;
		}
		return -1f;
	}

	internal static void RecordNpcHeadSend(bool reliable, bool settled)
	{
		if (!(sDetailedSession == null))
		{
			ref NpcHeadSyncCounts npcHeadSync = ref sDetailedSession.mWindow.npcHeadSync;
			if (!reliable)
			{
				npcHeadSync.unreliable++;
			}
			else if (settled)
			{
				npcHeadSync.reliableSettled++;
			}
			else
			{
				npcHeadSync.reliableInitialOrForced++;
			}
		}
	}

	internal static void RecordNpcHeadSettleDeferred()
	{
		if (sDetailedSession != null)
		{
			sDetailedSession.mWindow.npcHeadSync.deferred++;
		}
	}

	internal static void RecordNpcPoseTier(bool head, bool near)
	{
		if (sDetailedSession == null)
		{
			return;
		}
		ref NpcPoseTierCounts npcPoseTiers = ref sDetailedSession.mWindow.npcPoseTiers;
		if (head)
		{
			if (near)
			{
				npcPoseTiers.headNear++;
			}
			else
			{
				npcPoseTiers.headFar++;
			}
		}
		else if (near)
		{
			npcPoseTiers.bodyNear++;
		}
		else
		{
			npcPoseTiers.bodyFar++;
		}
	}

	private void RecordGenericSpawn(ulong uid, UnitDataNet data, int bytes, bool outgoing, int count)
	{
		mWindow.genericUnitSpawns.Add(new GenericUnitSpawnSample
		{
			utc = DateTime.UtcNow.ToString("O"),
			direction = (outgoing ? "tx" : "rx"),
			unitUID = uid,
			unitId = data.ID,
			unitName = Tables.TbUnit.GetOrDefault(data.ID)?.Name,
			count = count,
			packedBytes = bytes,
			legacyBytes = UnitBornMessageSerialization.MeasureLegacyBytes(data)
		});
	}

	internal static void RecordClassroomLayout(ulong settingUID, string stage, int entries = 0, double elapsedMs = 0.0, double maxWorkMs = 0.0, int bytes = 0, int offset = 0, int total = 0)
	{
		if (!(sDetailedSession == null))
		{
			sDetailedSession.mWindow.classroomLayout.Add(new ClassroomLayoutSample
			{
				utc = DateTime.UtcNow.ToString("O"),
				settingUID = settingUID,
				stage = stage,
				entries = entries,
				elapsedMs = elapsedMs,
				maxWorkMs = maxWorkMs,
				bytes = bytes,
				offset = offset,
				total = total
			});
		}
	}

	internal static void RecordClassroomDrawerSpawn(ClassroomDrawerItemBorn_S2C message, UnitDataNet original)
	{
		if (sDetailedSession == null)
		{
			return;
		}
		using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
		int legacyBytes = UnitBornMessageSerialization.MeasureLegacyBytes(original);
		NetworkMessages.Pack(message, networkWriterPooled);
		sDetailedSession.AddClassroomDrawerSpawn(message, networkWriterPooled.Position, legacyBytes);
	}

	private void AddClassroomDrawerSpawn(ClassroomDrawerItemBorn_S2C message, int packedBytes, int legacyBytes)
	{
		bool flag = message.slot == byte.MaxValue;
		mWindow.classroomDrawerSpawns.Add(new ClassroomDrawerSpawnSample
		{
			utc = DateTime.UtcNow.ToString("O"),
			drawerUID = message.drawerUID,
			unitUID = message.unitUID,
			itemID = message.itemID,
			itemName = Tables.TbUnit.GetOrDefault(message.itemID)?.Name,
			isGrid = flag,
			slot = (flag ? (-1) : message.slot),
			gridID = message.gridID,
			packedBytes = packedBytes,
			legacyBytes = legacyBytes
		});
	}

	internal static void RecordStudentNpcSpawn(StudentNpcBorn_S2C message, UnitDataNet original)
	{
		if (sDetailedSession == null)
		{
			return;
		}
		using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
		int legacyBytes = UnitBornMessageSerialization.MeasureLegacyBytes(original);
		NetworkMessages.Pack(message, networkWriterPooled);
		sDetailedSession.AddStudentNpcSpawn(message, networkWriterPooled.Position, legacyBytes);
	}

	private void AddStudentNpcSpawn(StudentNpcBorn_S2C message, int packedBytes, int legacyBytes)
	{
		mWindow.studentNpcSpawns.Add(new StudentNpcSpawnSample
		{
			unitUID = message.UnitUID,
			bodyMeshIndex = message.BodyMeshIndex,
			packedBytes = packedBytes,
			legacyBytes = legacyBytes
		});
	}

	internal static void RecordConveyorItemSpawn(ConveyorItemBorn_S2C message, UnitDataNet original, bool initialStock)
	{
		if (sDetailedSession == null)
		{
			return;
		}
		using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
		int legacyBytes = UnitBornMessageSerialization.MeasureLegacyBytes(original);
		NetworkMessages.Pack(message, networkWriterPooled);
		sDetailedSession.AddConveyorItemSpawn(message, networkWriterPooled.Position, legacyBytes, initialStock);
	}

	private void AddConveyorItemSpawn(ConveyorItemBorn_S2C message, int packedBytes, int legacyBytes, bool initialStock)
	{
		mWindow.conveyorItemSpawns.Add(new ConveyorItemSpawnSample
		{
			utc = DateTime.UtcNow.ToString("O"),
			beltUID = message.beltUID,
			unitUID = message.unitUID,
			itemID = message.itemID,
			itemName = Tables.TbUnit?.GetOrDefault(message.itemID)?.Name,
			pathDistance = message.pathDistance,
			packedBytes = packedBytes,
			legacyBytes = legacyBytes,
			initialStock = initialStock,
			received = (legacyBytes == 0)
		});
	}

	private void ObserveMessage(NetworkDiagnostics.MessageInfo info, bool outgoing)
	{
		bool num = TryGetTransform(info.message, out var observation);
		NetworkMessage message = info.message;
		bool flag = message is SyncPlayerPose_C2S || message is SyncPlayerPose_S2C;
		UnitKind unitKind = (num ? GetUnitKind(observation) : (flag ? UnitKind.Player : UnitKind.None));
		message = info.message;
		uint num2 = ((message is SyncPlayerPose_S2C syncPlayerPose_S2C) ? syncPlayerPose_S2C.UnitID : ((message is StudentNpcBorn_S2C) ? 2002u : ((message is UnitBornMessageResponse_S2C unitBornMessageResponse_S2C) ? ((uint)unitBornMessageResponse_S2C.netData.ID) : ((!(message is UnitBornMessageRequest_C2S unitBornMessageRequest_C2S)) ? observation.UnitId : ((uint)unitBornMessageRequest_C2S.netData.ID)))));
		uint num3 = num2;
		Type type = info.message.GetType();
		(Type, bool, int, UnitKind, uint) key = (type, outgoing, info.channel, unitKind, num3);
		if (!mMessageTraffic.TryGetValue(key, out var value))
		{
			value = new MessageTraffic
			{
				type = type.FullName,
				direction = (outgoing ? "tx" : "rx"),
				channel = info.channel,
				unitKind = unitKind.ToString(),
				unitId = num3
			};
			mMessageTraffic.Add(key, value);
		}
		long size = (long)info.bytes * (long)info.count;
		value.total.Add(info.count, size);
		int num4 = info.bytes + ((!outgoing) ? 2 : 0);
		message = info.message;
		if (!(message is SyncPlayerPose_C2S syncPlayerPose_C2S))
		{
			if (!(message is SyncPlayerPose_S2C syncPlayerPose_S2C2))
			{
				if (!(message is StudentNpcBorn_S2C message2))
				{
					if (!(message is UnitBornMessageResponse_S2C unitBornMessageResponse_S2C2))
					{
						if (!(message is UnitBornMessageRequest_C2S unitBornMessageRequest_C2S2))
						{
							if (!(message is ClassSettingCreatedMessageResponse_S2C classSettingCreatedMessageResponse_S2C))
							{
								if (!(message is LoadTableSettingSceneResponse_S2C loadTableSettingSceneResponse_S2C))
								{
									if (!(message is ClassroomDrawerItemBorn_S2C message3))
									{
										if (message is ConveyorItemBorn_S2C message4 && !outgoing)
										{
											AddConveyorItemSpawn(message4, num4, 0, initialStock: false);
										}
									}
									else if (!outgoing)
									{
										AddClassroomDrawerSpawn(message3, num4, 0);
									}
								}
								else
								{
									RecordClassroomLayout(loadTableSettingSceneResponse_S2C.dataNet.UID, outgoing ? "root_enqueued" : "root_received", 0, 0.0, 0.0, num4);
								}
							}
							else
							{
								RecordClassroomLayout(classSettingCreatedMessageResponse_S2C.settingUID, outgoing ? "chunk_enqueued" : "chunk_received", classSettingCreatedMessageResponse_S2C.entries?.Count ?? 0, 0.0, 0.0, num4, classSettingCreatedMessageResponse_S2C.offset, classSettingCreatedMessageResponse_S2C.total);
							}
						}
						else
						{
							value.AddUnit(unitBornMessageRequest_C2S2.unitUID);
							RecordGenericSpawn(unitBornMessageRequest_C2S2.unitUID, unitBornMessageRequest_C2S2.netData, num4, outgoing, info.count);
						}
					}
					else
					{
						value.AddUnit(unitBornMessageResponse_S2C2.unitUID);
						RecordGenericSpawn(unitBornMessageResponse_S2C2.unitUID, unitBornMessageResponse_S2C2.netData, num4, outgoing, info.count);
					}
				}
				else
				{
					value.AddUnit(message2.UnitUID);
					if (!outgoing)
					{
						AddStudentNpcSpawn(message2, num4, 0);
					}
				}
			}
			else
			{
				value.AddUnit(syncPlayerPose_S2C2.Pose.UnitUID);
			}
		}
		else
		{
			value.AddUnit(syncPlayerPose_C2S.UnitUID);
		}
		long num5 = (long)(num4 + Batcher.MessageHeaderSize(num4)) * (long)info.count;
		value.framedBytes += num5;
		value.maxMessageBytes = Math.Max(value.maxMessageBytes, num4);
		if (num)
		{
			value.AddUnit(observation.UID);
			if (observation.Critical || (observation.Head && info.channel == 0))
			{
				value.critical.Add(info.count, size);
			}
			PoseActivity poseActivity = ObserveTransform(observation, outgoing, info.channel, out var newSample, out var previousSample);
			if (outgoing && !observation.Head && observation.UnitId != 0 && unitKind != UnitKind.Player && unitKind != UnitKind.Npc)
			{
				ObserveItemPoseSend(observation, info.channel, info.count, num5, newSample, previousSample);
			}
			switch (poseActivity)
			{
			case PoseActivity.First:
				value.first.Add(info.count, size);
				break;
			case PoseActivity.Unchanged:
				value.unchanged.Add(info.count, size);
				break;
			case PoseActivity.PositionChanged:
				value.positionChanged.Add(info.count, size);
				break;
			case PoseActivity.RotationOnly:
				value.rotationOnly.Add(info.count, size);
				break;
			case PoseActivity.Older:
				value.older.Add(info.count, size);
				break;
			}
		}
	}

	private static UnitKind GetUnitKind(TransformObservation transform)
	{
		if (transform.Flight)
		{
			return UnitKind.Throw;
		}
		if (IsPlayerPoseUnitId(transform.UnitId))
		{
			return UnitKind.Player;
		}
		if (transform.UnitId == 2002)
		{
			return UnitKind.Npc;
		}
		if (transform.UnitId == 0 && transform.UID != 0L)
		{
			return UnitKind.SceneAuto;
		}
		Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(transform.UID) : null);
		if (unit == null)
		{
			return UnitKind.UnknownUnit;
		}
		if (unit.isPlayer)
		{
			return UnitKind.Player;
		}
		if (unit.UnitSubType == EUnitSubType.Student_NPC)
		{
			return UnitKind.Npc;
		}
		if (unit.ignoreJoinRoomInit && unit.model is AutoSyncObject)
		{
			return UnitKind.SceneMarked;
		}
		if ((unit.GetData<RoleData>()?.NetData.SourceConveyorUID ?? 0) != 0L)
		{
			return UnitKind.ConveyorOrigin;
		}
		return UnitKind.OtherUnit;
	}

	private static bool IsPlayerPoseUnitId(uint unitId)
	{
		if (unitId != 2001 && unitId != 1001)
		{
			return unitId == 1002;
		}
		return true;
	}

	private static string GetPoseStreamKind(uint unitId, bool head)
	{
		if (IsPlayerPoseUnitId(unitId))
		{
			if (!head)
			{
				return "body";
			}
			return "head";
		}
		if (unitId == 2002)
		{
			if (!head)
			{
				return "npcBody";
			}
			return "npcHead";
		}
		if (!head)
		{
			return "unitBody";
		}
		return "unitHead";
	}

	private PoseActivity ObserveTransform(TransformObservation current, bool outgoing, int channel, out bool newSample, out TransformObservation? previousSample)
	{
		newSample = false;
		previousSample = null;
		(ulong, bool, bool) key = (current.UID, outgoing, current.Head);
		current.Activity = PoseActivity.First;
		if (mLastTransforms.TryGetValue(key, out var value) && current.Epoch == value.Epoch)
		{
			int num = (int)(current.Sequence - value.Sequence);
			if (outgoing && num == 0)
			{
				return value.Activity;
			}
			bool flag = current.Epoch == 0 && current.Sequence == 1 && channel == 0;
			if (num <= 0 && !flag)
			{
				return PoseActivity.Older;
			}
			if (!flag)
			{
				previousSample = value;
				current.Activity = ((!current.Position.Equals(value.Position)) ? PoseActivity.PositionChanged : (current.Rotation.Equals(value.Rotation) ? PoseActivity.Unchanged : PoseActivity.RotationOnly));
			}
		}
		mLastTransforms[key] = current;
		newSample = true;
		return current.Activity;
	}

	private void ObserveItemPoseSend(TransformObservation current, int channel, int copies, long bytes, bool newSample, TransformObservation? previous)
	{
		int unitId = (int)current.UnitId;
		Item item = Tables.TbItem?.GetOrDefault(unitId);
		if (item != null)
		{
			Unit obj = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(current.UID) : null);
			bool flag = obj != null && obj.GetData<RoleData>()?.NetData.ToiletFoodLeftovers == true;
			(uint, int, bool, bool) key = (current.UnitId, channel, current.Flight, flag);
			if (!mItemPoseWindows.TryGetValue(key, out var value))
			{
				cfg.Unit unit = Tables.TbUnit?.GetOrDefault(unitId);
				value = new ItemPoseWindow(new ItemPoseSendSample
				{
					itemId = unitId,
					itemName = unit?.Name,
					prefabPath = unit?.ModelPath,
					channel = channel,
					flight = current.Flight,
					leftovers = flag,
					fastFlightSync = (item.UseFastFlightSync == true)
				});
				mItemPoseWindows.Add(key, value);
			}
			value.Observe(current, copies, bytes, newSample, previous);
		}
	}

	private static bool TryGetTransform(NetworkMessage message, out TransformObservation observation)
	{
		if (!(message is SyncTransform_C2S syncTransform_C2S))
		{
			if (!(message is SyncTransform_S2C syncTransform_S2C))
			{
				if (!(message is SyncHeadTransform_C2S syncHeadTransform_C2S))
				{
					if (message is SyncHeadTransform_S2C syncHeadTransform_S2C)
					{
						observation = new TransformObservation
						{
							UID = syncHeadTransform_S2C.UnitUID,
							UnitId = syncHeadTransform_S2C.UnitID,
							Sequence = syncHeadTransform_S2C.Sequence,
							Epoch = syncHeadTransform_S2C.PoseEpoch,
							Head = true,
							Rotation = (x: syncHeadTransform_S2C.RotationX, y: syncHeadTransform_S2C.RotationY, z: syncHeadTransform_S2C.RotationZ)
						};
						return true;
					}
					observation = default;
					return false;
				}
				observation = new TransformObservation
				{
					UID = syncHeadTransform_C2S.UnitUID,
					UnitId = syncHeadTransform_C2S.UnitID,
					Sequence = syncHeadTransform_C2S.Sequence,
					Epoch = syncHeadTransform_C2S.PoseEpoch,
					Head = true,
					Critical = syncHeadTransform_C2S.IsCritical,
					Rotation = (x: syncHeadTransform_C2S.RotationX, y: syncHeadTransform_C2S.RotationY, z: syncHeadTransform_C2S.RotationZ)
				};
				return true;
			}
			observation = new TransformObservation
			{
				UID = syncTransform_S2C.UnitUID,
				UnitId = syncTransform_S2C.UnitID,
				Sequence = syncTransform_S2C.Sequence,
				Epoch = syncTransform_S2C.PoseEpoch,
				Flight = syncTransform_S2C.IsFlightSnapshot,
				Critical = syncTransform_S2C.IsCritical,
				Position = (x: syncTransform_S2C.PositionX, y: syncTransform_S2C.PositionY, z: syncTransform_S2C.PositionZ),
				Rotation = (x: syncTransform_S2C.RotationX, y: syncTransform_S2C.RotationY, z: syncTransform_S2C.RotationZ)
			};
			return true;
		}
		observation = new TransformObservation
		{
			UID = syncTransform_C2S.UnitUID,
			UnitId = syncTransform_C2S.UnitID,
			Sequence = syncTransform_C2S.Sequence,
			Epoch = syncTransform_C2S.PoseEpoch,
			Flight = syncTransform_C2S.IsFlightSnapshot,
			Critical = syncTransform_C2S.IsCritical,
			Position = (x: syncTransform_C2S.PositionX, y: syncTransform_C2S.PositionY, z: syncTransform_C2S.PositionZ),
			Rotation = (x: syncTransform_C2S.RotationX, y: syncTransform_C2S.RotationY, z: syncTransform_C2S.RotationZ)
		};
		return true;
	}

	private void SubscribeBatches(Transport transport, bool host)
	{
		NetworkDiagnostics.OutBatchEvent += OnBatchSent;
		if (host)
		{
			transport.OnServerDataReceived = (Action<int, ArraySegment<byte>, int>)Delegate.Combine(transport.OnServerDataReceived, new Action<int, ArraySegment<byte>, int>(OnServerBatchReceived));
		}
		else
		{
			transport.OnClientDataReceived = (Action<ArraySegment<byte>, int>)Delegate.Combine(transport.OnClientDataReceived, new Action<ArraySegment<byte>, int>(OnClientBatchReceived));
		}
	}

	private void UnsubscribeBatches()
	{
		NetworkDiagnostics.OutBatchEvent -= OnBatchSent;
		if ((object)mTransport != null)
		{
			Transport transport = mTransport;
			transport.OnServerDataReceived = (Action<int, ArraySegment<byte>, int>)Delegate.Remove(transport.OnServerDataReceived, new Action<int, ArraySegment<byte>, int>(OnServerBatchReceived));
			Transport transport2 = mTransport;
			transport2.OnClientDataReceived = (Action<ArraySegment<byte>, int>)Delegate.Remove(transport2.OnClientDataReceived, new Action<ArraySegment<byte>, int>(OnClientBatchReceived));
		}
	}

	private void OnBatchSent(int channel, int bytes)
	{
		ObserveBatch(outgoing: true, bytes, channel);
	}

	private void OnServerBatchReceived(int _, ArraySegment<byte> data, int channel)
	{
		ObserveBatch(outgoing: false, data.Count, channel);
	}

	private void OnClientBatchReceived(ArraySegment<byte> data, int channel)
	{
		ObserveBatch(outgoing: false, data.Count, channel);
	}

	private void ObserveBatch(bool outgoing, int bytes, int channel)
	{
		(bool, int) key = (outgoing, channel);
		if (!mBatchTraffic.TryGetValue(key, out var value))
		{
			value = new BatchTraffic
			{
				direction = (outgoing ? "tx" : "rx"),
				channel = channel
			};
			mBatchTraffic.Add(key, value);
		}
		value.batches++;
		value.bytes += bytes;
	}

	private void CollectTraffic(Summary window)
	{
		window.scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
		window.floor = -1;
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			window.classroomState = instance.curState.ToString();
			window.floor = instance.currentFloor;
		}
		if (!mDetailed)
		{
			return;
		}
		window.npcPoseRates = new NpcPoseRates
		{
			nearDistanceMeters = 15f,
			bodyNearHz = SyncTransformComponet.GetNpcPoseRate(window.floor, head: false, near: true),
			bodyFarHz = SyncTransformComponet.GetNpcPoseRate(window.floor, head: false, near: false),
			headNearHz = SyncTransformComponet.GetNpcPoseRate(window.floor, head: true, near: true),
			headFarHz = SyncTransformComponet.GetNpcPoseRate(window.floor, head: true, near: false)
		};
		window.messageTraffic = new MessageTraffic[mMessageTraffic.Count];
		mMessageTraffic.Values.CopyTo(window.messageTraffic, 0);
		window.unattributedTxBytes = window.txBytes;
		window.unattributedRxBytes = window.rxBytes;
		MessageTraffic[] messageTraffic = window.messageTraffic;
		foreach (MessageTraffic messageTraffic2 in messageTraffic)
		{
			if (messageTraffic2.direction == "tx")
			{
				window.unattributedTxBytes -= messageTraffic2.total.bytes;
			}
			else
			{
				window.unattributedRxBytes -= messageTraffic2.total.bytes;
			}
		}
		mMessageTraffic.Clear();
		window.mirrorBatches = new BatchTraffic[mBatchTraffic.Count];
		mBatchTraffic.Values.CopyTo(window.mirrorBatches, 0);
		mBatchTraffic.Clear();
		window.itemPoseSends = new ItemPoseSendSample[mItemPoseWindows.Count];
		int num = 0;
		foreach (ItemPoseWindow value in mItemPoseWindows.Values)
		{
			window.itemPoseSends[num++] = value.Finish();
		}
		mItemPoseWindows.Clear();
	}
}
