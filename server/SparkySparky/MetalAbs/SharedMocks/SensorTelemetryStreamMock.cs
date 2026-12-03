using MetalAbs.SharedServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedMocks
{
    public class SensorTelemetryStreamMock : IStreamHandlerService<double[]>
    {
        public IAsyncEnumerable<double[]> geoStream { get; }

        public IObservable<double[]> geoStreamObservable { get; }

        public SensorTelemetryStreamMock()
        {
            this.geoStream = StreamTelemetryAsync();
            this.geoStreamObservable = this.geoStream.ToObservable();
        }

        async IAsyncEnumerable<double[]> StreamTelemetryAsync()
        {
            for (double i = 31; i <= 35; i++)
            {
                await Task.Delay(500); // Simulate asynchronous work or delay
                yield return new double[] { i, i + 1.3 };        // Push the next item to the consumer
            }
        }

    }
}
