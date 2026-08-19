using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace MarketPulse;

// The Windows App SDK NuGet package auto-includes MddBootstrapAutoInitializer.cs which runs
// via [ModuleInitializer] to activate the Windows App Runtime BEFORE Main is called.
// We only need to handle WinUI 3 startup here.
static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ComWrappersSupport.InitializeComWrappers();
        Application.Start(p =>
        {
            var ctx = new DispatcherQueueSynchronizationContext(
                DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(ctx);
            new App();
        });
    }
}
