using System;
using System.Collections.Generic;

namespace Generator_sprawdzianów.Models
{
    public static class TextAlignmentOptionEnum
    {
        public static IEnumerable<TextAlignmentOption> Values =>
            (TextAlignmentOption[])Enum.GetValues(typeof(TextAlignmentOption));
    }
}
