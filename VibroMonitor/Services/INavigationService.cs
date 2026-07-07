using System;

namespace VibroMonitor.Services
{
    public interface INavigationService
    {
        object? CurrentView { get; }
        void Navigate(object view);
        void GoBack();
        event Action? Navigated;
    }
}