namespace IndigoMovieManager.Services
{
    internal static class FunctionKeyGesture
    {
        public const int VkF12 = 0x7B;
        public const int LlkhfUp = 0x80;

        public static bool IsUnmodifiedF12KeyDown(
            int virtualKey,
            int flags,
            bool shift,
            bool control,
            bool alt,
            bool windows)
        {
            if (virtualKey != VkF12)
            {
                return false;
            }

            if ((flags & LlkhfUp) != 0)
            {
                return false;
            }

            return !shift && !control && !alt && !windows;
        }
    }
}
