public struct FlashFaceTiming
{
	public double startAt;

	public double endAt;

	public float recovery;

	public bool IsValid
	{
		get
		{
			if (startAt > double.NegativeInfinity && endAt < double.PositiveInfinity && endAt > startAt && endAt - startAt <= 3.4028234663852886E+38 && recovery > 0f)
			{
				return (double)recovery <= endAt - startAt + 0.001;
			}
			return false;
		}
	}
}
