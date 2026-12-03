using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace VideoJetPrinterTechnician.ServiceHost
{
    /// <summary>
    /// Выполняет COM-операции в отдельном STA-потоке.
    /// ZBC2.dll и Application.DoEvents требуют STA-апартамент.
    /// </summary>
    public sealed class StaTaskRunner : IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new BlockingCollection<Action>();
        private readonly Thread _thread;

        public StaTaskRunner(string name = "VideoJetPrinterTechnician STA")
        {
            _thread = new Thread(Run)
            {
                IsBackground = true,
                Name = name
            };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }

        public Task<T> RunAsync<T>(Func<T> func)
        {
            if (func == null) throw new ArgumentNullException(nameof(func));
            var tcs = new TaskCompletionSource<T>();
            _queue.Add(() =>
            {
                try
                {
                    tcs.SetResult(func());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            return tcs.Task;
        }

        private void Run()
        {
            foreach (var action in _queue.GetConsumingEnumerable())
            {
                try
                {
                    action();
                }
                catch
                {
                    // исключение уже передано в TaskCompletionSource
                }
            }
        }

        public void Dispose()
        {
            if (!_queue.IsAddingCompleted)
            {
                _queue.CompleteAdding();
            }
            _thread.Join(3000);
            _queue.Dispose();
        }
    }
}

