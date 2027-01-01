using System;
using UnityEngine;

namespace YouMe
{
	internal class YoumeCallbackObject : MonoBehaviour
	{
		private void Start()
		{
			InvokeRepeating("YoumeCallback", 0.5f, 0.05f);
		}

		private void YoumeCallback()
		{
			try
			{
				YouMeVoiceAPI.GetInstance().DoEventCallback();
			}
			catch (Exception ex)
			{
				Debug.LogError(ex.StackTrace);
			}
		}
	}
}
