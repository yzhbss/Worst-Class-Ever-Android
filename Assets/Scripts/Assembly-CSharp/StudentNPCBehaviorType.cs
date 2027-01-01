using UnityEngine;

public enum StudentNPCBehaviorType
{
	Idle = 0,
	LookBlackBoard = 1,
	LookTeacher = 2,
	ReadBook = 3,
	Write = 4,
	TurnBookPage = 5,
	PenSpinning = 6,
	LookAround = 7,
	CheckDrawer = 8,
	ComputerIdle2 = 9,
	ComputerIdle3 = 10,
	ComputerIdle4 = 11,
	BedSleep = 12,
	LookConveyorItem = 13,
	ExamPaper = 14,
	[InspectorName("上厕所")]
	GoToBusToilet = 15,
	[InspectorName("画素描")]
	Sketch = 16,
	[InspectorName("停笔看画")]
	InspectSketch = 17
}
