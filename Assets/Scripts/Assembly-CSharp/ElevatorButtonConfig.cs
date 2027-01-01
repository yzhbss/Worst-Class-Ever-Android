using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(BoxCollider))]
public sealed class ElevatorButtonConfig : MonoBehaviour
{
	public ElevatorConfig elevator;

	[Tooltip("同一电梯内唯一的按钮类型，用于判断交互后执行什么逻辑")]
	[FormerlySerializedAs("buttonID")]
	public ElevatorButtonType buttonType;

	[Tooltip("默認材質")]
	public Material defaultMaterial;

	[Tooltip("已經按下材質")]
	public Material confirmMaterial;

	[Tooltip("当前楼层的黄色材质，优先于按下材质")]
	public Material currentFloorMaterial;

	internal const float ExtendedReach = 0.6f;

	private Renderer buttonRenderer;

	public ElevatorConfig Elevator
	{
		get
		{
			if (!(elevator != null))
			{
				return GetComponentInParent<ElevatorConfig>();
			}
			return elevator;
		}
	}

	internal string PromptKey
	{
		get
		{
			ElevatorButtonType elevatorButtonType = buttonType;
			if (!IsReserved(buttonType))
			{
				return elevatorButtonType switch
				{
					ElevatorButtonType.OpenDoor => "Unit_Elevator_OpenDoor", 
					ElevatorButtonType.CloseDoor => "Unit_Elevator_CloseDoor", 
					ElevatorButtonType.EmergencyCover => Elevator.CoverOpen ? "Unit_Interact_Close" : "Unit_Interact_Open", 
					_ => ClassroomManager.GetClassroomNameKey((int)buttonType), 
				};
			}
			return "Unit_Name_ZWKF";
		}
	}

	internal static bool IsReserved(ElevatorButtonType type)
	{
		if (type != ElevatorButtonType.ReservedLeft && type != ElevatorButtonType.ReservedCenter && type != ElevatorButtonType.ReservedRight && type != ElevatorButtonType.AnomalyFloor)
		{
			return type == ElevatorButtonType.BackroomsFloor;
		}
		return true;
	}

	public void SetPressedMaterial(bool pressed, bool currentFloor = false)
	{
		if (!ClassroomManager.IsClassroomFloor((int)buttonType))
		{
			return;
		}
		if (buttonRenderer == null)
		{
			buttonRenderer = GetComponent<Renderer>();
			if (buttonRenderer == null)
			{
				buttonRenderer = GetComponentInChildren<Renderer>(includeInactive: true);
			}
		}
		Material material = ((!currentFloor) ? (pressed ? confirmMaterial : defaultMaterial) : ((currentFloorMaterial != null) ? currentFloorMaterial : defaultMaterial));
		if (buttonRenderer != null && material != null && buttonRenderer.sharedMaterial != material)
		{
			buttonRenderer.sharedMaterial = material;
		}
	}
}
