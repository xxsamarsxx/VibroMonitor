using System.Windows;
using System.Windows.Controls;
using VibroMonitor.ViewModels;
using VibroMonitor.Services;

namespace VibroMonitor.Views
{
    public partial class EquipmentDetailsPage : UserControl
    {
        private readonly INavigationService _navigationService;

        public EquipmentDetailsPage(EquipmentDetailsViewModel vm, INavigationService navigationService)
        {
            InitializeComponent();
            DataContext = vm;
            _navigationService = navigationService;
            BackButton.Click += (s, e) => {_navigationService.GoBack(); vm.Dispose(); };
        }

        private void Canvas_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (DataContext is not EquipmentDetailsViewModel vm)
                return;

            if (!vm.IsEditMode)
                return;

            var position = e.GetPosition((IInputElement)sender);

            vm.AddPoint(position.X, position.Y);
        }
    }
}
