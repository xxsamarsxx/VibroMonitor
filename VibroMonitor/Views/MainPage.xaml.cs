using System.Windows;
using System.Windows.Controls;
using VibroMonitor.ViewModels;

namespace VibroMonitor.Views
{
    public partial class MainPage : UserControl
    {
        public MainPage(MainViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        private void OnEquipmentClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is VibroMonitor.Models.EquipmentItem item)
            {
                if (DataContext is MainViewModel vm)
                {
                    _ = vm.OpenEquipmentCommand.ExecuteAsync(item);
                }
            }
        }
    }
}
