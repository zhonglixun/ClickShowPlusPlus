using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace ClickShow.Utility
{
    // Hook callbacks and native window messages need their own pumps independent of settings I/O.
    internal sealed class MessageThread : IDisposable
    {
        private readonly Thread _thread;
        private readonly Dispatcher _dispatcher;

        public MessageThread(string name)
        {
            var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
            _thread = new Thread(() =>
            {
                ready.SetResult(Dispatcher.CurrentDispatcher);
                Dispatcher.Run();
            }) { IsBackground = true, Name = name };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
            _dispatcher = ready.Task.GetAwaiter().GetResult();
        }

        public void Post(Action action) => _dispatcher.InvokeAsync(action);
        public void Invoke(Action action) => _dispatcher.Invoke(action, DispatcherPriority.Send);

        public void Dispose()
        {
            _dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
            _thread.Join();
        }
    }
}
