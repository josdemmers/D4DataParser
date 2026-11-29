using CommunityToolkit.Mvvm.ComponentModel;

namespace D4DataParser.ViewModels.Entities
{
    /// <summary>
    /// One choice in the item label filter menu. An Id of null is the "show all" choice.
    /// </summary>
    public class LabelFilterVM : ObservableObject
    {
        private bool _isSelected;

        // Start of Constructors region

        #region Constructors

        public LabelFilterVM(int? id, string name)
        {
            Id = id;
            Name = name;
        }

        #endregion

        // Start of Properties region

        #region Properties

        public int? Id { get; }

        public string Name { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        #endregion

    }
}
