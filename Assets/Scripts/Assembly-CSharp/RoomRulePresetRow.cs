using System;
using UnityEngine;
using UnityEngine.UI;

internal sealed class RoomRulePresetRow : MonoBehaviour
{
	[SerializeField]
	private Button mLoadButton;

	[SerializeField]
	private Text mName;

	[SerializeField]
	private Button mDeleteButton;

	public Button LoadButton => mLoadButton;

	public Button DeleteButton => mDeleteButton;

	public void Bind(string presetName, Action load, Action delete)
	{
		mName.SetLocalizedContent(presetName);
		mLoadButton.onClick.AddListener(() =>
		{
			load();
		});
		mDeleteButton.onClick.AddListener(() =>
		{
			delete();
		});
	}
}
