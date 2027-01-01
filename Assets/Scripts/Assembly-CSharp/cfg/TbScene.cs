using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbScene
	{
		private readonly Dictionary<int, Scene> _dataMap;

		private readonly List<Scene> _dataList;

		public Dictionary<int, Scene> DataMap => _dataMap;

		public List<Scene> DataList => _dataList;

		public Scene this[int key] => _dataMap[key];

		public TbScene(JSONNode _buf)
		{
			int count = _buf.Count;
			_dataMap = new Dictionary<int, Scene>(count);
			_dataList = new List<Scene>(count);
			foreach (JSONNode child in _buf.Children)
			{
				if (!child.IsObject)
				{
					throw new SerializationException();
				}
				Scene scene = Scene.DeserializeScene(child);
				_dataList.Add(scene);
				_dataMap.Add(scene.Id, scene);
			}
		}

		public Scene GetOrDefault(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public Scene Get(int key)
		{
			if (!_dataMap.TryGetValue(key, out var value))
			{
				return null;
			}
			return value;
		}

		public void ResolveRef(Tables tables)
		{
			foreach (Scene data in _dataList)
			{
				data.ResolveRef(tables);
			}
		}
	}
}
