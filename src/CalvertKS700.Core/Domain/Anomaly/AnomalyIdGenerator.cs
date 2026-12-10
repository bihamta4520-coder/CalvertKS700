namespace CalvertKS700.Core.Domain.Anomaly;

/// <summary>
/// Generates stable, human-readable anomaly IDs in format ANOMALY-XXXX
/// Thread-safe implementation
/// </summary>
public sealed class AnomalyIdGenerator
{
    private int _counter = 0;
    private readonly object _lock = new();

    /// <summary>
    /// Creates a new generator starting at 1
    /// </summary>
    public AnomalyIdGenerator() { }

    /// <summary>
    /// Creates a generator with a specific starting counter
    /// </summary>
    public AnomalyIdGenerator(int startCounter)
    {
        _counter = Math.Max(0, startCounter - 1);
    }

    /// <summary>
    /// Generates the next anomaly ID
    /// </summary>
    public string GenerateNext()
    {
        lock (_lock)
        {
            _counter++;
            return FormatId(_counter);
        }
    }

    /// <summary>
    /// Generates multiple IDs at once
    /// </summary>
    public IReadOnlyList<string> GenerateNext(int count)
    {
        if (count <= 0) return Array.Empty<string>();

        lock (_lock)
        {
            var ids = new string[count];
            for (int i = 0; i < count; i++)
            {
                _counter++;
                ids[i] = FormatId(_counter);
            }
            return ids;
        }
    }

    /// <summary>
    /// Gets the next ID without incrementing (peek)
    /// </summary>
    public string PeekNext()
    {
        lock (_lock)
        {
            return FormatId(_counter + 1);
        }
    }

    /// <summary>
    /// Resets the counter to a specific value
    /// </summary>
    public void Reset(int newCounter = 0)
    {
        lock (_lock)
        {
            _counter = Math.Max(0, newCounter - 1);
        }
    }

    /// <summary>
    /// Sets the counter based on existing anomaly IDs
    /// </summary>
    public void InitializeFromExisting(IEnumerable<string> existingIds)
    {
        lock (_lock)
        {
            var maxNumber = 0;
            foreach (var id in existingIds)
            {
                if (TryParseNumber(id, out var number))
                {
                    maxNumber = Math.Max(maxNumber, number);
                }
            }
            _counter = maxNumber;
        }
    }

    /// <summary>
    /// Current counter value (number of IDs generated)
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _counter;
            }
        }
    }

    private static string FormatId(int number)
    {
        return $"ANOMALY-{number:D4}";
    }

    private static bool TryParseNumber(string id, out int number)
    {
        number = 0;
        if (string.IsNullOrWhiteSpace(id) || !id.StartsWith("ANOMALY-"))
            return false;

        var numberPart = id[8..];
        return int.TryParse(numberPart, out number);
    }
}