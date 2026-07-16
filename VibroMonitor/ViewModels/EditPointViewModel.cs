using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using VibroMonitor.Models;
using VibroMonitor.Services;

namespace VibroMonitor.ViewModels;

public partial class EditPointViewModel : ObservableObject
{
    public EquipmentPoint Point { get; }

    private readonly DatabaseService _databaseService;
    private readonly bool _isNew;

    public EditPointViewModel(EquipmentPoint point, DatabaseService databaseService, bool isNew = false)
    {
        _databaseService = databaseService;
        _isNew = isNew;
        Point = point;
    }

    [RelayCommand]
    private async Task Save()
    {
        if(string.IsNullOrWhiteSpace(Point.MqttTopic))        {
            MessageBox.Show("Поле MQTT Topic не может быть пустым.", "Внимание!", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _databaseService.UpdatePoint(Point);
            CloseWindow(true);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseWindow(false);
    }

    private void CloseWindow(bool result)
    {
        foreach (Window window in Application.Current.Windows)
        {
            if (window.DataContext == this)
            {
                window.DialogResult = result;
                window.Close();
                break;
            }
        }
    }
}