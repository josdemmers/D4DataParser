using D4DataParser.Entities.Json;
using D4DataParser.Mappings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace D4DataParser.Entities
{
    public class ItemTypeDetails
    {
        private readonly ItemTypeMeta _itemTypeMeta;

        // Start of Constructors region

        #region Constructors

        public ItemTypeDetails(ItemTypeMeta itemTypeMeta)
        {
            _itemTypeMeta = itemTypeMeta;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string FileName => _itemTypeMeta.FileName;

        /// <summary>
        /// The name of the localisation (string list) file of this item type, for example
        /// "ItemType_Amulet.stl.json". The file is in the [language]_Text\meta\StringList folder of each
        /// language. Empty when the file does not exist, see <see cref="GetFileNameLocalisation"/>.
        /// </summary>
        public string FileNameLocalisation { get; set; } = string.Empty;

        /// <summary>
        /// The English (enUS) name of this item type. Empty when there is no enUS localisation file.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        public int SnoId => _itemTypeMeta.SnoId;

        public string Type => _itemTypeMeta.Type;

        public List<int> ItemLabels => _itemTypeMeta.ItemLabels;

        public ItemTypeMeta Model => _itemTypeMeta;

        public List<int> UsableByClass => _itemTypeMeta.UsableByClass;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        /// <summary>
        /// The name the localisation file of an item type would have: "base/meta/ItemType/Amulet.itt"
        /// gives "ItemType_Amulet.stl.json".
        /// </summary>
        public static string GetFileNameLocalisation(string itemTypeFileName)
        {
            return $"ItemType_{Path.GetFileNameWithoutExtension(itemTypeFileName)}.stl.json";
        }

        #endregion

    }
}
