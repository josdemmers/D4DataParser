using System;
using System.Collections.Generic;
using System.Text;
using D4DataParser.Entities.Output;

namespace D4DataParser.ViewModels.Entities
{
    public class AspectDetailsVM
    {
        private readonly AspectInfo _aspectInfo;

        // Start of Constructors region

        #region Constructors

        public AspectDetailsVM(AspectInfo aspectInfo)
        {
            _aspectInfo = aspectInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdSno => _aspectInfo.IdSno;

        public string IdName => _aspectInfo.IdName;

        public string Name => _aspectInfo.Name;

        public string Category => _aspectInfo.Category;

        public string Description => _aspectInfo.Description;

        public int MagicType => _aspectInfo.MagicType;

        /// <summary>
        /// The allowed player classes (see <see cref="AspectInfo.AllowedForPlayerClass"/>) as a list of numbers.
        /// </summary>
        public string AllowedForPlayerClass => string.Join(", ", _aspectInfo.AllowedForPlayerClass);

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
