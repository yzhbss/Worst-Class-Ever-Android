public struct AnimCrossFadeData
{
	public string name;

	public float fadeTime;

	public int layer;

	public AnimCrossFadeData(string name, float fadeTime, int layer)
	{
		this.name = name;
		this.fadeTime = fadeTime;
		this.layer = layer;
	}
}
