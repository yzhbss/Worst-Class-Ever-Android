public class ExamPaperData : IUnitData
{
	public ExamPaperState State = new ExamPaperState();

	protected override void OnRecycle()
	{
		State = new ExamPaperState();
	}
}
