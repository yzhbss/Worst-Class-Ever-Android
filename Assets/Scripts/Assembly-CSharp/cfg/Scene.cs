using Luban;

namespace cfg
{
	public sealed class Scene : BeanBase
	{
		public readonly int Id;

		public readonly int SceneType;

		public readonly string Path;

		public const int __ID__ = 79702124;

		public Scene(JSONNode _buf)
		{
			if (!_buf["Id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["Id"];
			if (!_buf["SceneType"].IsNumber)
			{
				throw new SerializationException();
			}
			SceneType = _buf["SceneType"];
			if (!_buf["Path"].IsString)
			{
				throw new SerializationException();
			}
			Path = _buf["Path"];
		}

		public static Scene DeserializeScene(JSONNode _buf)
		{
			return new Scene(_buf);
		}

		public override int GetTypeId()
		{
			return 79702124;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[7] { "{ Id:", null, null, null, null, null, null };
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",SceneType:";
			id = SceneType;
			obj[3] = id.ToString();
			obj[4] = ",Path:";
			obj[5] = Path;
			obj[6] = ",}";
			return string.Concat(obj);
		}
	}
}
