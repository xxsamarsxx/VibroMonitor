using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Diagnostics;
using VibroMonitor.ViewModels;
using VibroMonitor.Services;
using VibroMonitor.Views;

namespace VibroMonitor.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _services;

    public MainWindow(MainViewModel vm, INavigationService navigationService, IServiceProvider services)
    {
        InitializeComponent();
        _navigationService = navigationService;
        _services = services;

        try
        {
            Debug.WriteLine("[MainWindow] Initializing...");

            // Set DataContext to MainViewModel for bindings
            DataContext = vm;
            Debug.WriteLine("[MainWindow] DataContext set to MainViewModel");

            // navigate to main page view resolved from DI
            var page = services.GetService(typeof(MainPage)) as MainPage;
            if (page != null)
            {
                Debug.WriteLine("[MainWindow] MainPage resolved from DI");
                _navigationService.Navigate(page);
                vm.CurrentView = _navigationService.CurrentView;
                Debug.WriteLine($"[MainWindow] NavigationService.CurrentView = {_navigationService.CurrentView?.GetType().Name}");
                Debug.WriteLine($"[MainWindow] vm.CurrentView = {vm.CurrentView?.GetType().Name}");
            }
            else
            {
                Debug.WriteLine("[MainWindow] MainPage NOT found in DI!");
            }

            // subscribe to navigation changes - binding will update automatically through VM property
            if (_navigationService is NavigationService ns)
            {
                ns.Navigated += () => 
                { 
                    Debug.WriteLine("[MainWindow] Navigation event received");
                    // VM subscription will handle this
                };
            }

            // initialize data in VM
            Debug.WriteLine("[MainWindow] Calling vm.InitializeAsync()");
            _ = vm.InitializeAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error in MainWindow constructor: {ex}");
            MessageBox.Show($"Error initializing MainWindow: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

}


