using System;

[AttributeUsage(AttributeTargets.Class)]
public class SceneAttribute : Attribute
{
	public ESceneKind SceneKind { get; private set; }

	public SceneAttribute(ESceneKind sceneKind)
	{
		SceneKind = sceneKind;
	}
}
