using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class GiftListSession
{
	private static bool hasShown;

	private static bool opening;

	public static bool HasWon { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		HasWon = false;
		hasShown = false;
		opening = false;
	}

	public static void RecordResult(ClassEndMessageResponse_S2C result)
	{
		if (HasWon)
		{
			return;
		}
		ulong localPlayerUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		if (localPlayerUID == 0L || result.playerScores == null)
		{
			return;
		}
		ClassFinishPlayerScore[] playerScores = result.playerScores;
		for (int i = 0; i < playerScores.Length; i++)
		{
			ClassFinishPlayerScore classFinishPlayerScore = playerScores[i];
			if (classFinishPlayerScore.uid == localPlayerUID)
			{
				if (classFinishPlayerScore.isTeacher == result.isTeacherWin)
				{
					HasWon = true;
				}
				break;
			}
		}
	}

	public static async UniTask ShowIfNeededAsync(CancellationToken cancellationToken)
	{
	}
}
