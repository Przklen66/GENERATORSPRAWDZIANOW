using System;
using System.Collections.Generic;
using System.Text;

namespace Generator_sprawdzianów.Models
{
    public interface ICloneablePdfElement
    {
        PdfElement Clone();
    }
}