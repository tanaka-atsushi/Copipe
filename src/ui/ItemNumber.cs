namespace Copipe.UI
{
    /// <summary>定型文の 1 階層の枠に付ける番号。1 から順。</summary>
    public static class ItemNumber
    {
        public static string Label(int index)
        {
            if (index < 0) { return null; }
            return (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
