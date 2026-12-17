using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.ViewModels;

public sealed class InitialAdminSetupViewModel(AuthenticationService authenticationService) : ObservableObject
{
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public async Task<bool> CreateAsync(
        string email,
        string displayName,
        string password,
        string passwordConfirmation)
    {
        ErrorMessage = string.Empty;
        if (!string.Equals(password, passwordConfirmation, StringComparison.Ordinal))
        {
            ErrorMessage = "A megadott jelszavak nem egyeznek.";
            return false;
        }

        IsBusy = true;
        try
        {
            await authenticationService.CreateInitialAdministratorAsync(email, displayName, password);
            return true;
        }
        catch (ArgumentException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
