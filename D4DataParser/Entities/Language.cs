using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.Entities
{
    public class Language
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = false;
    }
}
