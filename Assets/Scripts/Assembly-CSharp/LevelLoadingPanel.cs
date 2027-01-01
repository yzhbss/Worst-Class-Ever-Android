using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelLoadingPanel : MonoBehaviour
{
	public Text tipText;

	public List<string> tipList = new List<string>();

	private bool _first106Tip;

	private bool _isShowingTips;

	private float _tipsChangeCount;

	private void OnEnable()
	{
		ShowTips();
	}

	private void OnDisable()
	{
		_isShowingTips = false;
	}

	public void ShowTips()
	{
		int index = Random.Range(0, tipList.Count);
		tipText.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText(tipList[index]));
		_isShowingTips = true;
		_tipsChangeCount = 4f;
	}

	private void Update()
	{
		if (_isShowingTips)
		{
			if (_tipsChangeCount > 0f)
			{
				_tipsChangeCount -= Time.deltaTime;
				return;
			}
			_tipsChangeCount = 4f;
			int index = Random.Range(0, tipList.Count);
			tipText.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText(tipList[index]));
		}
	}
}
