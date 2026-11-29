using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.ViewModels.Entities
{
    public class LanguageVM : ObservableObject
    {
        private readonly Language _language;

        // Start of Constructors region

        #region Constructors

        public LanguageVM(Language language)
        {
            _language = language;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string Id
        {
            get => _language.Id;
        }

        public bool IsEnabled
        {
            get => _language.IsEnabled;
            set
            {
                if (_language.IsEnabled == value) return;

                _language.IsEnabled = value;
                OnPropertyChanged();
            }
        }

        public Language Model
        {
            get => _language;
        }

        public string Name
        {
            get => _language.Name;
        }


        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
