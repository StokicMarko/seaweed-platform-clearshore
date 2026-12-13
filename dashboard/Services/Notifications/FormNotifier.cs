using Dashboard.Components.Shared;
using Microsoft.AspNetCore.Components;
using TabBlazor;
using TabBlazor.Services;

namespace Dashboard.Services.Notifications;

public sealed class FormNotifier
{
    private const int SuccessDelaySeconds = 8;

    private readonly ToastService toasts;
    private readonly NavigationManager navigation;

    private ToastModel? lastError;

    public FormNotifier(ToastService toasts, NavigationManager navigation)
    {
        this.toasts = toasts;
        this.navigation = navigation;
    }

    public async Task ShowErrorsAsync(string title, IReadOnlyList<string> errors)
    {
        await RemoveLastErrorAsync();

        lastError = new ToastModel(
            title,
            "",
            Body(isError: true, message: null, errors),
            new ToastOptions
            {
                Delay = 0,
                ShowProgress = false,
                Position = ToastPosition.BottomEnd
            });

        await toasts.AddToastAsync(lastError);
    }

    public async Task ShowSubmittedAsync(string title, string message, int requestId)
    {
        await RemoveLastErrorAsync();

        await toasts.AddToastAsync(new ToastModel(
            title,
            "",
            Body(isError: false, message, Array.Empty<string>()),
            new ToastOptions
            {
                Delay = SuccessDelaySeconds,
                ShowProgress = true,
                Position = ToastPosition.BottomEnd
            }));

        navigation.NavigateTo($"my-requests?highlight={requestId}");
    }

    private async Task RemoveLastErrorAsync()
    {
        if (lastError is null)
        {
            return;
        }

        await toasts.RemoveToastAsync(lastError);
        lastError = null;
    }

    private static RenderFragment Body(
        bool isError,
        string? message,
        IReadOnlyList<string> errors) => builder =>
    {
        builder.OpenComponent<ToastMessage>(0);
        builder.AddComponentParameter(1, nameof(ToastMessage.IsError), isError);
        builder.AddComponentParameter(2, nameof(ToastMessage.Message), message);
        builder.AddComponentParameter(3, nameof(ToastMessage.Errors), errors);
        builder.CloseComponent();
    };
}
