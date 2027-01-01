using System.IO;
using UnityEngine;

/// <summary>
/// 移植版昵称（v2：支持外部文件覆盖，改名字不用重装）
///
/// 优先级：
///   1. persistentDataPath/nickname.txt   ← 手机装好后随时改
///   2. PlayerPrefs("Port.Nickname")      ← 首次运行自动生成
///   3. 默认「同学+4位随机数」
///
/// Android 上的文件路径：
///   /storage/emulated/0/Android/data/com.funcore.worstclassever/files/nickname.txt
/// 电脑推送：
///   adb push nickname.txt /sdcard/Android/data/com.funcore.worstclassever/files/nickname.txt
/// 改完重启游戏（或退出房间重进）即可生效。
/// </summary>
public static class PortNickname
{
    private const string Key = "Port.Nickname";
    private const string FileName = "nickname.txt";
    private const int MaxLength = 12;

    private static string _cached;
    private static float _cacheTime = -999f;
    private static float _fileStamp = -1f;

    public static string Value
    {
        get { return Resolve(); }
        set
        {
            string v = Sanitize(value);
            if (string.IsNullOrEmpty(v)) v = "同学" + Random.Range(1000, 10000);
            _cached = v;
            _cacheTime = Time.unscaledTime;
            PlayerPrefs.SetString(Key, v);
            PlayerPrefs.Save();
            TryWriteFile(v);
        }
    }

    /// <summary>把昵称写进 nickname.txt，保证下次读取（文件优先级最高）不会被旧值覆盖。</summary>
    private static void TryWriteFile(string v)
    {
        try
        {
            string path = FilePath;
            File.WriteAllText(path, v, new System.Text.UTF8Encoding(false));
            _fileStamp = File.GetLastWriteTimeUtc(path).Ticks;
        }
        catch (System.Exception e)
        {
        }
    }

    /// <summary>昵称文件路径（方便在 UI 里显示给玩家看）。</summary>
    public static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, FileName); }
    }

    private static string Resolve()
    {
        // 文件热更新：文件变了立刻生效，不用重启
        try
        {
            string path = FilePath;
            if (File.Exists(path))
            {
                float stamp = File.GetLastWriteTimeUtc(path).Ticks;
                if (stamp != _fileStamp)
                {
                    _fileStamp = stamp;
                    string fromFile = File.ReadAllText(path, System.Text.Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(fromFile))
                    {
                        _cached = Sanitize(fromFile);
                        _cacheTime = Time.unscaledTime;
                        PlayerPrefs.SetString(Key, _cached);
                        PlayerPrefs.Save();
                    }
                }
                if (!string.IsNullOrEmpty(_cached)) return _cached;
            }
        }
        catch (System.Exception e)
        {
        }

        if (!string.IsNullOrEmpty(_cached) && Time.unscaledTime - _cacheTime < 2f) return _cached;

        string v = PlayerPrefs.GetString(Key, string.Empty);
        if (string.IsNullOrEmpty(v))
        {
            v = "同学" + Random.Range(1000, 10000);
            PlayerPrefs.SetString(Key, v);
            PlayerPrefs.Save();
        }
        _cached = v;
        _cacheTime = Time.unscaledTime;
        return v;
    }

    private static string Sanitize(string s)
    {
        s = (s ?? string.Empty).Trim().Replace("\r", string.Empty).Replace("\n", string.Empty);
        if (s.Length > MaxLength) s = s.Substring(0, MaxLength);
        return s;
    }
}
