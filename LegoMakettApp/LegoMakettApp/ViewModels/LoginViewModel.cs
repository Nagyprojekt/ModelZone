using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.ViewModels;

public sealed class LoginViewModel(AuthenticationService authenticationService) : ObservableObject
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

    public async Task<AuthenticatedUser?> SignInAsync(string email, string password)
    {
        ErrorMessage = string.Empty;
        IsBusy = true;
        try
        {
            var user = await authenticationService.AuthenticateAsync(email, password);
            if (user == null)
                ErrorMessage = "Az e-mail-cím vagy a jelszó hibás, illetve a fiók letiltott.";
            return user;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
