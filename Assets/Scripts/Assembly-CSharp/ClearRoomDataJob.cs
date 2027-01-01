using System;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class ClearRoomDataJob : SceneJob
{
	public ClearRoomDataJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(ClearData()).Forget();
	}

	private async UniTask ClearData()
	{
		mProgress = 0f;
		try
		{
			ClassroomConfig floors = ClassroomConfig.Active;
			if (floors != null)
			{
				floors.BeginRoomExit();
			}
			if (MonoSingletonT<SceneManager>.Instance.CurrentScene != null)
			{
				bool netActive = MonoSingletonT<NetManager>.IsSingletonActive() && (NetworkClient.active || NetworkServer.active);
				if (netActive)
				{
					try
					{
						await MonoSingletonT<NetManager>.Instance.Clear(base.CancellationToken);
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception e)
					{
					}
				}
				base.CancellationToken.ThrowIfCancellationRequested();
				try
				{
					MonoSingletonT<UnitManager>.Instance?.ClearRoomState();
				}
				catch (Exception e)
				{
				}
				try
				{
					SingletonT<RoomRuleDataManager>.Instance.ClearRoomData();
				}
				catch (Exception e)
				{
				}
				try
				{
					SingletonT<AppFacade>.Destroy();
				}
				catch (Exception e)
				{
				}
			}
			base.CancellationToken.ThrowIfCancellationRequested();
			if (floors != null)
			{
				await floors.WaitForPreviewExitAsync(base.CancellationToken);
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception e)
		{
		}
		mProgress = 1f;
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}
}
