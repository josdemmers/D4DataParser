using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities;
using D4DataParser.Mappings;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace D4DataParser.ViewModels.Entities
{
    public class ItemTypeDetailsVM : ObservableObject
    {
        private readonly ItemTypeDetails _itemTypeDetails;

        // Start of Constructors region

        #region Constructors

        public ItemTypeDetailsVM(ItemTypeDetails itemTypeDetails)
        {
            _itemTypeDetails = itemTypeDetails;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string FileName => _itemTypeDetails.FileName;

        public string FileNameLocalisation => _itemTypeDetails.FileNameLocalisation;

        /// <summary>
        /// The English (enUS) name of the item type. Empty when there is no enUS localisation file, or
        /// when enUS is not an enabled language.
        /// </summary>
        public string DisplayName => _itemTypeDetails.DisplayName;

        public int SnoId => _itemTypeDetails.SnoId;

        public string Type => _itemTypeDetails.Type;

        public List<int> ItemLabels => _itemTypeDetails.ItemLabels;

        public string ItemLabelsText => string.Join(", ", _itemTypeDetails.ItemLabels);

        /// <summary>
        /// The names of the item labels. An id that is not in the mapping is shown as its number.
        /// </summary>
        public string ItemLabelNamesText => string.Join(", ", _itemTypeDetails.ItemLabels
            .Select(id => GeneratedMappings.ItemLabels.TryGetValue(id, out var name) ? name : id.ToString()));

        public ItemTypeDetails Model => _itemTypeDetails;

        public List<int> UsableByClass => _itemTypeDetails.UsableByClass;

        public string UsableByClassText => string.Join(", ", _itemTypeDetails.UsableByClass);

        /// <summary>
        /// The names of the classes that can use the item. The list holds one 0/1 flag per class, the index
        /// is the class id. A class id that is not in the mapping is shown as "Class [id]".
        /// </summary>
        public string UsableByClassNamesText => string.Join(", ", _itemTypeDetails.UsableByClass
            .Select((flag, id) => (flag, id))
            .Where(x => x.flag != 0)
            .Select(x => GeneratedMappings.PlayerClasses.TryGetValue(x.id, out var name) ? name : $"Class {x.id}"));

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        #endregion

    }
}
