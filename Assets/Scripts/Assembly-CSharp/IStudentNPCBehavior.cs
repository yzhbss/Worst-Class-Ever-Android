public interface IStudentNPCBehavior
{
	StudentNPCBehaviorType BehaviorType { get; }

	StudentNPCBehaviorDefinition Definition { get; }

	void Start(StudentNPCBehaviorContext context);

	void Update(float deltaTime);

	void Stop(bool interrupted);
}
