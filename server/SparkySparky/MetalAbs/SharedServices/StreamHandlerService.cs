using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedServices
{
    public abstract class StreamHandlerService<T> : IStreamHandlerService<T, Stream>
    {
        public abstract IObservable<T> GeoStreamObservable { get; }

        public abstract Stream Stream { get; }

        public abstract IAsyncEnumerable<T> GeoStreamEnumerator { get; }

        public abstract PipeReader GeoStreamReader();
    }
}
