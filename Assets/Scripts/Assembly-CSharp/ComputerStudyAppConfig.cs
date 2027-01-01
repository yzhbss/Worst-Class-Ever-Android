using System;
using UnityEngine;
using UnityEngine.UI;

public class ComputerStudyAppConfig : MonoBehaviour
{
	public Image[] pages;

	private readonly System.Random _random = new System.Random(Guid.NewGuid().GetHashCode());

	private int _currentPageIndex = -1;

	private float _remainingTime;

	private void OnEnable()
	{
		_currentPageIndex = -1;
		SwitchPage();
	}

	private void OnDisable()
	{
		_currentPageIndex = -1;
		_remainingTime = 0f;
	}

	private void Update()
	{
		_remainingTime -= Time.deltaTime;
		if (_remainingTime <= 0f)
		{
			SwitchPage();
		}
	}

	private void SwitchPage()
	{
		_remainingTime = 3f + (float)_random.NextDouble() * 3f;
		if (pages == null || pages.Length == 0)
		{
			return;
		}
		int num = -1;
		int num2 = 0;
		for (int i = 0; i < pages.Length; i++)
		{
			if (!(pages[i] == null) && i != _currentPageIndex)
			{
				num2++;
				if (_random.Next(num2) == 0)
				{
					num = i;
				}
			}
		}
		if (num < 0)
		{
			num = _currentPageIndex;
		}
		for (int j = 0; j < pages.Length; j++)
		{
			if (pages[j] != null)
			{
				pages[j].enabled = j == num;
				pages[j].gameObject.SetActive(j == num);
			}
		}
		_currentPageIndex = num;
	}
}
