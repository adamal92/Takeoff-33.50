using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reactive.Linq;
using System.IO.Pipelines;
using MetalAbs.SharedMocks;

namespace MetalAbs.SharedServices
{
    public abstract class StreamDataValidator<T> : IStreamDataValidator<T, Stream>
    {
        public Stream? Stream { get; protected set; }

        public IAsyncEnumerable<T> GeoStreamEnumerator { get; protected set; }

        public IObservable<T> GeoStreamObservable { get; protected set; }

        public StreamDataValidator(IEnumerable<T> geoStream)
        {
            this.Stream = new StreamMock(geoStream.SelectMany(item => BitConverter.GetBytes(Convert.ToDouble(item))).ToArray());
            this.GeoStreamEnumerator = (IAsyncEnumerable<T>)geoStream;
            this.GeoStreamObservable = geoStream.ToObservable<T>();
        }

        public StreamDataValidator(IAsyncEnumerable<T> geoStream)
        {
            this.Stream = null;
            this.GeoStreamEnumerator = geoStream;
            this.GeoStreamObservable = geoStream.ToObservable<T>();
        }

        public StreamDataValidator(IAsyncEnumerable<T> geoStream, IObservable<T> geoStreamObservable)
        {
            this.GeoStreamEnumerator = geoStream;
            this.GeoStreamObservable = geoStreamObservable;
        }

        public bool IsValid(T data) => false;

        public void StopStreamWhenInvalid(T data)
        {
            if(!IsValid(data))
            {
                this.GeoStreamEnumerator = null;
                this.GeoStreamObservable.Subscribe().Dispose();
                throw new InvalidOperationException("Stream stopped due to invalid data.");
            }
        }

        public bool Validate(T data, Func<T, bool> predicate) => predicate(data);

        public PipeReader GeoStreamReader()
        {
            if (this.Stream == null)
                throw new InvalidOperationException("Stream is not initialized.");

            this.Stream.Seek(0, SeekOrigin.Begin);
            return PipeReader.Create(this.Stream);
        }
    }
}
