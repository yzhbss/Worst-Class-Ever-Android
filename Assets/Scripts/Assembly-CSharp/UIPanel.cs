using System;

public class UIPanel : UICtrl
{
	protected Action m_CloseCb;

	protected virtual void Refresh()
	{
	}

	public void SetCloseCallback(Action cb)
	{
		m_CloseCb = cb;
	}

	public void CloseWindow()
	{
		SetVisible(value: false);
		if (m_CloseCb != null)
		{
			m_CloseCb();
		}
	}
}
