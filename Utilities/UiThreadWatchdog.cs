using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace Picky8.Utilities
{
    public static class UiThreadWatchdog
    {
        private static Timer? timer;
        private static int warningOutstanding;

        public static void Start()
        {
#if DEBUG
            if (timer != null)
                return;

            timer = new Timer(CheckDispatcher, null, 2000, 2000);
            Debug.WriteLine("UI thread watchdog started.");
#endif
        }

        private static void CheckDispatcher(object? state)
        {
            Dispatcher? dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted)
                return;

            var responded = new ManualResetEventSlim(false);
            try
            {
                dispatcher.BeginInvoke(DispatcherPriority.Send, () => responded.Set());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("UI thread watchdog could not post: " + ex.Message);
                return;
            }

            if (responded.Wait(2000))
            {
                Interlocked.Exchange(ref warningOutstanding, 0);
                return;
            }

            if (Interlocked.Exchange(ref warningOutstanding, 1) == 0)
                Debug.WriteLine("UI thread watchdog: dispatcher did not respond within 2 seconds. The UI thread is blocked.");
        }
    }
}
