using UnityEngine.EventSystems;

namespace Rewired.Integration.UnityUI
{
	public interface IMoveRepeatRate
	{
		float GetMoveRepeatRate(MoveDirection direction, float defaultRate);
	}
}
