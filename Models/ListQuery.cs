namespace SeiveIT.Models
{
    public record PagedResult<T>(List<T> Items, int Total);

    public record SortOption(string Name, string OrderBy);

    public static class SortOptions
    {
        public static readonly IReadOnlyList<SortOption> Projects =
        [
            new("Newest date", "Date DESC, Id DESC"),
            new("Oldest date", "Date, Id"),
            new("Title A to Z", "Title COLLATE NOCASE, Id"),
            new("Title Z to A", "Title COLLATE NOCASE DESC, Id DESC"),
        ];

        public static readonly IReadOnlyList<SortOption> Outcrops =
        [
            .. Projects,
            new("Formation", "Formation COLLATE NOCASE, Title COLLATE NOCASE, Id"),
            new("Highest altitude", "Altitude DESC, Id DESC"),
            new("Lowest altitude", "Altitude, Id"),
        ];
    }
}
