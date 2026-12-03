using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedServices
{
    public interface IStreamHandlerService<T>
    {
        /// <summary>
        /// An asynchronous stream that mutates geographic data.
        /// </summary>
        public IAsyncEnumerable<T> geoStream { get; }

        /// <summary>
        /// Gets an observable that provides geospatial stream data.
        /// </summary>
        public IObservable<T> geoStreamObservable { get; }
    }
}
