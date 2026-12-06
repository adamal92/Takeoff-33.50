using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading.Channels;
using TheThirdEye;
using MetalAbs.SharedMocks;
using MetalAbs.SharedDTOs;
using MetalAbs.SharedServices;

namespace TheThirdEye.Tests
{
    public class DownStreamTests
    {
        protected readonly DownStream<double[], StreamMock> downStream;

        public DownStreamTests()
        {
            IStreamHandlerService<double[], StreamMock> sensorStreamMock = new SensorTelemetryStreamMock();
            this.downStream = new DownStream<double[], StreamMock>(streamHandler: sensorStreamMock);
        }

        [Fact]
        public void ChunkGeoLocationStream_ReturnsArray()
        {
            Stream[] result = downStream.ChunkGeoLocationStream();
            Assert.NotNull(result);
            Assert.Single(result);
            using MemoryStream chunk = new();
            result[0].CopyTo(chunk);
            Assert.Equal(new byte[] { 0b0, 0b1, 0b1, 0b0 }, chunk.ToArray());
        }

        [Fact]
        public void GetGeoLocationStream_ReturnsStreamMock()
        {
            StreamMock result = downStream.GetGeoLocationStream();
            Assert.NotNull(result);
        }

        [Fact]
        public async Task SplitGeoLocationStream_ReturnsChannel()
        {
            Channel<double[][]> result = downStream.SplitGeoLocationStream();
            Assert.NotNull(result);

            List<double[][]> chunks = new();

            await foreach (double[][] chunk in result.Reader.ReadAllAsync())
            {
                chunks.Add(chunk);
            }

            Assert.Single(chunks);
            Assert.Equal(5, chunks[0].Length);
        }

        [Fact]
        public void StopGeoLocationStream_DoesNotThrow()
        {
            Exception ex = Record.Exception(() => downStream.StopGeoLocationStream());
            Assert.Null(ex);
        }

        [Fact]
        public void SetCancelationToken_DoesNotThrow()
        {
            CancellationToken cancellationToken = new CancellationToken();
            Exception ex = Record.Exception(() => downStream.SetCancelationToken(cancellationToken));
            Assert.Null(ex);
        }
    }
}
