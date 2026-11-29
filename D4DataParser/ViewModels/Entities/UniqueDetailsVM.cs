using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities.Output;

namespace D4DataParser.ViewModels.Entities
{
    public class UniqueDetailsVM : ObservableObject
    {
        private readonly UniqueInfo _uniqueInfo;


        // Start of Constructors region

        #region Constructors

        public UniqueDetailsVM(UniqueInfo uniqueInfo)
        {
            _uniqueInfo = uniqueInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdSno => _uniqueInfo.IdSno;

        public string IdName => _uniqueInfo.IdName;

        public string IdNameItem => _uniqueInfo.IdNameItem;

        public string IdNameItemActor => _uniqueInfo.IdNameItemActor;

        public string Name => _uniqueInfo.Name;

        public string Description => _uniqueInfo.Description;

        public int MagicType => _uniqueInfo.MagicType;

        /// <summary>
        /// The allowed player classes (see <see cref="UniqueInfo.AllowedForPlayerClass"/>) as a list of numbers.
        /// </summary>
        public string AllowedForPlayerClass => string.Join(", ", _uniqueInfo.AllowedForPlayerClass);

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion
    }
}
