namespace TodoApi.Models;

/// <summary>
/// Member order defines sort order (Low < Medium < High) — this enum is stored
/// as its numeric value so ORDER BY follows urgency, not alphabet.
/// </summary>
public enum TodoPriority
{
    Low,
    Medium,
    High,
}
