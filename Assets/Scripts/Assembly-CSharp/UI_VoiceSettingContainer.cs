using UnityEngine;

public class UI_VoiceSettingContainer : UI_SettingPanel
{
	public UI_SettingDropBox microItem;

	public UI_SettingDropBox microActiveStateItem;

	[SerializeField]
	private UI_SettingDropBox echoCancellationItem;

	public UI_SettingSlider microEnhancedItem;

	public UI_SettingSlider mainSoundItem;

	public UI_SettingSlider effectSoundItem;

	public UI_SettingSlider musicSoundItem;

	public UI_SettingSlider voiceSoundItem;

	public override void SetInfo()
	{
		microItem.SetInfo(this);
		microActiveStateItem.SetInfo(this);
		if (echoCancellationItem != null)
		{
			bool isSupported = YouMeTalkWindowsAudio.IsSupported;
			echoCancellationItem.gameObject.SetActive(isSupported);
			if (isSupported)
			{
				echoCancellationItem.SetInfo(this);
			}
		}
		microEnhancedItem.SetInfo(this);
		mainSoundItem.SetInfo(this);
		effectSoundItem.SetInfo(this);
		musicSoundItem.SetInfo(this);
		voiceSoundItem.SetInfo(this);
	}
}
