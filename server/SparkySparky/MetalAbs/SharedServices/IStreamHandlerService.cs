using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedServices
{
    public interface IStreamHandlerService<TData, out TStream> where TStream : Stream
    {
        /// <summary>
        /// Gets the geolocation stream.
        /// </summary>
        public TStream Stream { get; }

        /// <summary>
        /// Gets the geolocation stream reader.
        /// </summary>
        public PipeReader GeoStreamReader();

        /// <summary>
        /// An asynchronous stream that mutates geographic data.
        /// </summary>
        public IAsyncEnumerable<TData> GeoStreamEnumerator { get; }

        /// <summary>
        /// Gets an observable that provides geospatial stream data.
        /// </summary>
        public IObservable<TData> GeoStreamObservable { get; }
    }
}
