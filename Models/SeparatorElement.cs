using System;
using System.Collections.Generic;
using System.Text;

namespace Generator_sprawdzianów.Models
{
    public class SeparatorElement : PdfElement
    {
        public string DisplayName => "Separator";
        public override string Label => "Separator";
    }
}
