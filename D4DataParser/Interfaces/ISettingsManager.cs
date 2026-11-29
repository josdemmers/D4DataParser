using System;
using System.Collections.Generic;
using System.Text;
using D4DataParser.Entities;

namespace D4DataParser.Interfaces
{
    public interface ISettingsManager
    {
        SettingsApp Settings { get; }

        void LoadSettings();
        void SaveSettings();
    }
}
