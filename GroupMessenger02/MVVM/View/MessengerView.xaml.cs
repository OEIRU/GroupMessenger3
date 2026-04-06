using GroupMessenger02.MVVM.ViewModels;

namespace GroupMessenger02.MVVM.View;

public partial class MessengerView : ContentPage
{
    private readonly MessengerViewModel _viewModel;

    public MessengerView(MessengerViewModel viewmodel)
    {
        InitializeComponent();
        _viewModel = viewmodel;
        BindingContext = viewmodel;

        _viewModel.RequestScrollToBottom += OnScrollToBottom;
    }

    private void OnScrollToBottom()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_viewModel.Messages.Count > 0)
            {
                var lastMessage = _viewModel.Messages[^1];
                MessagesView.ScrollTo(lastMessage, position: ScrollToPosition.End, animate: false);
            }
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.RequestScrollToBottom -= OnScrollToBottom;
    }
}
