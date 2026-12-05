// UiState.cs
using MistakeVault.Models.Entities;

namespace MistakeVault.Services;

/// <summary>Lets any page open the floating Add/Edit Mistake modal that lives in the main layout.</summary>
public class UiState
{
    public event Action? AddRequested;
    public event Action<Mistake>? EditRequested;

    public void RequestAdd() => AddRequested?.Invoke();
    public void RequestEdit(Mistake m) => EditRequested?.Invoke(m);
}