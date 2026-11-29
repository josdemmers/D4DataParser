using D4DataParser.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.Interfaces
{
    public interface IGameDataManager
    {
        List<string> Binaries { get; }
        List<string> Json { get; }

        void SaveGameData();
    }
}
