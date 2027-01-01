using System;

[Serializable]
public struct SceneData
{
	public int ID { get; private set; }

	public string Name { get; private set; }

	public SceneData(int id, string name)
	{
		this = default;
		ID = id;
		Name = name;
	}

	public override readonly string ToString()
	{
		return $"ID={ID}, Name={Name}";
	}
}
