using Microsoft.AspNetCore.Components;
using MistakeVault.Services;

namespace MistakeVault.Components;

/// <summary>
/// Base class for screens that read the student's data. Loads a snapshot on start and again whenever
/// courses, topics, links or mistakes change (for example after saving from the Add Mistake modal).
/// </summary>
public abstract class DataPage : ComponentBase, IDisposable
{
    [Inject] protected VaultService Vault { get; set; } = default!;

    protected VaultSnapshot? snap;

    /// <summary>Screens in the middle of a session (review, study) turn this off so the queue is not rebuilt under the student.</summary>
    protected virtual bool ReloadOnChange => true;

    /// <summary>Called after every (re)load of <see cref="snap"/>.</summary>
    protected virtual Task OnLoadedAsync() => Task.CompletedTask;

    protected override async Task OnInitializedAsync()
    {
        Vault.Changed += HandleChanged;
        await ReloadAsync();
    }

    protected async Task ReloadAsync()
    {
        snap = await Vault.GetSnapshotAsync();
        await OnLoadedAsync();
    }

    private void HandleChanged()
    {
        if (!ReloadOnChange) return;
        _ = InvokeAsync(async () =>
        {
            await ReloadAsync();
            StateHasChanged();
        });
    }

    public void Dispose()
    {
        Vault.Changed -= HandleChanged;
        GC.SuppressFinalize(this);
    }
}
