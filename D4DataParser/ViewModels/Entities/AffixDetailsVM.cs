using D4DataParser.Entities.Output;
using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.ViewModels.Entities
{
    public class AffixDetailsVM
    {
        private readonly AffixInfo _affixInfo;

        // Start of Constructors region

        #region Constructors

        public AffixDetailsVM(AffixInfo affixInfo)
        {
            _affixInfo = affixInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdSno => _affixInfo.IdSno;

        public string IdName => _affixInfo.IdName;

        public int AffixType => _affixInfo.AffixType;

        public int Category => _affixInfo.Category;

        public int Flags => _affixInfo.Flags;

        public int MagicType => _affixInfo.MagicType;

        public bool IsTemperingAvailable => _affixInfo.IsTemperingAvailable;

        /// <summary>
        /// The allowed player classes (see <see cref="AffixInfo.AllowedForPlayerClass"/>) as a list of numbers.
        /// </summary>
        public string AllowedForPlayerClass => string.Join(", ", _affixInfo.AllowedForPlayerClass);

        public string TuningPrisms => string.Join(", ", _affixInfo.TuningPrisms);

        public string Description => _affixInfo.Description;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
