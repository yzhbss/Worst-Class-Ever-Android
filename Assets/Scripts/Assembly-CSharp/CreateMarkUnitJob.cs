using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;

public class CreateMarkUnitJob : SceneJob
{
	private readonly List<AutoSyncObject> sceneMarks;

	public CreateMarkUnitJob(int percentage, List<AutoSyncObject> sceneMarks)
		: base(percentage)
	{
		this.sceneMarks = sceneMarks;
	}

	public override void Start(SceneData data)
	{
		RunAsync(CreateMarkUnit()).Forget();
	}

	public async UniTask CreateMarkUnit()
	{
		mProgress = 0f;
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			await MonoSingletonT<UnitManager>.Instance.CreateUnitByMark(sceneMarks, base.CancellationToken);
			base.CancellationToken.ThrowIfCancellationRequested();
		}
		else
		{
			Dictionary<uint, AutoSyncObject> marksByUID = sceneMarks.ToDictionary((AutoSyncObject mark) => mark.syncUID);
			if (marksByUID.TryGetValue(0u, out var value))
			{
				throw new InvalidOperationException("场景标记 " + value.name + " 未分配 syncUID。");
			}
			List<MarkedUnitSpawn> obj = await MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().RequestMarkedUnits(base.CancellationToken);
			base.CancellationToken.ThrowIfCancellationRequested();
			foreach (MarkedUnitSpawn item in obj)
			{
				if (!marksByUID.TryGetValue(item.MarkUID, out var value2))
				{
					throw new InvalidOperationException($"本机场景找不到房主下发的标记 {item.MarkUID}。");
				}
				MonoSingletonT<UnitManager>.Instance.Client_SyncUnitByMark(value2, item);
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer<UnitPoseCatchup_C2S>(default);
		}
		mProgress = 1f;
	}

	public override void Finish()
	{
		ClassroomConfig.Active?.InitializeFloorVisibility();
	}

	public override void Update()
	{
	}
}
