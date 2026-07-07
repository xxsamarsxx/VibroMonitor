using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VibroMonitor.Services
{
    public class NavigationService : INavigationService
    {
        private readonly Stack<object> _history = new Stack<object>();
        private object? _current;

        public object? CurrentView => _current;

        public event Action? Navigated;

        public void Navigate(object view)
        {
            Debug.WriteLine($"[NavigationService] Navigating to {view?.GetType().Name}");

            if (_current != null)
                _history.Push(_current);
            _current = view;

            Debug.WriteLine($"[NavigationService] CurrentView set to {_current?.GetType().Name}");
            Navigated?.Invoke();
            Debug.WriteLine($"[NavigationService] Navigated event fired");
        }

        public void GoBack()
        {
            if (_history.Count == 0)
            {
                Debug.WriteLine($"[NavigationService] Cannot go back - history is empty");
                return;
            }
            _current = _history.Pop();
            Debug.WriteLine($"[NavigationService] Navigated back to {_current?.GetType().Name}");
            Navigated?.Invoke();
        }
    }
}
