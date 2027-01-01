using System;
using UnityEngine;
using YouMe;

[CreateAssetMenu(fileName = "YouMeTalkVoiceSettings", menuName = "语音/YouMeTalk 应用配置")]
public sealed class YouMeTalkVoiceSettings : ScriptableObject
{
	[SerializeField]
	[Tooltip("游密控制台申请的 AppKey；未填写时禁止启动会话。")]
	private string mAppKey = string.Empty;

	[SerializeField]
	[Tooltip("对应应用的 AppSecret；不得写入日志或错误提示。")]
	private string mAppSecret = string.Empty;

	[SerializeField]
	[Tooltip("游密应用使用的服务器区域，须与控制台配置一致。")]
	private YOUME_RTC_SERVER_REGION mServerRegion;

	[SerializeField]
	[Tooltip("仅扩展区域需要填写，由游密配置的区域名称。")]
	private string mExtendedServerRegion = string.Empty;

	[SerializeField]
	[Range(5f, 120f)]
	[Tooltip("初始化、加入频道及重连各阶段的最长等待秒数。")]
	private float mConnectionTimeoutSeconds = 30f;

	public string AppKey => mAppKey;

	public string AppSecret => mAppSecret;

	public YOUME_RTC_SERVER_REGION ServerRegion => mServerRegion;

	public string ExtendedServerRegion => mExtendedServerRegion;

	public float ConnectionTimeoutSeconds => mConnectionTimeoutSeconds;

	public bool TryValidate(out string error)
	{
		if (string.IsNullOrWhiteSpace(mAppKey) || string.IsNullOrWhiteSpace(mAppSecret))
		{
			error = "YouMeTalk 应用配置缺少 AppKey 或 AppSecret。";
			return false;
		}
		if (!Enum.IsDefined(typeof(YOUME_RTC_SERVER_REGION), mServerRegion))
		{
			error = "YouMeTalk 服务器区域无效。";
			return false;
		}
		if (mServerRegion == YOUME_RTC_SERVER_REGION.RTC_EXT_SERVER && string.IsNullOrWhiteSpace(mExtendedServerRegion))
		{
			error = "YouMeTalk 扩展服务器区域尚未填写。";
			return false;
		}
		if (float.IsNaN(mConnectionTimeoutSeconds) || float.IsInfinity(mConnectionTimeoutSeconds) || mConnectionTimeoutSeconds < 5f || mConnectionTimeoutSeconds > 120f)
		{
			error = "YouMeTalk 连接超时必须在 5 至 120 秒之间。";
			return false;
		}
		error = string.Empty;
		return true;
	}
}
