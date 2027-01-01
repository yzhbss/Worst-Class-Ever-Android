using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using cfg;

internal sealed class RadioExerciseReward
{
	private const double BaseItemChance = 0.15;

	private const int ItemPoolId = 140001;

	private const int DropDelayMilliseconds = 300;

	private static readonly int FloorMask = LayerMask.GetMask("Ground", "Default", "Obstacle", "BlackGround");

	private readonly Dictionary<ulong, int> lastScoredQuestions = new Dictionary<ulong, int>();

	private readonly Dictionary<ulong, RadioExerciseRewardOffer_S2C> offers = new Dictionary<ulong, RadioExerciseRewardOffer_S2C>();

	private readonly HashSet<ulong> pendingDrops = new HashSet<ulong>();

	private ulong layoutUID;

	private uint phaseSequence;

	internal void Reset()
	{
		lastScoredQuestions.Clear();
		offers.Clear();
		pendingDrops.Clear();
		layoutUID = 0uL;
		phaseSequence = 0u;
	}

	private void BindRound(ulong layout, uint phase)
	{
		if (layoutUID != layout || phaseSequence != phase)
		{
			Reset();
			layoutUID = layout;
			phaseSequence = phase;
		}
	}

	internal void SendOffer(ulong studentUID, RadioExerciseRewardQuery_C2S query)
	{
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (query.question > 0 && instance.classing && current != null && query.layoutUID == current.LayoutUID && query.phaseSequence == instance.PhaseSequence)
		{
			BindRound(query.layoutUID, query.phaseSequence);
			lastScoredQuestions.TryGetValue(studentUID, out var value);
			int num = value + 1;
			if (!offers.TryGetValue(studentUID, out var value2) || value2.question != num)
			{
				value2 = new RadioExerciseRewardOffer_S2C
				{
					layoutUID = layoutUID,
					phaseSequence = phaseSequence,
					requestedQuestion = num,
					question = num,
					itemID = ((!pendingDrops.Contains(studentUID) && !StudentItemWeights.HasRefillCooldown(studentUID)) ? RollItem(layoutUID, studentUID, num) : 0)
				};
				offers[studentUID] = value2;
			}
			value2.requestedQuestion = query.question;
			NotifyOffer(studentUID, value2);
		}
	}

	internal void CancelOfferOnCooldown(ulong studentUID)
	{
		if (offers.TryGetValue(studentUID, out var value) && value.itemID != 0)
		{
			value.itemID = 0;
			offers[studentUID] = value;
			NotifyOffer(studentUID, value);
		}
	}

	private static void NotifyOffer(ulong studentUID, RadioExerciseRewardOffer_S2C offer)
	{
		if (studentUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			OnOffer(offer);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(studentUID)?.Send(offer);
		}
	}

	internal static void OnOffer(RadioExerciseRewardOffer_S2C offer)
	{
		MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentRadioExerciseComponent>()?.ApplyReward(offer);
	}

	private static int RollItem(ulong layout, ulong student, int question)
	{
		int num = ((int)(layout ^ (layout >> 32)) * 397) ^ (int)student ^ ((int)(student >> 32) * -2048144789) ^ (question * -1640531527);
		uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
		System.Random random = new System.Random((int)(num2 ^ (num2 >> 15)));
		double num3 = 0.15 * (double)StudentNumBalanceConfig.GetItemWeightMultiplier(MonoSingletonT<UnitManager>.Instance.StudentCount);
		if (random.NextDouble() >= num3)
		{
			return 0;
		}
		RandomPool randomPool = Tables.TbRandomPool?.GetOrDefault(140001);
		if (randomPool == null || randomPool.Pool.Count == 0 || randomPool.Pool.Count != randomPool.Weights.Count)
		{
			return 0;
		}
		List<int> pool = randomPool.Pool;
		List<int> weights = randomPool.Weights;
		IReadOnlyDictionary<int, float> itemWeightMultipliers = SingletonT<RoomRuleDataManager>.Instance.ItemWeightMultipliers;
		List<int> randomList = RandomUtil.GetRandomList(pool, weights, 1, 1, random, null, 1f, itemWeightMultipliers);
		if (randomList.Count <= 0)
		{
			return 0;
		}
		return randomList[0];
	}

	internal bool TryAcceptScore(ClassroomManager classroom, Unit student, TrickCountChangeMessageRequest_C2S request)
	{
		if (request.radioExerciseQuestion <= 0 || request.sourceLayoutUID != classroom.RadioExerciseLayoutUID)
		{
			return false;
		}
		BindRound(request.sourceLayoutUID, classroom.PhaseSequence);
		lastScoredQuestions.TryGetValue(student.UID, out var value);
		if (request.radioExerciseQuestion != value + 1)
		{
			return false;
		}
		lastScoredQuestions[student.UID] = request.radioExerciseQuestion;
		if (offers.Remove(student.UID, out var value2) && value2.question == request.radioExerciseQuestion && value2.itemID > 0 && !StudentItemWeights.HasRefillCooldown(student.UID) && pendingDrops.Add(student.UID))
		{
			DropAfterDelayAsync(classroom, layoutUID, phaseSequence, student.UID, value2.itemID).Forget();
		}
		return true;
	}

	private async UniTask DropAfterDelayAsync(ClassroomManager classroom, ulong layout, uint phase, ulong studentUID, int item)
	{
		await UniTask.Delay(300, DelayType.Realtime);
		if (layoutUID != layout || phaseSequence != phase)
		{
			return;
		}
		pendingDrops.Remove(studentUID);
		if (StudentItemWeights.HasRefillCooldown(studentUID) || classroom == null || !classroom.classing || classroom.PhaseSequence != phase || classroom.RadioExerciseLayoutUID != layout || !NetRuntime.IsServer)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(studentUID);
		if (unitByUID?.transform == null || !unitByUID.isActived)
		{
			return;
		}
		float y = unitByUID.Rotation.y + UnityEngine.Random.Range(-60f, 60f);
		float num = Mathf.Sqrt(UnityEngine.Random.Range(0.25f, 2.25f));
		Vector3 vector5 = Quaternion.Euler(0f, y, 0f) * Vector3.forward;
		Vector3 vector6 = unitByUID.Position + vector5 * num;
		if (Physics.Raycast(vector6 + Vector3.up, Vector3.down, out var hitInfo, 3f, FloorMask, QueryTriggerInteraction.Ignore))
		{
			vector6.y = hitInfo.point.y;
		}
		Unit unit = MonoSingletonT<UnitManager>.Instance.CreateLooseItem(item, vector6 + Vector3.up * 0.4f, Vector3.zero);
		if (unit == null)
		{
			return;
		}
		StudentItemWeights.OnRefillItemSpawned(studentUID, item);
		unit.WhenModelBound((Unit boundItem) =>
		{
			if (boundItem.GetData<RoleData>().NetData.MountingPointNet.MountingUID == 0L)
			{
				boundItem.GetComponent<ForceComponent>()?.AddForce(Vector3.up * 5f, ForceMode.VelocityChange);
			}
		});
		RadioExerciseItemDropped_S2C radioExerciseItemDropped_S2C = new RadioExerciseItemDropped_S2C
		{
			itemUID = unit.UID,
			phaseSequence = phase
		};
		if (studentUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			OnItemDropped(radioExerciseItemDropped_S2C);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(studentUID)?.Send(radioExerciseItemDropped_S2C);
		}
	}

	internal static void OnItemDropped(RadioExerciseItemDropped_S2C notice)
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(notice.itemUID)?.WhenModelBound((Unit _) =>
		{
			if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.PhaseSequence == notice.phaseSequence)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_findinTrash);
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_RadioExerciseItemReward");
			}
		});
	}
}
