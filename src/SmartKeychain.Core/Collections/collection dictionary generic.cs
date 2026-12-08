namespace SmartKeychain.Core.Collections;

using SmartKeychain.Core.Models;

public class MediaLibrary
{

    private readonly List<MediaTrackInfo> _tracks = new List<MediaTrackInfo>();

    private readonly Dictionary<string, MediaTrackInfo> _indexByTitle =
        new Dictionary<string, MediaTrackInfo>(StringComparer.OrdinalIgnoreCase);

    public int Count => _tracks.Count;

    public IReadOnlyList<MediaTrackInfo> All => _tracks.AsReadOnly();

    public void Add(MediaTrackInfo track)
    {
        if (track is null) throw new ArgumentNullException(nameof(track));
        _tracks.Add(track);
        _indexByTitle[track.Title] = track;
    }

   
    public MediaTrackInfo? GetByTitle(string title)
    {
        return _indexByTitle.TryGetValue(title, out MediaTrackInfo? found) ? found : null;
    }

    public List<MediaTrackInfo> FindByArtist(string artist)
    {
        return _tracks.FindAll(t =>
            string.Equals(t.Artist, artist, StringComparison.OrdinalIgnoreCase));
    }

    public bool Remove(string title)
    {
        if (!_indexByTitle.TryGetValue(title, out MediaTrackInfo? track)) return false;
        _tracks.Remove(track);
        return _indexByTitle.Remove(title);
    }
}

public class EmotionCommandRegistry
{
    private readonly Dictionary<RobotEmotion, string> _commandMap;

    public EmotionCommandRegistry()
    {
        _commandMap = new Dictionary<RobotEmotion, string>
        {
            { RobotEmotion.Normal,  "FACE:NORMAL" },
            { RobotEmotion.Happy,   "FACE:HAPPY" },
            { RobotEmotion.Sleepy,  "FACE:SLEEPY" },
            { RobotEmotion.Blink,   "FACE:BLINK" },
            { RobotEmotion.Wink,    "FACE:WINK" },
            { RobotEmotion.Dizzy,   "FACE:DIZZY" },
            { RobotEmotion.Jamming, "FACE:JAMMING" }
        };
    }

    public void Register(RobotEmotion emotion, string command) => _commandMap[emotion] = command;

    public string? GetCommand(RobotEmotion emotion)
    {
        return _commandMap.TryGetValue(emotion, out string? command) ? command : null;
    }
}
public class RecentHistory<T>
{
    private readonly List<T> _items = new List<T>();
    private readonly int _maxItems;

    public RecentHistory(int maxItems = 5)
    {
        _maxItems = maxItems < 1 ? 1 : maxItems;
    }

    public int Count => _items.Count;

    public void Push(T newItem)
    {
        _items.Add(newItem);
        if (_items.Count > _maxItems) _items.RemoveAt(0);
    }

    public IReadOnlyList<T> GetAll() => _items.AsReadOnly();
}

public static class CollectionQuery
{
    public static T? FindFirst<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        foreach (T item in source)
        {
            if (predicate(item)) return item;
        }
        return default; 
    }
}
