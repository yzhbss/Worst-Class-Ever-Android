using UnityEngine;

[DefaultExecutionOrder(10000)]
public class CameraDirectFollowTest : MonoBehaviour
{
	public Transform target;

	private void LateUpdate()
	{
		if (!(target == null))
		{
			base.transform.SetPositionAndRotation(target.position, target.rotation);
		}
	}
}
