using D4DataParser.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.Interfaces
{
    public interface ILanguageManager
    {
        List<Language> Languages { get; }

        void SaveLanguages();
    }
}
