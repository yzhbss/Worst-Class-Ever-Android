using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbRandomPool
	{
		private readonly Dictionary<int, RandomPool> _dataMap;

		private readonly List<RandomPool> _dataList;

		public Dictionary<int, RandomPool> DataMap => _dataMap;

		public List<RandomPool> DataList => _dataList;

		public RandomPool this[int key] => _dataMap[key];

		public TbRandomPool(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, RandomPool>(count);
			_dataList = new List<RandomPool>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				RandomPool randomPool = RandomPool.DeserializeRandomPool(child);
				_dataList.Add(randomPool);
				_dataMap.Add(randomPool.Id, randomPool);
			}
		}

		public RandomPool GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public RandomPool Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (RandomPool data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
