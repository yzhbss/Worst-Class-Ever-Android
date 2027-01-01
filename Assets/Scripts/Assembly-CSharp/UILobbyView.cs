public class UILobbyView : UIWindow
{
	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Lobby;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
	}

	protected override void OnPassive()
	{
		base.OnPassive();
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}
}
