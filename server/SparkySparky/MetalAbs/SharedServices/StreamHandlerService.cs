using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedServices
{
    public abstract class StreamHandlerService<T> : IStreamHandlerService<T>
    {
        public IAsyncEnumerable<T> geoStream => throw new NotImplementedException();

        public IObservable<T> geoStreamObservable => throw new NotImplementedException();
    }
}
