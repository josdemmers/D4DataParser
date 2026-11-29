using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities.Output;
using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.ViewModels.Entities
{
    public class RuneDetailsVM : ObservableObject
    {
        private readonly RuneInfo _runeInfo;

        // Start of Constructors region

        #region Constructors

        public RuneDetailsVM(RuneInfo runeInfo)
        {
            _runeInfo = runeInfo;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string IdSno => _runeInfo.IdSno;

        public string IdName => _runeInfo.IdName;

        public string RuneType => _runeInfo.RuneType;

        public string Name => _runeInfo.Name;

        public string Description => _runeInfo.Description;

        public string DescriptionClean => _runeInfo.DescriptionClean;

        public string RuneDescription => _runeInfo.RuneDescription;

        public string RuneOverflowBehavior => _runeInfo.RuneOverflowBehavior;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
