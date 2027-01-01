public class UIPageTab : UICtrl
{
	public UILableListCtrl tabs;

	public int CurPageIndex { get; private set; }

	public int PageCount { get; private set; }

	protected override void Initialize()
	{
		base.Initialize();
		CurPageIndex = 0;
	}

	public void SetPageCount(int count)
	{
		if (count != PageCount)
		{
			PageCount = count;
			refreshPageList();
		}
	}

	public void SetPage(int index)
	{
		if (index != CurPageIndex)
		{
			tabs.GetCtrlByIdx(CurPageIndex).SetSelect(value: false);
			CurPageIndex = index;
			tabs.GetCtrlByIdx(CurPageIndex).SetSelect(value: true);
		}
	}

	public void SwitchPage(int delta)
	{
		tabs.GetCtrlByIdx(CurPageIndex).SetSelect(value: false);
		CurPageIndex += delta;
		if (CurPageIndex < 0)
		{
			CurPageIndex = PageCount - 1;
		}
		else if (CurPageIndex >= PageCount)
		{
			CurPageIndex = 0;
		}
		tabs.GetCtrlByIdx(CurPageIndex).SetSelect(value: true);
	}

	private void refreshPageList()
	{
		tabs.Clear();
		if (CurPageIndex >= PageCount)
		{
			CurPageIndex = PageCount - 1;
		}
		for (int i = 0; i < PageCount; i++)
		{
			UILableCtrl ctrlByIdx = tabs.GetCtrlByIdx(i);
			if (CurPageIndex == i)
			{
				ctrlByIdx.SetSelect(value: true);
			}
			ctrlByIdx.SetVisible(value: true);
		}
	}
}
