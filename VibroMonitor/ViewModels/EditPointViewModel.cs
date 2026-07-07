using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using VibroMonitor.Data;
using VibroMonitor.Models;

namespace VibroMonitor.ViewModels;

public partial class EditPointViewModel : ObservableObject
{
    public EquipmentPoint Point { get; }

    private AppDbContext _context;
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly bool _isNew;

    public EditPointViewModel(EquipmentPoint point, IDbContextFactory<AppDbContext> factory, bool isNew = false)
    {
        
        _factory = factory;
        _context = factory.CreateDbContext();
        _isNew = false;
        Point = _context.EquipmentPoints.First(p => p.Id == point.Id);
    }

    [RelayCommand]
    private async Task Save()
    {
        if(string.IsNullOrWhiteSpace(Point.MqttTopic))        {
            MessageBox.Show("Поле MQTT Topic не может быть пустым.", "Внимание!", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await _context.SaveChangesAsync();
        CloseWindow(true);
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