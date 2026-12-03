using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reactive.Linq;

namespace MetalAbs.SharedServices
{
    public abstract class StreamDataValidator<T> : IStreamDataValidator<T>
    {
        public IAsyncEnumerable<T> geoStream { get; protected set; }

        public IObservable<T> geoStreamObservable { get; protected set; }

        public StreamDataValidator(IEnumerable<T> geoStream)
        {
            this.geoStream = (IAsyncEnumerable<T>)geoStream;
            this.geoStreamObservable = geoStream.ToObservable<T>();
        }

        public StreamDataValidator(IAsyncEnumerable<T> geoStream)
        {
            this.geoStream = geoStream;
            this.geoStreamObservable = geoStream.ToObservable<T>();
        }

        public StreamDataValidator(IAsyncEnumerable<T> geoStream, IObservable<T> geoStreamObservable)
        {
            this.geoStream = geoStream;
            this.geoStreamObservable = geoStreamObservable;
        }

        public bool IsValid(T data) => false;

        public void StopStreamWhenInvalid(T data)
        {
            if(!IsValid(data))
            {
                this.geoStream = null;
                this.geoStreamObservable.Subscribe().Dispose();
                throw new InvalidOperationException("Stream stopped due to invalid data.");
            }
        }

        public bool Validate(T data, Func<T, bool> predicate) => predicate(data);
    }
}
