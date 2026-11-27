using System.Text.Json;

namespace Makany.Web.Services;

/// <summary>Units selected for side-by-side comparison, kept in the session (FR-22, 2 to 4 units).</summary>
public class CompareList
{
    private const string SessionKey = "compare.unit.ids";
    public const int MaxUnits = 4;

    private readonly ISession _session;

    public CompareList(IHttpContextAccessor accessor)
    {
        _session = accessor.HttpContext?.Session ?? throw new InvalidOperationException("Session is not available.");
    }

    public List<int> Get()
    {
        var raw = _session.GetString(SessionKey);
        if (string.IsNullOrEmpty(raw)) return new List<int>();
        try { return JsonSerializer.Deserialize<List<int>>(raw) ?? new List<int>(); }
        catch { return new List<int>(); }
    }

    public bool Contains(int unitId) => Get().Contains(unitId);

    /// <summary>Returns false when the list is already full (4 units).</summary>
    public bool Add(int unitId)
    {
        var ids = Get();
        if (ids.Contains(unitId)) return true;
        if (ids.Count >= MaxUnits) return false;
        ids.Add(unitId);
        Save(ids);
        return true;
    }

    public void Remove(int unitId)
    {
        var ids = Get();
        ids.Remove(unitId);
        Save(ids);
    }

    public void Clear() => _session.Remove(SessionKey);

    private void Save(List<int> ids) => _session.SetString(SessionKey, JsonSerializer.Serialize(ids));
}
