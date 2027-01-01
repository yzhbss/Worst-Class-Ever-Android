using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusSignalCountdown : MonoBehaviour
{
	[SerializeField]
	private bool greenWhileWalking;

	[SerializeField]
	private GameObject redLamp;

	[SerializeField]
	private GameObject greenLamp;

	[SerializeField]
	private MeshFilter[] tens;

	[SerializeField]
	private MeshFilter[] ones;

	[SerializeField]
	private Mesh[] digits;

	[SerializeField]
	private Material redDigits;

	[SerializeField]
	private Material greenDigits;

	private Renderer[] tensRenderers;

	private Renderer[] onesRenderers;

	private bool? showingGreen;

	private void Awake()
	{
		if (!showingGreen.HasValue)
		{
			SetWalk(walk: false);
			Show(0);
		}
	}

	internal void SetWalk(bool walk)
	{
		bool flag = greenWhileWalking == walk;
		if (redLamp != null)
		{
			redLamp.SetActive(!flag);
		}
		if (greenLamp != null)
		{
			greenLamp.SetActive(flag);
		}
		if (showingGreen != flag)
		{
			if (tensRenderers == null)
			{
				tensRenderers = CollectRenderers(tens);
			}
			if (onesRenderers == null)
			{
				onesRenderers = CollectRenderers(ones);
			}
			showingGreen = flag;
			Material sharedMaterial = (flag ? greenDigits : redDigits);
			Renderer[] array = tensRenderers;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].sharedMaterial = sharedMaterial;
			}
			array = onesRenderers;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].sharedMaterial = sharedMaterial;
			}
		}
	}

	internal void Show(int seconds)
	{
		bool flag = seconds > 0;
		if (flag)
		{
			MeshFilter[] array = tens;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].sharedMesh = digits[seconds / 10];
			}
			array = ones;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].sharedMesh = digits[seconds % 10];
			}
		}
		if (tensRenderers != null)
		{
			Renderer[] array2 = tensRenderers;
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i].enabled = flag;
			}
		}
		if (onesRenderers != null)
		{
			Renderer[] array2 = onesRenderers;
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i].enabled = flag;
			}
		}
	}

	private static Renderer[] CollectRenderers(MeshFilter[] filters)
	{
		Renderer[] array = new Renderer[filters.Length];
		for (int i = 0; i < filters.Length; i++)
		{
			array[i] = filters[i].GetComponent<MeshRenderer>();
		}
		return array;
	}
}
