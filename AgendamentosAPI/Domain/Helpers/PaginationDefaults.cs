namespace AgendamentosAPI.Domain.Helpers;

public static class PaginationDefaults
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 25;

    public static int NormalizePage(int page) =>
        page < DefaultPage ? DefaultPage : page;

    public static int NormalizePageSize(int? pageSize) =>
        pageSize switch
        {
            null or < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => pageSize.Value
        };
}