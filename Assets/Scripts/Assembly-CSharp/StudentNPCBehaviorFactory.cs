public static class StudentNPCBehaviorFactory
{
	public static IStudentNPCBehavior Create(StudentNPCBehaviorType behaviorType)
	{
		switch (behaviorType)
		{
		case StudentNPCBehaviorType.Sketch:
		case StudentNPCBehaviorType.InspectSketch:
			return new StudentNPCArtBoardBehavior(behaviorType);
		case StudentNPCBehaviorType.ExamPaper:
			return new StudentNPCExamPaperBehavior();
		case StudentNPCBehaviorType.LookConveyorItem:
			return new StudentNPCLookConveyorItemBehavior();
		case StudentNPCBehaviorType.BedSleep:
			return new StudentNPCBedSleepBehavior();
		case StudentNPCBehaviorType.Write:
			return new StudentNPCWriteBehavior();
		case StudentNPCBehaviorType.LookTeacher:
			return new StudentNPCLookTeacherBehavior();
		case StudentNPCBehaviorType.ReadBook:
			return new StudentNPCReadBookBehavior();
		case StudentNPCBehaviorType.LookBlackBoard:
			return new StudentNPCLookBlackBoardBehavior();
		case StudentNPCBehaviorType.TurnBookPage:
			return new StudentNPCTurnBookPageBehavior();
		case StudentNPCBehaviorType.PenSpinning:
			return new StudentNPCPenSpinningBehavior();
		case StudentNPCBehaviorType.LookAround:
			return new StudentNPCLookAroundBehavior();
		case StudentNPCBehaviorType.CheckDrawer:
			return new StudentNPCCheckDrawerBehavior();
		case StudentNPCBehaviorType.ComputerIdle2:
			return new StudentNPCComputerIdle2Behavior();
		case StudentNPCBehaviorType.ComputerIdle3:
			return new StudentNPCComputerIdle3Behavior();
		case StudentNPCBehaviorType.ComputerIdle4:
			return new StudentNPCComputerIdle4Behavior();
		default:
			return new StudentNPCIdleBehavior();
		}
	}
}
