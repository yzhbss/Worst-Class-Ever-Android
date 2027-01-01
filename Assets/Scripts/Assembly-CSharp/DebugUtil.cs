using System;
using UnityEngine;

public class DebugUtil
{
	public static string Red = "red";

	public static string Cyan = "cyan";

	public static string Blue = "blue";

	public static string Brown = "brown";

	public static string Darkblue = "darkblue";

	public static string Fuchsia = "fuchsia";

	public static string Maroon = "maroon";

	public static string Navy = "navy";

	public static string Olive = "olive";

	public static string Orange = "orange";

	public static string Purple = "purple";

	public static string Teal = "teal";

	public static string White = "white";

	public static string Yellow = "yellow";

	public static string Sliver = "sliver";

	public static string Green = "Green";

	public static bool LogAllow = true;

	public static bool IsLogEnabled => LogAllow;

	[HideInCallstack]
	public static void LogI(string message, string color = "grey")
	{
		LogI(null, message, color);
	}

	[HideInCallstack]
	public static void LogI(UnityEngine.Object context, string message, string color = "grey")
	{
		if (LogAllow)
		{
			Debug.Log("<color=" + color + ">" + message + "</color>", context);
		}
	}

	[HideInCallstack]
	public static void LogI(Func<string> messageFactory, string color = "grey")
	{
		if (LogAllow && messageFactory != null)
		{
			Debug.Log("<color=" + color + ">" + messageFactory() + "</color>");
		}
	}

	[HideInCallstack]
	public static void LogW(string message)
	{
		if (LogAllow)
		{
			Debug.LogWarning(message);
		}
	}

	[HideInCallstack]
	public static void LogW(Func<string> messageFactory)
	{
		if (LogAllow && messageFactory != null)
		{
			Debug.LogWarning(messageFactory());
		}
	}

	[HideInCallstack]
	public static void LogE(string message)
	{
		Debug.LogError("<color='yellow'>" + message + "</color>");
	}
}
