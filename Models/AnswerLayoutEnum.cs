using System;
using System.Collections.Generic;

namespace Generator_sprawdzianów.Models
{
    public static class AnswerLayoutEnum
    {
        public static IEnumerable<AnswerLayout> Values =>
            (AnswerLayout[])Enum.GetValues(typeof(AnswerLayout));
    }
}