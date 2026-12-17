using System.Collections.ObjectModel;
using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.ViewModels;

public sealed class UserManagementViewModel(
    AuthenticationService authenticationService,
    AuthenticatedUser actor)
{
    public ObservableCollection<UserSummary> Users { get; } = [];

    public async Task LoadAsync()
    {
        var users = await authenticationService.GetUsersAsync(actor);
        Users.Clear();
        foreach (var user in users)
            Users.Add(user);
    }

    public async Task CreateAsync(
        string email,
        string displayName,
        string password,
        UserRole role)
    {
        await authenticationService.CreateUserAsync(actor, email, displayName, password, role);
        await LoadAsync();
    }

    public async Task UpdateAsync(
        UserSummary original,
        string email,
        string displayName,
        UserRole role,
        bool isEnabled,
        string? newPassword)
    {
        await authenticationService.UpdateUserAsync(
            actor,
            original.Id,
            email,
            displayName,
            role,
            isEnabled,
            newPassword);
        await LoadAsync();
    }

    public Task SetEnabledAsync(UserSummary user, bool isEnabled) =>
        UpdateAsync(
            user,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.Role,
            isEnabled,
            newPassword: null);
}
