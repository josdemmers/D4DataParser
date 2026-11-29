using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities.Output;

namespace D4DataParser.ViewModels.Entities
{
    public class ParagonBoardDetailsVM : ObservableObject
    {
        private readonly ParagonBoardInfo _paragonBoardInfo;

        // Start of Constructors region

        #region Constructors

        public ParagonBoardDetailsVM(ParagonBoardInfo paragonBoardInfo)
        {
            _paragonBoardInfo = paragonBoardInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdName => _paragonBoardInfo.IdName;

        public string Name => _paragonBoardInfo.Name;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
