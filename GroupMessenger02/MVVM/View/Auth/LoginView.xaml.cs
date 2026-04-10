using GroupMessenger02.MVVM.ViewModels;

namespace GroupMessenger02.MVVM.View.Auth;

public partial class LoginView : ContentPage
{
    public LoginView(MessengerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private void OnTogglePasswordVisibility(object sender, EventArgs e)
    {
        if (PasswordEntry.IsPassword)
        {
            PasswordEntry.IsPassword = false;
            PasswordEntry.Placeholder = "";
        }
        else
        {
            PasswordEntry.IsPassword = true;
            PasswordEntry.Placeholder = "••••••••";
        }
    }
}
