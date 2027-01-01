using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbItem
	{
		private readonly Dictionary<int, Item> _dataMap;

		private readonly List<Item> _dataList;

		public Dictionary<int, Item> DataMap => _dataMap;

		public List<Item> DataList => _dataList;

		public Item this[int key] => _dataMap[key];

		public TbItem(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Item>(count);
			_dataList = new List<Item>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Item item = Item.DeserializeItem(child);
				_dataList.Add(item);
				_dataMap.Add(item.Id, item);
			}
		}

		public Item GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Item Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Item data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
