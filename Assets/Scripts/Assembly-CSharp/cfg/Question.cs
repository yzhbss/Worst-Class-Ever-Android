using System.Collections.Generic;
using Luban;

namespace cfg
{
	public sealed class Question : BeanBase
	{
		public readonly int Id;

		public readonly string Describe;

		public readonly List<string> Answer;

		public readonly int TrueAnswer;

		public const int __ID__ = -1101225978;

		public Question(JSONNode _buf)
		{
			if (!_buf["Id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["Id"];
			if (!_buf["Describe"].IsString)
			{
				throw new SerializationException();
			}
			Describe = _buf["Describe"];
			JSONNode jSONNode = _buf["Answer"];
			if (!jSONNode.IsArray)
			{
				throw new SerializationException();
			}
			Answer = new List<string>(jSONNode.Count);
			foreach (JSONNode child in jSONNode.Children)
			{
				if (!child.IsString)
				{
					throw new SerializationException();
				}
				string item = child;
				Answer.Add(item);
			}
			if (!_buf["TrueAnswer"].IsNumber)
			{
				throw new SerializationException();
			}
			TrueAnswer = _buf["TrueAnswer"];
		}

		public static Question DeserializeQuestion(JSONNode _buf)
		{
			return new Question(_buf);
		}

		public override int GetTypeId()
		{
			return -1101225978;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[9] { "{ Id:", null, null, null, null, null, null, null, null };
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",Describe:";
			obj[3] = Describe;
			obj[4] = ",Answer:";
			obj[5] = StringUtil.CollectionToString(Answer);
			obj[6] = ",TrueAnswer:";
			id = TrueAnswer;
			obj[7] = id.ToString();
			obj[8] = ",}";
			return string.Concat(obj);
		}
	}
}
