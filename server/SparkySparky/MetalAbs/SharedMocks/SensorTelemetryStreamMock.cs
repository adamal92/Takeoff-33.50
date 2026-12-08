using MetalAbs.SharedServices;
using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedMocks
{
    public class SensorTelemetryStreamMock : IStreamHandlerService<double[], StreamMock>
    {
        public StreamMock Stream { get; }

        public IAsyncEnumerable<double[]> GeoStreamEnumerator { get; }

        public IObservable<double[]> GeoStreamObservable { get; }

        public SensorTelemetryStreamMock()
        {
            this.Stream = new StreamMock([0b0, 0b1, 0b1, 0b0]);
            this.GeoStreamEnumerator = StreamTelemetryAsync();
            this.GeoStreamObservable = this.GeoStreamEnumerator.ToObservable();
        }

        public SensorTelemetryStreamMock(StreamMock stream)
        {
            this.Stream = stream;
            this.GeoStreamEnumerator = StreamTelemetryAsync();
            this.GeoStreamObservable = this.GeoStreamEnumerator.ToObservable();
        }

        public SensorTelemetryStreamMock(StreamMock stream, IAsyncEnumerable<double[]> geoStreamEnumerator, IObservable<double[]> geoStreamObservable)
        {
            this.Stream = stream;
            this.GeoStreamEnumerator = geoStreamEnumerator;
            this.GeoStreamObservable = geoStreamObservable;
        }

        async IAsyncEnumerable<double[]> StreamTelemetryAsync()
        {
            for (double i = 31; i <= 35; i++)
            {
                await Task.Delay(500); // Simulate asynchronous work or delay
                yield return new double[] { i, i + 1.3 };        // Push the next item to the consumer
            }
        }

        public PipeReader GeoStreamReader()
        {
            this.Stream.Seek(0, SeekOrigin.Begin);
            return PipeReader.Create(this.Stream);
        }
    }
}
