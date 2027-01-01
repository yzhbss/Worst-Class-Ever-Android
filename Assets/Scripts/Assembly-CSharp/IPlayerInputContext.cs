public interface IPlayerInputContext
{
	bool HandleButton(eCmdType command, eClickType click);

	void HandleAxis(eCmdType command, float delta);
}
