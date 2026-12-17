namespace AgendamentosAPI.Domain.Exceptions;

public class ConflictException : Exception
{
    public IReadOnlyDictionary<string, object?> Details { get; }

    public ConflictException(string message, IDictionary<string, object?>? details = null)
        : base(message)
    {
        if (details is null)
        {
            Details = new Dictionary<string, object?>();
        }
        else
        {
            Details = new Dictionary<string, object?>(details);
        }
    }
}