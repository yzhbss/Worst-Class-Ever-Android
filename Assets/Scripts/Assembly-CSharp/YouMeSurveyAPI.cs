using System;
using UnityEngine;

public static class YouMeSurveyAPI
{
	public const int kDefaultOverlayCanvasSortingOrder = 32000;

	private static int sOverlayCanvasSortingOrder = 32000;

	private static bool sUseMockData;

	public static int overlayCanvasSortingOrder
	{
		get
		{
			return sOverlayCanvasSortingOrder;
		}
		set
		{
			sOverlayCanvasSortingOrder = value;
			if (YouMeSurveyManager.Instance != null)
			{
				YouMeSurveyManager.Instance.ApplyOverlayCanvasSortingOrder();
			}
		}
	}

	public static bool useMockData
	{
		get
		{
			return sUseMockData;
		}
		set
		{
			if (value)
			{
				Debug.LogWarning("[Survey] 正式发布包不支持 Mock 问卷，useMockData 设置已被忽略");
			}
			else
			{
				sUseMockData = false;
			}
		}
	}

	public static event Action<ulong> OnSurveySubmitted;

	public static event Action OnSurveyTaskChanged;

	public static bool OpenSurvey()
	{
		if (CanOpenSurvey())
		{
			return YouMeSurveyManager.GetInstance().Open(null);
		}
		Debug.LogWarning("[Survey] 当前账号没有可打开的问卷任务");
		return false;
	}

	public static bool OpenSurvey(Transform uiParent)
	{
		if (CanOpenSurvey())
		{
			return YouMeSurveyManager.GetInstance().Open(uiParent);
		}
		Debug.LogWarning("[Survey] 当前账号没有可打开的问卷任务");
		return false;
	}

	public static void CloseSurvey()
	{
		if (YouMeSurveyManager.Instance != null)
		{
			YouMeSurveyManager.Instance.Close();
		}
	}

	public static bool IsSurveyOpen()
	{
		if (YouMeSurveyManager.Instance != null)
		{
			return YouMeSurveyManager.Instance.IsOpen();
		}
		return false;
	}

	public static void RaiseSubmitted(ulong taskId)
	{
		if (OnSurveySubmitted != null)
		{
			try
			{
				OnSurveySubmitted(taskId);
			}
			catch (Exception ex)
			{
				Debug.LogError("[Survey] OnSurveySubmitted 处理异常: " + ex);
			}
		}
	}

	public static void RaiseTaskChanged()
	{
		if (OnSurveyTaskChanged != null)
		{
			try
			{
				OnSurveyTaskChanged();
			}
			catch (Exception ex)
			{
				Debug.LogError("[Survey] OnSurveyTaskChanged 处理异常: " + ex);
			}
		}
	}

	public static bool CanOpenSurvey()
	{
		if (useMockData)
		{
			return true;
		}
		return YouMeSurveyTaskStore.CanOpen();
	}

	public static ulong CurrentTaskId()
	{
		if (!useMockData)
		{
			return YouMeSurveyTaskStore.FirstOpenableTaskId();
		}
		return 10002uL;
	}
}
