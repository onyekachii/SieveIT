namespace SeiveIT.Utilities
{
    public static class SearchPattern
    {
        public static string Contains(string text) =>
            "%" + text.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

        public static string Match(params string[] columns) =>
            "(" + string.Join(" OR ", columns.Select(c => $"{c} LIKE ? ESCAPE '\\'")) + ")";
    }
}
