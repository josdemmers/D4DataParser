using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities.Output;

namespace D4DataParser.ViewModels.Entities
{
    public class SigilDetailsVM : ObservableObject
    {
        private readonly SigilInfo _sigilInfo;

        // Start of Constructors region

        #region Constructors

        public SigilDetailsVM(SigilInfo sigilInfo)
        {
            _sigilInfo = sigilInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdSno => _sigilInfo.IdSno;

        public string IdName => _sigilInfo.IdName;

        public string Name => _sigilInfo.Name;

        public string Description => _sigilInfo.Description;

        public string DungeonZoneInfo => _sigilInfo.DungeonZoneInfo;

        public bool IsSeasonal => _sigilInfo.IsSeasonal;

        public string Type => _sigilInfo.Type;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
