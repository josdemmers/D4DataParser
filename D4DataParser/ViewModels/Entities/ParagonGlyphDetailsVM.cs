using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities.Output;

namespace D4DataParser.ViewModels.Entities
{
    public class ParagonGlyphDetailsVM : ObservableObject
    {
        private readonly ParagonGlyphInfo _paragonGlyphInfo;

        // Start of Constructors region

        #region Constructors

        public ParagonGlyphDetailsVM(ParagonGlyphInfo paragonGlyphInfo)
        {
            _paragonGlyphInfo = paragonGlyphInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdName => _paragonGlyphInfo.IdName;

        public string Name => _paragonGlyphInfo.Name;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
