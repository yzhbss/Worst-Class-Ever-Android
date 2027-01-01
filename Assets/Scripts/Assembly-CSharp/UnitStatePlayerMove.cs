using UnityEngine;

public class UnitStatePlayerMove : FSMStateBase<Unit>
{
	private InputComponent inputComp;

	private LocomotionComponent motionComp;

	private AnimationComponent animComp;

	private Transform modelNode;

	private float rotationSpeed = 10f;

	private string animName;

	public UnitStatePlayerMove(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		inputComp = base.owner.GetComponent<InputComponent>();
		motionComp = base.owner.GetComponent<LocomotionComponent>();
		animComp = base.owner.GetComponent<AnimationComponent>();
		animComp?.PlayAnim("IsMoving", ESyncAnimType.Bool, true.ToString());
	}

	public override void FixedUpdate(float dt)
	{
		base.Update(dt);
		if (inputComp != null && !(inputComp.character == null) && !base.owner.IsStun && base.owner.isLocal && !(MonoSingletonT<SceneManager>.Instance.CameraCtr == null))
		{
			Vector3 vector = Vector3.zero;
			Vector3 inputDir = inputComp.inputDir;
			vector += Vector3.right * inputDir.x;
			vector += Vector3.forward * inputDir.z;
			if ((bool)inputComp.camera)
			{
				vector = base.owner.GetComponent<CameraComponent>()?.TransformInputToCameraSpace(vector) ?? vector.relativeTo(MonoSingletonT<SceneManager>.Instance.CameraCtr.MainCamera.transform);
			}
			inputComp.SetMovementDirection(vector);
		}
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		if (base.owner.isLocal)
		{
			base.owner.GetComponent<InputComponent>().isRunning = false;
		}
		animComp?.PlayAnim("IsMoving", ESyncAnimType.Bool, false.ToString());
	}
}
