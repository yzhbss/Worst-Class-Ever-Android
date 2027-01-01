using System.Collections.Generic;
using Luban;

namespace cfg
{
	public sealed class RandomPool : BeanBase
	{
		public readonly int Id;

		public readonly int RewardCountMin;

		public readonly int RewardCountMax;

		public readonly List<int> Pool;

		public readonly List<int> Weights;

		public readonly int RewardCountMin2;

		public readonly int RewardCountMax2;

		public readonly List<int> Pool2;

		public readonly List<int> Weights2;

		public const int __ID__ = 2108994463;

		public RandomPool(JSONNode _buf)
		{
			if (!_buf["Id"].IsNumber)
			{
				throw new SerializationException();
			}
			Id = _buf["Id"];
			if (!_buf["RewardCountMin"].IsNumber)
			{
				throw new SerializationException();
			}
			RewardCountMin = _buf["RewardCountMin"];
			if (!_buf["RewardCountMax"].IsNumber)
			{
				throw new SerializationException();
			}
			RewardCountMax = _buf["RewardCountMax"];
			JSONNode jSONNode = _buf["Pool"];
			if (!jSONNode.IsArray)
			{
				throw new SerializationException();
			}
			Pool = new List<int>(jSONNode.Count);
			foreach (JSONNode child in jSONNode.Children)
			{
				if (!child.IsNumber)
				{
					throw new SerializationException();
				}
				int item = child;
				Pool.Add(item);
			}
			JSONNode jSONNode2 = _buf["Weights"];
			if (!jSONNode2.IsArray)
			{
				throw new SerializationException();
			}
			Weights = new List<int>(jSONNode2.Count);
			foreach (JSONNode child2 in jSONNode2.Children)
			{
				if (!child2.IsNumber)
				{
					throw new SerializationException();
				}
				int item2 = child2;
				Weights.Add(item2);
			}
			if (!_buf["RewardCountMin2"].IsNumber)
			{
				throw new SerializationException();
			}
			RewardCountMin2 = _buf["RewardCountMin2"];
			if (!_buf["RewardCountMax2"].IsNumber)
			{
				throw new SerializationException();
			}
			RewardCountMax2 = _buf["RewardCountMax2"];
			JSONNode jSONNode3 = _buf["Pool2"];
			if (!jSONNode3.IsArray)
			{
				throw new SerializationException();
			}
			Pool2 = new List<int>(jSONNode3.Count);
			foreach (JSONNode child3 in jSONNode3.Children)
			{
				if (!child3.IsNumber)
				{
					throw new SerializationException();
				}
				int item3 = child3;
				Pool2.Add(item3);
			}
			JSONNode jSONNode4 = _buf["Weights2"];
			if (!jSONNode4.IsArray)
			{
				throw new SerializationException();
			}
			Weights2 = new List<int>(jSONNode4.Count);
			foreach (JSONNode child4 in jSONNode4.Children)
			{
				if (!child4.IsNumber)
				{
					throw new SerializationException();
				}
				int item4 = child4;
				Weights2.Add(item4);
			}
		}

		public static RandomPool DeserializeRandomPool(JSONNode _buf)
		{
			return new RandomPool(_buf);
		}

		public override int GetTypeId()
		{
			return 2108994463;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] obj = new string[19]
			{
				"{ Id:", null, null, null, null, null, null, null, null, null,
				null, null, null, null, null, null, null, null, null
			};
			int id = Id;
			obj[1] = id.ToString();
			obj[2] = ",RewardCountMin:";
			id = RewardCountMin;
			obj[3] = id.ToString();
			obj[4] = ",RewardCountMax:";
			id = RewardCountMax;
			obj[5] = id.ToString();
			obj[6] = ",Pool:";
			obj[7] = StringUtil.CollectionToString(Pool);
			obj[8] = ",Weights:";
			obj[9] = StringUtil.CollectionToString(Weights);
			obj[10] = ",RewardCountMin2:";
			id = RewardCountMin2;
			obj[11] = id.ToString();
			obj[12] = ",RewardCountMax2:";
			id = RewardCountMax2;
			obj[13] = id.ToString();
			obj[14] = ",Pool2:";
			obj[15] = StringUtil.CollectionToString(Pool2);
			obj[16] = ",Weights2:";
			obj[17] = StringUtil.CollectionToString(Weights2);
			obj[18] = ",}";
			return string.Concat(obj);
		}
	}
}
