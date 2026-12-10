using CalvertKS700.Presentation.Services;
using System.Collections.Generic;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Navigation service implementation
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly Stack<string> _navigationStack = new();

    public bool CanGoBack => _navigationStack.Count > 0;

    public void NavigateTo(string viewName)
    {
        // In a real implementation, this would use a frame or content control
        // For now, it's a placeholder
    }

    public void NavigateTo<T>() where T : class
    {
        NavigateTo(typeof(T).Name);
    }

    public void GoBack()
    {
        if (_navigationStack.Count > 0)
        {
            _navigationStack.Pop();
        }
    }
}