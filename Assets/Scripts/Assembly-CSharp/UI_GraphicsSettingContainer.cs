public class UI_GraphicsSettingContainer : UI_SettingPanel
{
	public UI_SettingDropBox graphicsTypeItem;

	public UI_SettingDropBox resolutionItem;

	public UI_SettingSlider renderScaleItem;

	public UI_SettingDropBox antiAliasingItem;

	public UI_SettingSlider maxFrameItem;

	public UI_SettingDropBox vSyncItem;

	public UI_SettingDropBox frameQualityItem;

	public UI_SettingDropBox shadowQualityItem;

	public UI_SettingDropBox textureQualityItem;

	public UI_SettingDropBox plantQualityItem;

	public UI_SettingDropBox postProcessQualityItem;

	public override void SetInfo()
	{
		graphicsTypeItem.SetInfo(this);
		resolutionItem.SetInfo(this);
		renderScaleItem.SetInfo(this);
		antiAliasingItem.SetInfo(this);
		maxFrameItem.SetInfo(this);
		vSyncItem.SetInfo(this);
		frameQualityItem.SetInfo(this);
		shadowQualityItem.SetInfo(this);
		textureQualityItem.SetInfo(this);
		plantQualityItem.SetInfo(this);
		postProcessQualityItem.SetInfo(this);
	}
}
