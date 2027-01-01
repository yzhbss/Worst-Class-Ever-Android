using UnityEngine;

public class SwitchWallDes : MonoBehaviour
{
	[SerializeField]
	private Material mChineseMat;

	[SerializeField]
	private Material mEnglishMat;

	[SerializeField]
	private MeshRenderer mMeshRenderer;

	private bool hasStarted;

	private void Start()
	{
		hasStarted = true;
		SetMaterial();
	}

	private void OnEnable()
	{
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
		if (hasStarted)
		{
			SetMaterial();
		}
	}

	private void OnDisable()
	{
		MsgCenter.UnRegister(1001, this);
	}

	private void OnSettingChanged(ESettingType type, string value)
	{
		if (type == ESettingType.Language)
		{
			SetMaterial();
		}
	}

	private void SetMaterial()
	{
		if (mMeshRenderer == null)
		{
			mMeshRenderer = GetComponent<MeshRenderer>();
		}
		if (SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage() == ELanguage.zh)
		{
			mMeshRenderer.material = mChineseMat;
		}
		else
		{
			mMeshRenderer.material = mEnglishMat;
		}
	}
}
