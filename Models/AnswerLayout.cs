using System;
using System.Collections.Generic;
using System.Text;

namespace Generator_sprawdzianów.Models
{
    public enum AnswerLayout
    {
        OnePerLine,
        TwoColumns,
        InlineWithQuestion,  // ⭐ NOWY LAYOUT        
        Inline,
        InlineWithSeparator,
        TrueFalseTable,
        Matching,
    }

}

