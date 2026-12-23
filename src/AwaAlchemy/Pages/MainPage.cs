using System;
using AwaAlchemy.Core;
using AwAUI.UI;

namespace AwaAlchemy.Pages;

/// <summary>
/// Host page: owns the long-lived store, binds platform preferences once the component is
/// mounted and hands the store to the declarative <see cref="MainView"/>.
/// </summary>
public sealed class MainPage : Component
{
    public string PlatformLabel { get; set; } = "Desktop";

    AlchemyStore? _store;

    protected override Node Build()
    {
        _store ??= new AlchemyStore();
        return new MainView { Store = _store, PlatformLabel = PlatformLabel };
    }

    protected override void OnMount()
    {
        base.OnMount();
        _store ??= new AlchemyStore();
        _store.AttachPreferences(Platform?.Preferences);
    }

    protected override void OnUnmount()
    {
        _store?.Dispose();
        _store = null;
        base.OnUnmount();
    }
}
