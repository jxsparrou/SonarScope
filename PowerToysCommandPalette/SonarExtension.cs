using Microsoft.CommandPalette.Extensions;
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace PowerToys.SonarExtension;

[Guid("B6370B3C-EC36-47EE-8975-CE4E340E7A60")]
[ComVisible(true)]
public class SonarExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent? _disposedEvent;
    private SonarCommandProvider? _provider;

    // Default constructor required by some COM activators
    public SonarExtension()
    {
    }

    public SonarExtension(ManualResetEvent disposedEvent)
    {
        _disposedEvent = disposedEvent;
    }

    public object? GetProvider(ProviderType providerType)
    {
        if (providerType == ProviderType.Commands)
        {
            _provider ??= new SonarCommandProvider();
            return _provider;
        }
        return null;
    }

    public void Dispose()
    {
        _provider?.Dispose();
        _disposedEvent?.Set(); // Signals the COM server main loop to exit
    }
}
